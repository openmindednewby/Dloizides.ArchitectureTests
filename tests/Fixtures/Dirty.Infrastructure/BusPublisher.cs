using MassTransit;

namespace Dirty.Infrastructure;

public sealed class BusPublisher
{
    public IBus? Bus { get; init; }
}
