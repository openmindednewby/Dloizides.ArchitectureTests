using MassTransit;

namespace Dirty.Application;

public sealed class OrderPublisher
{
    public IBus? Bus { get; init; }
}
