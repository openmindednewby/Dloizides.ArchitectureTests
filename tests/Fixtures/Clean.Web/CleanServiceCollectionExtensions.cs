namespace Clean.Web;

public static class CleanServiceCollectionExtensions
{
    public static object AddClean() => new Clean.Infrastructure.EventStore();
}
