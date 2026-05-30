using TaxiBackend.Models;

namespace TaxiBackend.DTOs
{
    public record BookingUpdateRequest(
        string? PickupLocation,
        string? DropoffLocation,
        BookingStatus? Status,
        Guid? DriverId,
        DateTime? ScheduledAt);

    public record BookingCancelRequest(string? Reason);
}
