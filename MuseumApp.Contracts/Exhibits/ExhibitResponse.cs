namespace MuseumApp.Contracts.Exhibits;

public record ExhibitResponse(
    Guid Id,
    string Title,
    string Description,
    string Period,
    string Category,
    string? ImageUrl,
    string Year,
    string Location,
    bool Available,
    decimal? Price,
    decimal Rating,
    DateTime CreatedAt,
    DateTime UpdatedAt
);