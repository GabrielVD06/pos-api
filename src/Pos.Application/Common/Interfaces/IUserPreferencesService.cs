using Pos.Application.Features.UserPreferences;

namespace Pos.Application.Common.Interfaces;

public interface IUserPreferencesService
{
    Task<UserPreferencesDto> GetAsync(CancellationToken cancellationToken = default);
    Task<UserPreferencesDto> UpdateAsync(UpdateUserPreferencesDto dto, CancellationToken cancellationToken = default);
}
