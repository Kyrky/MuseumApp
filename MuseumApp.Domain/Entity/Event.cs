namespace MuseumApp.Domain.Entity;

public class Event
{
    public Guid Id { get; private set; }
    public string Title { get; private set; }
    public string Description { get; private set; }
    public DateTime EventDate { get; private set; }
    public string EventTime { get; private set; }
    public string Location { get; private set; }
    public string Type { get; private set; }
    public decimal? Price { get; private set; }
    public int MaxParticipants { get; private set; }
    public int CurrentParticipants { get; private set; }
    public bool IsActive { get; private set; }
    public string? ImageUrl { get; private set; }
    public DateTime CreatedAt { get; internal set; }
    public DateTime UpdatedAt { get; internal set; }

    public Event(
        string title,
        string description,
        DateTime eventDate,
        string eventTime,
        string location,
        string type,
        int maxParticipants = 50,
        decimal? price = null,
        string? imageUrl = null)
    {
        Id = Guid.NewGuid();
        Title = title ?? throw new ArgumentNullException(nameof(title));
        Description = description ?? throw new ArgumentNullException(nameof(description));
        EventDate = eventDate;
        EventTime = eventTime ?? throw new ArgumentNullException(nameof(eventTime));
        Location = location ?? throw new ArgumentNullException(nameof(location));
        Type = type ?? throw new ArgumentNullException(nameof(type));
        MaxParticipants = maxParticipants > 0 ? maxParticipants : 50;
        CurrentParticipants = 0;
        Price = price;
        ImageUrl = imageUrl;
        IsActive = true;
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    public void UpdateDetails(
        string title,
        string description,
        DateTime eventDate,
        string eventTime,
        string location,
        string type,
        int? maxParticipants = null,
        decimal? price = null,
        string? imageUrl = null)
    {
        Title = title ?? throw new ArgumentNullException(nameof(title));
        Description = description ?? throw new ArgumentNullException(nameof(description));
        EventDate = eventDate;
        EventTime = eventTime ?? throw new ArgumentNullException(nameof(eventTime));
        Location = location ?? throw new ArgumentNullException(nameof(location));
        Type = type ?? throw new ArgumentNullException(nameof(type));

        if (maxParticipants.HasValue && maxParticipants.Value > 0)
            MaxParticipants = maxParticipants.Value;

        if (price.HasValue) Price = price.Value;
        if (imageUrl != null) ImageUrl = imageUrl;

        UpdatedAt = DateTime.UtcNow;
    }

    public void AddParticipants(int count)
    {
        if (count <= 0) return;

        CurrentParticipants = Math.Min(CurrentParticipants + count, MaxParticipants);
        UpdatedAt = DateTime.UtcNow;
    }

    public void RemoveParticipants(int count)
    {
        if (count <= 0) return;

        CurrentParticipants = Math.Max(CurrentParticipants - count, 0);
        UpdatedAt = DateTime.UtcNow;
    }

    public void SetActive(bool isActive)
    {
        IsActive = isActive;
        UpdatedAt = DateTime.UtcNow;
    }

    public bool HasAvailableSpots()
    {
        return CurrentParticipants < MaxParticipants && IsActive;
    }

    public int AvailableSpots()
    {
        return Math.Max(MaxParticipants - CurrentParticipants, 0);
    }

    public bool IsUpcoming()
    {
        return EventDate > DateTime.UtcNow;
    }

    public bool IsPast()
    {
        return EventDate < DateTime.UtcNow;
    }
}