using AutoMapper;
using Pos.Application.Features.Procurement.Purchases;
using Pos.Domain.Entities;
using Pos.Domain.Enums;

namespace Pos.Application.Mapping;

public sealed class PurchaseMappingProfile : Profile
{
    public PurchaseMappingProfile()
    {
        CreateMap<Purchase, PurchaseDto>()
            .ForMember(d => d.ProviderName, opt => opt.MapFrom(s => s.Provider.Name))
            .ForMember(d => d.Lines, opt => opt.MapFrom(s => s.Lines));

        CreateMap<PurchaseLine, PurchaseLineDto>()
            .ForMember(d => d.IngredientName, opt => opt.MapFrom(s => s.Ingredient != null ? s.Ingredient.Name : string.Empty))
            .ForMember(d => d.IngredientUnit, opt => opt.MapFrom(s => s.Ingredient != null ? s.Ingredient.Unit : IngredientUnit.Unit))
            .ForMember(d => d.ProductName, opt => opt.MapFrom(s => s.Product != null ? s.Product.Name : null));

        CreateMap<Purchase, PurchaseListItemDto>()
            .ForMember(d => d.ProviderName, opt => opt.MapFrom(s => s.Provider.Name))
            .ForMember(d => d.LineCount, opt => opt.MapFrom(s => s.Lines.Count));
    }
}
