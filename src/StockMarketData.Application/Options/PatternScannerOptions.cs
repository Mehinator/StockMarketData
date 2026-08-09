namespace StockMarketData.Application.Options;

public sealed class PatternScannerOptions
{
    public const string SectionName = "PatternScanner";

    public int LookbackTradingDays { get; set; } = 260;
    public int RecentSignalWindow { get; set; } = 5;
    public int MinimumBarsForCoreSignals { get; set; } = 100;

    public int EmaFastPeriod { get; set; } = 10;
    public int EmaMiddlePeriod { get; set; } = 20;
    public int EmaSlowPeriod { get; set; } = 50;

    public int SupertrendAtrPeriod { get; set; } = 10;
    public double SupertrendFactor { get; set; } = 3.0;

    public int RsiPeriod { get; set; } = 14;
    public double RsiOversoldLevel { get; set; } = 30.0;
    public double RsiMidLevel { get; set; } = 50.0;

    public int MacdFastPeriod { get; set; } = 12;
    public int MacdSlowPeriod { get; set; } = 26;
    public int MacdSignalPeriod { get; set; } = 9;

    public int BreakoutPeriod { get; set; } = 20;
    public int AverageVolumePeriod { get; set; } = 20;
    public double VolumeSpikeMultiplier { get; set; } = 1.5;
    public double RealBuyerPowerThreshold { get; set; } = 1.5;

    public int MaxResults { get; set; } = 150;

    public void Validate()
    {
        if (LookbackTradingDays < 60 || LookbackTradingDays > 1000)
            throw new InvalidOperationException("PatternScanner:LookbackTradingDays باید بین 60 و 1000 باشد.");
        if (RecentSignalWindow < 1 || RecentSignalWindow > 30)
            throw new InvalidOperationException("PatternScanner:RecentSignalWindow باید بین 1 و 30 باشد.");
        if (MinimumBarsForCoreSignals < EmaSlowPeriod)
            throw new InvalidOperationException("PatternScanner:MinimumBarsForCoreSignals نباید از EMA کند کمتر باشد.");
        if (EmaFastPeriod < 2 || EmaMiddlePeriod <= EmaFastPeriod || EmaSlowPeriod <= EmaMiddlePeriod)
            throw new InvalidOperationException("دوره‌های EMA باید به ترتیب Fast < Middle < Slow باشند.");
        if (SupertrendAtrPeriod < 2 || SupertrendFactor <= 0)
            throw new InvalidOperationException("پارامترهای Supertrend معتبر نیستند.");
        if (RsiPeriod < 2 || RsiOversoldLevel <= 0 || RsiOversoldLevel >= RsiMidLevel || RsiMidLevel >= 100)
            throw new InvalidOperationException("پارامترهای RSI معتبر نیستند.");
        if (MacdFastPeriod < 2 || MacdSlowPeriod <= MacdFastPeriod || MacdSignalPeriod < 2)
            throw new InvalidOperationException("پارامترهای MACD معتبر نیستند.");
        if (BreakoutPeriod < 2 || AverageVolumePeriod < 2)
            throw new InvalidOperationException("دوره Breakout/Volume باید حداقل 2 باشد.");
        if (VolumeSpikeMultiplier <= 1 || RealBuyerPowerThreshold <= 1)
            throw new InvalidOperationException("آستانه‌های VolumeSpike و RealBuyerPower باید بزرگ‌تر از 1 باشند.");
        if (MaxResults < 1 || MaxResults > 1000)
            throw new InvalidOperationException("PatternScanner:MaxResults باید بین 1 و 1000 باشد.");
    }
}
