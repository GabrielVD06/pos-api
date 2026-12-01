using AutoMapper;
using Pos.Application.Features.Catalog;
using Pos.Domain.Entities;

namespace Pos.Application.Mapping;

public sealed class ProductMappingProfile : Profile
{
    public ProductMappingProfile()
    {
        CreateMap<Product, ProductListItemDto>()
            .ForMember(d => d.ProductTypeName, o => o.MapFrom(s => s.ProductType.Name))
            .ForMember(d => d.CostPrice, o => o.Ignore())
            .ForMember(d => d.ImageUrl, o => o.Ignore());
    }
}
