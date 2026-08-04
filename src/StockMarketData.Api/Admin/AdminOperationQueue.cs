using System.Threading.Channels;

namespace StockMarketData.Api.Admin;

public sealed class AdminOperationQueue : IAdminOperationDispatcher
{
    private readonly Channel<AdminOperationType> _channel =
        Channel.CreateBounded<AdminOperationType>(new BoundedChannelOptions(20)
        {
            SingleReader = true,
            SingleWriter = false,
            FullMode = BoundedChannelFullMode.Wait
        });

    public bool TryEnqueue(AdminOperationType operationType) =>
        _channel.Writer.TryWrite(operationType);

    public IAsyncEnumerable<AdminOperationType> ReadAllAsync(
        CancellationToken cancellationToken) =>
        _channel.Reader.ReadAllAsync(cancellationToken);
}
