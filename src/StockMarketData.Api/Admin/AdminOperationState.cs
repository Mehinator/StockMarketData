namespace StockMarketData.Api.Admin;

public sealed class AdminOperationState
{
    private readonly object _lock = new();
    private CancellationTokenSource? _operationCancellation;
    private AdminOperationSnapshot _snapshot = new(
        false,
        null,
        null,
        null,
        null,
        "هنوز عملیاتی از پنل اجرا نشده است.");

    public AdminOperationSnapshot GetSnapshot()
    {
        lock (_lock)
        {
            return _snapshot;
        }
    }

    public CancellationToken Start(
        string operationTitle,
        CancellationToken hostCancellationToken)
    {
        lock (_lock)
        {
            _operationCancellation?.Dispose();
            _operationCancellation = CancellationTokenSource
                .CreateLinkedTokenSource(hostCancellationToken);

            _snapshot = new AdminOperationSnapshot(
                true,
                operationTitle,
                DateTimeOffset.UtcNow,
                null,
                null,
                $"عملیات «{operationTitle}» در حال اجرا است.");

            return _operationCancellation.Token;
        }
    }

    public bool RequestStop()
    {
        lock (_lock)
        {
            if (!_snapshot.IsRunning || _operationCancellation is null)
            {
                return false;
            }

            _operationCancellation.Cancel();
            _snapshot = _snapshot with
            {
                LastMessage = "درخواست توقف ثبت شد؛ عملیات متوقف می‌شود."
            };
            return true;
        }
    }

    public void Complete(bool succeeded, string message)
    {
        lock (_lock)
        {
            _snapshot = _snapshot with
            {
                IsRunning = false,
                FinishedAtUtc = DateTimeOffset.UtcNow,
                LastSucceeded = succeeded,
                LastMessage = message
            };

            _operationCancellation?.Dispose();
            _operationCancellation = null;
        }
    }
}
