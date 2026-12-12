namespace Leaky.Web;

public sealed class OrdersEndpoint
{
    public Leaky.Infrastructure.OrdersDbContext? Uses { get; init; }
}
