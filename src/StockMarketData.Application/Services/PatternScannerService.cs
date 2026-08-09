using Microsoft.Extensions.Options;
using StockMarketData.Application.Abstractions.Persistence;
using StockMarketData.Application.Models.Patterns;
using StockMarketData.Application.Options;

namespace StockMarketData.Application.Services;

public sealed class PatternScannerService(
    IPatternDataRepository repository,
    IOptions<PatternScannerOptions> options) : IPatternScannerService
{
    private readonly PatternScannerOptions _options = options.Value;

    public async Task<PatternScanResult> ScanAsync(CancellationToken cancellationToken)
    {
        _options.Validate();

        var rows = await repository.GetRecentBarsAsync(
            _options.LookbackTradingDays,
            cancellationToken);

        if (rows.Count == 0)
        {
            return new PatternScanResult(
                null,
                null,
                0,
                0,
                0,
                [],
                "هنوز داده روزانه‌ای برای تحلیل وجود ندارد.");
        }

        var latestDate = rows.Max(x => x.MarketDate);
        var latestDateFa = rows
            .Where(x => x.MarketDate == latestDate)
            .Select(x => x.MarketDateFa)
            .FirstOrDefault();
        var loadedTradingDays = rows.Select(x => x.MarketDate).Distinct().Count();

        var scanned = 0;
        var insufficient = 0;
        var matches = new List<PatternSymbolResult>();

        foreach (var group in rows.GroupBy(x => x.InstrumentCode))
        {
            cancellationToken.ThrowIfCancellationRequested();

            // روزهای بدون معامله برای اندیکاتور به عنوان کندل واقعی استفاده نمی‌شوند.
            var bars = group
                .Where(IsValidTechnicalBar)
                .OrderBy(x => x.MarketDate)
                .ToArray();

            if (bars.Length == 0 || bars[^1].MarketDate != latestDate)
            {
                continue;
            }

            scanned++;

            if (bars.Length < _options.MinimumBarsForCoreSignals)
            {
                insufficient++;
                continue;
            }

            var signals = DetectSignals(bars);
            // خروجی Scanner باید حداقل یک رخداد اخیر داشته باشد؛
            // وضعیت‌های جاری فقط به عنوان تأیید تکمیلی نمایش داده می‌شوند.
            if (signals.Count == 0 || !signals.Any(x => !x.IsStateSignal))
            {
                continue;
            }

            var latest = bars[^1];
            matches.Add(new PatternSymbolResult(
                latest.InstrumentCode,
                latest.SymbolName,
                latest.MarketDate,
                latest.MarketDateFa,
                bars.Length,
                latest.ClosePrice,
                signals));
        }

        var ordered = matches
            .OrderByDescending(x => x.ConfirmationCount)
            .ThenBy(x => x.Signals.Min(s => s.BarsAgo))
            .ThenBy(x => x.SymbolName, StringComparer.Ordinal)
            .Take(_options.MaxResults)
            .ToArray();

        var warning = loadedTradingDays < _options.MinimumBarsForCoreSignals
            ? $"فقط {loadedTradingDays} روز معاملاتی در بازه تحلیل موجود است؛ برای EMA{_options.EmaSlowPeriod} و سیگنال‌های پایدار حداقل {_options.MinimumBarsForCoreSignals} کندل معتبر لازم است."
            : null;

        return new PatternScanResult(
            latestDate,
            latestDateFa,
            loadedTradingDays,
            scanned,
            insufficient,
            ordered,
            warning);
    }

    private List<PatternSignal> DetectSignals(PatternMarketBar[] bars)
    {
        var closes = bars.Select(x => (double)x.ClosePrice).ToArray();
        var highs = bars.Select(x => (double)x.HighPrice).ToArray();
        var lows = bars.Select(x => (double)x.LowPrice).ToArray();
        var volumes = bars.Select(x => (double)x.TradeVolume).ToArray();

        var emaFast = CalculateEma(closes, _options.EmaFastPeriod);
        var emaMiddle = CalculateEma(closes, _options.EmaMiddlePeriod);
        var emaSlow = CalculateEma(closes, _options.EmaSlowPeriod);
        var rsi = CalculateRsi(closes, _options.RsiPeriod);
        var (macd, macdSignal) = CalculateMacd(
            closes,
            _options.MacdFastPeriod,
            _options.MacdSlowPeriod,
            _options.MacdSignalPeriod);
        var supertrendBullish = CalculateSupertrendDirection(
            highs,
            lows,
            closes,
            _options.SupertrendAtrPeriod,
            _options.SupertrendFactor);

        var signals = new List<PatternSignal>();

        AddRecentCrossSignal(
            signals,
            "EMA_BULLISH_CROSS_10_50",
            $"EMA{_options.EmaFastPeriod} از EMA{_options.EmaSlowPeriod} عبور کرده",
            "روند",
            bars,
            emaFast,
            emaSlow,
            $"میانگین سریع EMA{_options.EmaFastPeriod} اخیراً از پایین میانگین EMA{_options.EmaSlowPeriod} عبور کرده است.");

        AddRecentBooleanFlipSignal(
            signals,
            "SUPERTREND_BULLISH_FLIP",
            "Supertrend صعودی شده",
            "روند",
            bars,
            supertrendBullish,
            "جهت Supertrend اخیراً از نزولی به صعودی تغییر کرده و قیمت بالای خط روند قرار گرفته است.");

        var last = bars.Length - 1;
        if (IsFinite(emaFast[last]) && IsFinite(emaMiddle[last]) && IsFinite(emaSlow[last]) &&
            emaFast[last] > emaMiddle[last] && emaMiddle[last] > emaSlow[last])
        {
            signals.Add(StateSignal(
                "EMA_BULLISH_ALIGNMENT",
                "چیدمان EMA صعودی است",
                "روند",
                bars[^1],
                $"EMA{_options.EmaFastPeriod} > EMA{_options.EmaMiddlePeriod} > EMA{_options.EmaSlowPeriod}."));
        }

        AddRecentCrossSignal(
            signals,
            "MACD_BULLISH_CROSS",
            "MACD کراس صعودی داده",
            "مومنتوم",
            bars,
            macd,
            macdSignal,
            "خط MACD اخیراً از پایین خط Signal عبور کرده است.");

        AddRecentThresholdCrossSignal(
            signals,
            "RSI_OVERSOLD_EXIT",
            "RSI از اشباع فروش خارج شده",
            "مومنتوم",
            bars,
            rsi,
            _options.RsiOversoldLevel,
            "RSI اخیراً از ناحیه اشباع فروش به بالا برگشته است.");

        AddRecentThresholdCrossSignal(
            signals,
            "RSI_MIDLINE_CROSS",
            "RSI از سطح 50 عبور کرده",
            "مومنتوم",
            bars,
            rsi,
            _options.RsiMidLevel,
            "RSI اخیراً از سطح میانی 50 به بالا عبور کرده است.");

        var breakoutIndex = FindRecentBreakout(bars, _options.BreakoutPeriod, _options.RecentSignalWindow);
        if (breakoutIndex >= 0)
        {
            signals.Add(EventSignal(
                "PRICE_BREAKOUT_20",
                $"شکست سقف {_options.BreakoutPeriod} روزه",
                "شکست",
                bars,
                breakoutIndex,
                $"قیمت از بیشترین سقف {_options.BreakoutPeriod} کندل قبلی عبور کرده است."));
        }

        if (volumes.Length > _options.AverageVolumePeriod)
        {
            var previousAverage = volumes
                .Skip(volumes.Length - _options.AverageVolumePeriod - 1)
                .Take(_options.AverageVolumePeriod)
                .Average();

            if (previousAverage > 0 && volumes[^1] >= previousAverage * _options.VolumeSpikeMultiplier)
            {
                var ratio = volumes[^1] / previousAverage;
                signals.Add(EventSignal(
                    "VOLUME_SPIKE",
                    "حجم معاملات غیرعادی است",
                    "حجم",
                    bars,
                    bars.Length - 1,
                    $"حجم امروز {ratio:0.00} برابر میانگین {_options.AverageVolumePeriod} روز قبل است."));
            }
        }

        var buyerPower = TryCalculateRealBuyerPower(bars[^1]);
        if (buyerPower.HasValue && buyerPower.Value >= _options.RealBuyerPowerThreshold)
        {
            signals.Add(StateSignal(
                "REAL_BUYER_POWER",
                "قدرت خریدار حقیقی بالاست",
                "تابلوخوانی",
                bars[^1],
                $"قدرت خریدار حقیقی {buyerPower.Value:0.00} برابر فروشنده حقیقی است."));
        }

        if (bars[^1].RealBuyValue is > 0 && bars[^1].RealSellValue is > 0)
        {
            var netRealMoney = bars[^1].RealBuyValue.Value - bars[^1].RealSellValue.Value;
            if (netRealMoney > 0)
            {
                signals.Add(StateSignal(
                    "POSITIVE_REAL_MONEY_FLOW",
                    "ورود پول حقیقی مثبت است",
                    "تابلوخوانی",
                    bars[^1],
                    $"خالص ارزش خرید حقیقی مثبت است ({netRealMoney:N0})."));
            }
        }

        var engulfingIndex = FindRecentBullishEngulfing(bars, _options.RecentSignalWindow);
        if (engulfingIndex >= 0 && HasShortTermDowntrend(closes, engulfingIndex))
        {
            signals.Add(EventSignal(
                "BULLISH_ENGULFING",
                "الگوی پوشای صعودی",
                "کندل",
                bars,
                engulfingIndex,
                "کندل صعودی، بدنه کندل نزولی قبل را پوشانده و در زمینه افت کوتاه‌مدت رخ داده است."));
        }

        return signals;
    }

    private void AddRecentCrossSignal(
        ICollection<PatternSignal> signals,
        string code,
        string title,
        string group,
        PatternMarketBar[] bars,
        double[] fast,
        double[] slow,
        string description)
    {
        var last = Math.Min(fast.Length, slow.Length) - 1;
        if (last < 0 || !IsFinite(fast[last]) || !IsFinite(slow[last]) || fast[last] <= slow[last])
        {
            return;
        }

        var index = FindRecentCrossAbove(fast, slow, _options.RecentSignalWindow);
        if (index >= 0)
        {
            signals.Add(EventSignal(code, title, group, bars, index, description));
        }
    }

    private void AddRecentThresholdCrossSignal(
        ICollection<PatternSignal> signals,
        string code,
        string title,
        string group,
        PatternMarketBar[] bars,
        double[] values,
        double threshold,
        string description)
    {
        if (values.Length == 0 || !IsFinite(values[^1]) || values[^1] <= threshold)
        {
            return;
        }

        var index = FindRecentThresholdCrossAbove(values, threshold, _options.RecentSignalWindow);
        if (index >= 0)
        {
            signals.Add(EventSignal(code, title, group, bars, index, description));
        }
    }

    private void AddRecentBooleanFlipSignal(
        ICollection<PatternSignal> signals,
        string code,
        string title,
        string group,
        PatternMarketBar[] bars,
        bool?[] values,
        string description)
    {
        var last = values.Length - 1;
        if (last < 0 || values[last] != true)
        {
            return;
        }

        var first = Math.Max(1, last - _options.RecentSignalWindow + 1);
        for (var index = last; index >= first; index--)
        {
            if (values[index] == true && values[index - 1] == false)
            {
                signals.Add(EventSignal(code, title, group, bars, index, description));
                return;
            }
        }
    }

    private static PatternSignal EventSignal(
        string code,
        string title,
        string group,
        PatternMarketBar[] bars,
        int index,
        string description) =>
        new(
            code,
            title,
            group,
            bars[index].MarketDate,
            bars[index].MarketDateFa,
            bars.Length - 1 - index,
            description);

    private static PatternSignal StateSignal(
        string code,
        string title,
        string group,
        PatternMarketBar bar,
        string description) =>
        new(code, title, group, bar.MarketDate, bar.MarketDateFa, 0, description, true);

    private static bool IsValidTechnicalBar(PatternMarketBar bar) =>
        bar.TradeVolume > 0 &&
        bar.FirstPrice > 0 &&
        bar.LowPrice > 0 &&
        bar.HighPrice > 0 &&
        bar.ClosePrice > 0 &&
        bar.HighPrice >= bar.LowPrice;

    private static double[] CalculateEma(double[] values, int period)
    {
        var result = Enumerable.Repeat(double.NaN, values.Length).ToArray();
        if (values.Length < period)
        {
            return result;
        }

        var seed = values.Take(period).Average();
        result[period - 1] = seed;
        var alpha = 2.0 / (period + 1.0);

        for (var index = period; index < values.Length; index++)
        {
            result[index] = ((values[index] - result[index - 1]) * alpha) + result[index - 1];
        }

        return result;
    }

    private static double[] CalculateEmaWithMissing(double[] values, int period)
    {
        var result = Enumerable.Repeat(double.NaN, values.Length).ToArray();
        var firstValid = Array.FindIndex(values, IsFinite);
        if (firstValid < 0)
        {
            return result;
        }

        var validIndexes = new List<int>();
        for (var index = firstValid; index < values.Length && validIndexes.Count < period; index++)
        {
            if (IsFinite(values[index]))
            {
                validIndexes.Add(index);
            }
        }

        if (validIndexes.Count < period)
        {
            return result;
        }

        var seedIndex = validIndexes[^1];
        result[seedIndex] = validIndexes.Average(index => values[index]);
        var alpha = 2.0 / (period + 1.0);
        var previous = result[seedIndex];

        for (var index = seedIndex + 1; index < values.Length; index++)
        {
            if (!IsFinite(values[index]))
            {
                continue;
            }

            previous = ((values[index] - previous) * alpha) + previous;
            result[index] = previous;
        }

        return result;
    }

    private static double[] CalculateRsi(double[] closes, int period)
    {
        var result = Enumerable.Repeat(double.NaN, closes.Length).ToArray();
        if (closes.Length <= period)
        {
            return result;
        }

        double gain = 0;
        double loss = 0;
        for (var index = 1; index <= period; index++)
        {
            var change = closes[index] - closes[index - 1];
            if (change >= 0) gain += change;
            else loss -= change;
        }

        var averageGain = gain / period;
        var averageLoss = loss / period;
        result[period] = ToRsi(averageGain, averageLoss);

        for (var index = period + 1; index < closes.Length; index++)
        {
            var change = closes[index] - closes[index - 1];
            var currentGain = Math.Max(change, 0);
            var currentLoss = Math.Max(-change, 0);
            averageGain = ((averageGain * (period - 1)) + currentGain) / period;
            averageLoss = ((averageLoss * (period - 1)) + currentLoss) / period;
            result[index] = ToRsi(averageGain, averageLoss);
        }

        return result;
    }

    private static double ToRsi(double averageGain, double averageLoss)
    {
        if (averageLoss == 0)
        {
            return averageGain == 0 ? 50 : 100;
        }

        var rs = averageGain / averageLoss;
        return 100.0 - (100.0 / (1.0 + rs));
    }

    private static (double[] Macd, double[] Signal) CalculateMacd(
        double[] closes,
        int fastPeriod,
        int slowPeriod,
        int signalPeriod)
    {
        var fast = CalculateEma(closes, fastPeriod);
        var slow = CalculateEma(closes, slowPeriod);
        var macd = Enumerable.Repeat(double.NaN, closes.Length).ToArray();

        for (var index = 0; index < closes.Length; index++)
        {
            if (IsFinite(fast[index]) && IsFinite(slow[index]))
            {
                macd[index] = fast[index] - slow[index];
            }
        }

        return (macd, CalculateEmaWithMissing(macd, signalPeriod));
    }

    private static bool?[] CalculateSupertrendDirection(
        double[] highs,
        double[] lows,
        double[] closes,
        int atrPeriod,
        double factor)
    {
        var length = closes.Length;
        var direction = new bool?[length];
        if (length < atrPeriod)
        {
            return direction;
        }

        var trueRange = new double[length];
        trueRange[0] = highs[0] - lows[0];
        for (var index = 1; index < length; index++)
        {
            trueRange[index] = Math.Max(
                highs[index] - lows[index],
                Math.Max(
                    Math.Abs(highs[index] - closes[index - 1]),
                    Math.Abs(lows[index] - closes[index - 1])));
        }

        var atr = Enumerable.Repeat(double.NaN, length).ToArray();
        var atrStart = atrPeriod - 1;
        atr[atrStart] = trueRange.Take(atrPeriod).Average();
        for (var index = atrStart + 1; index < length; index++)
        {
            atr[index] = ((atr[index - 1] * (atrPeriod - 1)) + trueRange[index]) / atrPeriod;
        }

        var finalUpper = Enumerable.Repeat(double.NaN, length).ToArray();
        var finalLower = Enumerable.Repeat(double.NaN, length).ToArray();
        var supertrend = Enumerable.Repeat(double.NaN, length).ToArray();

        for (var index = atrStart; index < length; index++)
        {
            var middle = (highs[index] + lows[index]) / 2.0;
            var basicUpper = middle + (factor * atr[index]);
            var basicLower = middle - (factor * atr[index]);

            if (index == atrStart)
            {
                finalUpper[index] = basicUpper;
                finalLower[index] = basicLower;
                supertrend[index] = closes[index] <= finalUpper[index]
                    ? finalUpper[index]
                    : finalLower[index];
            }
            else
            {
                finalUpper[index] = basicUpper < finalUpper[index - 1] || closes[index - 1] > finalUpper[index - 1]
                    ? basicUpper
                    : finalUpper[index - 1];
                finalLower[index] = basicLower > finalLower[index - 1] || closes[index - 1] < finalLower[index - 1]
                    ? basicLower
                    : finalLower[index - 1];

                var previousWasUpper = Math.Abs(supertrend[index - 1] - finalUpper[index - 1]) < 0.000001;
                supertrend[index] = previousWasUpper
                    ? (closes[index] <= finalUpper[index] ? finalUpper[index] : finalLower[index])
                    : (closes[index] >= finalLower[index] ? finalLower[index] : finalUpper[index]);
            }

            direction[index] = Math.Abs(supertrend[index] - finalLower[index]) < 0.000001 && closes[index] >= supertrend[index];
        }

        return direction;
    }

    private static int FindRecentCrossAbove(double[] fast, double[] slow, int recentWindow)
    {
        var last = Math.Min(fast.Length, slow.Length) - 1;
        var first = Math.Max(1, last - recentWindow + 1);
        for (var index = last; index >= first; index--)
        {
            if (IsFinite(fast[index]) && IsFinite(slow[index]) &&
                IsFinite(fast[index - 1]) && IsFinite(slow[index - 1]) &&
                fast[index] > slow[index] && fast[index - 1] <= slow[index - 1])
            {
                return index;
            }
        }

        return -1;
    }

    private static int FindRecentThresholdCrossAbove(double[] values, double threshold, int recentWindow)
    {
        var last = values.Length - 1;
        var first = Math.Max(1, last - recentWindow + 1);
        for (var index = last; index >= first; index--)
        {
            if (IsFinite(values[index]) && IsFinite(values[index - 1]) &&
                values[index] > threshold && values[index - 1] <= threshold)
            {
                return index;
            }
        }

        return -1;
    }

    private static int FindRecentBreakout(PatternMarketBar[] bars, int period, int recentWindow)
    {
        var last = bars.Length - 1;
        var first = Math.Max(period, last - recentWindow + 1);
        for (var index = last; index >= first; index--)
        {
            var previousHigh = bars
                .Skip(index - period)
                .Take(period)
                .Max(x => x.HighPrice);

            if (bars[index].ClosePrice > previousHigh)
            {
                return index;
            }
        }

        return -1;
    }

    private static int FindRecentBullishEngulfing(PatternMarketBar[] bars, int recentWindow)
    {
        var last = bars.Length - 1;
        var first = Math.Max(1, last - recentWindow + 1);
        for (var index = last; index >= first; index--)
        {
            var previous = bars[index - 1];
            var current = bars[index];
            var previousBearish = previous.ClosePrice < previous.FirstPrice;
            var currentBullish = current.ClosePrice > current.FirstPrice;
            var engulfsBody = current.FirstPrice <= previous.ClosePrice &&
                              current.ClosePrice >= previous.FirstPrice;

            if (previousBearish && currentBullish && engulfsBody)
            {
                return index;
            }
        }

        return -1;
    }

    private static bool HasShortTermDowntrend(double[] closes, int signalIndex)
    {
        if (signalIndex < 4)
        {
            return false;
        }

        var before = closes.Skip(signalIndex - 4).Take(4).ToArray();
        return before[^1] < before[0] && before.Average() > closes[signalIndex - 1];
    }

    private static double? TryCalculateRealBuyerPower(PatternMarketBar bar)
    {
        if (bar.RealBuyCount is not > 0 || bar.RealSellCount is not > 0 ||
            bar.RealBuyValue is not > 0 || bar.RealSellValue is not > 0)
        {
            return null;
        }

        var averageBuy = (double)bar.RealBuyValue.Value / bar.RealBuyCount.Value;
        var averageSell = (double)bar.RealSellValue.Value / bar.RealSellCount.Value;
        return averageSell > 0 ? averageBuy / averageSell : null;
    }

    private static bool IsFinite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
}
