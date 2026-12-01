using AutoMapper;
using Pos.Application.Features.Inventory.IngredientMovementTypes;
using Pos.Domain.Entities;

namespace Pos.Application.Mapping;

public sealed class IngredientMovementTypeMappingProfile : Profile
{
    public IngredientMovementTypeMappingProfile() =>
        CreateMap<IngredientMovementType, IngredientMovementTypeDto>();
}
