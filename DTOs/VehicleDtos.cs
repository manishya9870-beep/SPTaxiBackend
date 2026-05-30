namespace TaxiBackend.DTOs
{
    public record VehicleListItemDto(
        Guid Id,
        string PlateNumber,
        string Model,
        int Capacity,
        string Status,
        Guid? AssignedDriverId,
        string? AssignedDriverName);

    public record AssignVehicleDriverRequest(Guid? DriverId);
}
