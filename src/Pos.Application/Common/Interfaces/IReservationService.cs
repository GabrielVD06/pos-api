using Pos.Application.Common.Models;
using Pos.Application.Features.Reservations;

namespace Pos.Application.Common.Interfaces;

public interface IReservationService
{
    Task<PagedResult<ReservationDto>> ListAsync(ListQuery query, CancellationToken cancellationToken = default);
    Task<ReservationDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ReservationDto> CreateAsync(CreateReservationDto dto, CancellationToken cancellationToken = default);
    Task<ReservationDto?> UpdateAsync(Guid id, UpdateReservationDto dto, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
