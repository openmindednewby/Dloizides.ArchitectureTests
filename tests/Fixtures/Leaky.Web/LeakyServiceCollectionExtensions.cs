namespace Leaky.Web;

public static class LeakyServiceCollectionExtensions
{
    public static object AddLeaky() => new Leaky.Infrastructure.OrdersDbContext();
}
