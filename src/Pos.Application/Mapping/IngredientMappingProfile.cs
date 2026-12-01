using AutoMapper;
using Pos.Application.Features.Catalog.Ingredients;
using Pos.Domain.Entities;

namespace Pos.Application.Mapping;

public sealed class IngredientMappingProfile : Profile
{
    public IngredientMappingProfile()
    {
        CreateMap<Ingredient, IngredientDto>()
            .ForMember(d => d.IngredientCategoryName, o => o.MapFrom(s => s.IngredientCategory.Name));
    }
}
