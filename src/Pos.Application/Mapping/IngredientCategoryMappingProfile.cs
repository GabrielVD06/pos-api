using AutoMapper;
using Pos.Application.Features.Catalog.IngredientCategories;
using Pos.Domain.Entities;

namespace Pos.Application.Mapping;

public sealed class IngredientCategoryMappingProfile : Profile
{
    public IngredientCategoryMappingProfile() => CreateMap<IngredientCategory, IngredientCategoryDto>();
}
