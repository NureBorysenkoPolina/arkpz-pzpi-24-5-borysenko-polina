using Clinic.Api.Data.Entities;

namespace Clinic.Api.Interfaces;

public interface IAppointmentService
{
    Task<IReadOnlyList<Appointment>> GetAllAsync(CancellationToken cancellationToken);
    Task<Appointment?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<Appointment> CreateAsync(Appointment appointment, CancellationToken cancellationToken);
    Task<bool> UpdateAsync(Guid id, Appointment appointment, CancellationToken cancellationToken);
    Task<bool> ConfirmAsync(Guid id, CancellationToken cancellationToken);
    Task<bool> CancelAsync(Guid id, CancellationToken cancellationToken);
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken);
}
