using AutoMapper;
using Pos.Application.Features.Catalog.ProductTypes;
using Pos.Application.Features.Crm.Customers;
using Pos.Application.Features.Operations.DiningTables;
using Pos.Application.Features.Organization.Employees;
using Pos.Application.Features.Procurement.Providers;
using Pos.Application.Features.Reservations;
using Pos.Domain.Entities;

namespace Pos.Application.Mapping;

public sealed class ProductTypeMappingProfile : Profile
{
    public ProductTypeMappingProfile() => CreateMap<ProductType, ProductTypeDto>();
}

public sealed class ProviderMappingProfile : Profile
{
    public ProviderMappingProfile() => CreateMap<Provider, ProviderDto>();
}

public sealed class EmployeeMappingProfile : Profile
{
    public EmployeeMappingProfile() => CreateMap<Employee, EmployeeDto>();
}

public sealed class DiningTableMappingProfile : Profile
{
    public DiningTableMappingProfile() => CreateMap<DiningTable, DiningTableDto>();
}

public sealed class CustomerMappingProfile : Profile
{
    public CustomerMappingProfile() => CreateMap<Customer, CustomerDto>();
}

public sealed class ReservationMappingProfile : Profile
{
    public ReservationMappingProfile() =>
        CreateMap<Reservation, ReservationDto>()
            .ForMember(d => d.DiningTableIds, opt => opt.Ignore());
}
