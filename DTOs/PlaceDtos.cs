namespace TaxiBackend.DTOs
{
    public record PlaceSuggestionDto(
        string Label,
        string DisplayName,
        double Latitude,
        double Longitude
    );
}
