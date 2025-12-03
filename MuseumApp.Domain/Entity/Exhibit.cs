namespace MuseumApp.Domain.Entity;

public class Exhibit
{
    public Guid Id { get; private set; }
    public string Title { get; private set; }
    public string Description { get; private set; }
    public string Period { get; private set; }
    public string Category { get; private set; }
    public string? ImageUrl { get; private set; }
    public string Year { get; private set; }
    public string Location { get; private set; }
    public bool Available { get; private set; }
    public decimal? Price { get; private set; }
    public decimal Rating { get; private set; }
    public DateTime CreatedAt { get; internal set; }
    public DateTime UpdatedAt { get; internal set; }

    public Exhibit(
        string title,
        string description,
        string period,
        string category,
        string year,
        string location,
        decimal rating = 0,
        bool available = true,
        decimal? price = null,
        string? imageUrl = null)
    {
        Id = Guid.NewGuid();
        Title = title ?? throw new ArgumentNullException(nameof(title));
        Description = description ?? throw new ArgumentNullException(nameof(description));
        Period = period ?? throw new ArgumentNullException(nameof(period));
        Category = category ?? throw new ArgumentNullException(nameof(category));
        Year = year ?? throw new ArgumentNullException(nameof(year));
        Location = location ?? throw new ArgumentNullException(nameof(location));
        Rating = rating >= 0 && rating <= 5 ? rating : 0;
        Available = available;
        Price = price;
        ImageUrl = imageUrl;
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    public void UpdateDetails(
        string title,
        string description,
        string period,
        string category,
        string year,
        string location,
        decimal? price = null,
        string? imageUrl = null,
        bool? available = null,
        decimal? rating = null)
    {
        Title = title ?? throw new ArgumentNullException(nameof(title));
        Description = description ?? throw new ArgumentNullException(nameof(description));
        Period = period ?? throw new ArgumentNullException(nameof(period));
        Category = category ?? throw new ArgumentNullException(nameof(category));
        Year = year ?? throw new ArgumentNullException(nameof(year));
        Location = location ?? throw new ArgumentNullException(nameof(location));

        if (price.HasValue) Price = price.Value;
        if (imageUrl != null) ImageUrl = imageUrl;
        if (available.HasValue) Available = available.Value;
        if (rating.HasValue && rating.Value >= 0 && rating.Value <= 5) Rating = rating.Value;

        UpdatedAt = DateTime.UtcNow;
    }

    public void SetAvailability(bool available)
    {
        Available = available;
        UpdatedAt = DateTime.UtcNow;
    }
}