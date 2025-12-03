namespace MuseumApp.Domain.Entity;

public class Category
{
    public Guid Id { get; private set; }
    public string Name { get; private set; }
    public string? Description { get; private set; }
    public string? Icon { get; private set; }
    public int DisplayOrder { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; internal set; }
    public DateTime UpdatedAt { get; internal set; }

    // Navigation property for related exhibits
    public virtual ICollection<Exhibit> Exhibits { get; private set; } = new List<Exhibit>();

    public Category(
        string name,
        string? description = null,
        string? icon = null,
        int displayOrder = 0)
    {
        Id = Guid.NewGuid();
        Name = name ?? throw new ArgumentNullException(nameof(name));
        Description = description;
        Icon = icon;
        DisplayOrder = displayOrder;
        IsActive = true;
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    public void UpdateDetails(
        string name,
        string? description = null,
        string? icon = null,
        int? displayOrder = null)
    {
        Name = name ?? throw new ArgumentNullException(nameof(name));
        Description = description;
        Icon = icon;

        if (displayOrder.HasValue)
            DisplayOrder = displayOrder.Value;

        UpdatedAt = DateTime.UtcNow;
    }

    public void SetActive(bool isActive)
    {
        IsActive = isActive;
        UpdatedAt = DateTime.UtcNow;
    }

    public void UpdateDisplayOrder(int order)
    {
        DisplayOrder = order;
        UpdatedAt = DateTime.UtcNow;
    }
}