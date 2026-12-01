using Pos.Application.Common.Models;
using Pos.Application.Features.Organization.Employees;

namespace Pos.Application.Common.Interfaces;

public interface IEmployeeService
{
    Task<PagedResult<EmployeeDto>> ListAsync(ListQuery query, CancellationToken cancellationToken = default);
    Task<EmployeeDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<EmployeeDto> CreateAsync(CreateEmployeeDto dto, CancellationToken cancellationToken = default);
    Task<EmployeeDto?> UpdateAsync(Guid id, UpdateEmployeeDto dto, CancellationToken cancellationToken = default);
    Task<bool> SoftDeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
