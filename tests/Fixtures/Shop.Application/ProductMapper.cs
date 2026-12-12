namespace Shop.Application;

[Riok.Mapperly.Abstractions.Mapper]
public sealed class ProductMapper
{
    public string? ToName(Shop.Domain.Product product) => product.Name;
}
