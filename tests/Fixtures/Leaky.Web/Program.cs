namespace Leaky.Web;

public static class Program
{
    public static object Compose() => new Leaky.Infrastructure.OrdersDbContext();

    public sealed class Registration
    {
        public Leaky.Infrastructure.OrdersDbContext? Uses { get; init; }
    }
}
