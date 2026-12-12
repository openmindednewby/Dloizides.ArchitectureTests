namespace Leaky.Infrastructure;

public sealed class AutoMapperProfile
{
    public AutoMapper.Mapper? Uses { get; init; }
}

public sealed class MapsterMapping
{
    public MapsterMapper.Mapper? Uses { get; init; }
}

public sealed class ExpressMapping
{
    public ExpressMapper.Mapper? Uses { get; init; }
}

public sealed class TinyMapping
{
    public object Map(object source) => new Nelibur.ObjectMapper.TinyMapper().Map(source);
}
