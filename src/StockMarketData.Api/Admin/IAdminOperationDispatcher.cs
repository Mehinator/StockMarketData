namespace StockMarketData.Api.Admin;

public interface IAdminOperationDispatcher
{
    bool TryEnqueue(AdminOperationRequest operation);
}
