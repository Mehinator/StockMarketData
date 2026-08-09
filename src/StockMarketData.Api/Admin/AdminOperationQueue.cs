using System.Threading.Channels;

namespace StockMarketData.Api.Admin;

public sealed class AdminOperationQueue : IAdminOperationDispatcher
{
    private readonly Channel<AdminOperationRequest> _channel =
        Channel.CreateBounded<AdminOperationRequest>(new BoundedChannelOptions(20)
        {
            SingleReader = true,
            SingleWriter = false,
            FullMode = BoundedChannelFullMode.Wait
        });

    public bool TryEnqueue(AdminOperationRequest operation) =>
        _channel.Writer.TryWrite(operation);

    public IAsyncEnumerable<AdminOperationRequest> ReadAllAsync(
        CancellationToken cancellationToken) =>
        _channel.Reader.ReadAllAsync(cancellationToken);
}
