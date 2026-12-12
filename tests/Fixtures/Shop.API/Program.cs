namespace Shop.API;

public static class Program
{
    public static object Compose() => new Shop.Infrastructure.ProductStore();
}
