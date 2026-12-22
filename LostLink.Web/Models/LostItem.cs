namespace LostLink.Models;

public class LostItem
{
    public int Id { get; set; }
    public int UserId { get; set; }                 // FK to dbo.Users
    public string OwnerName { get; set; } = "";
    public string ContactEmail { get; set; } = "";
    public ItemCategory Category { get; set; }
    public string Colour { get; set; } = "";
    public string? Brand { get; set; }              // not every item has one
    public string Location { get; set; } = "";
    public DateTime DateLost { get; set; }
    public string Description { get; set; } = "";
    public int? EstimatedValueOmr { get; set; }
    public ItemStatus Status { get; set; }
    public DateTime ReportedAt { get; set; }        // filled by the database default

    public AppUser? User { get; set; }
    public ICollection<Claim> Claims { get; set; } = [];

    public string Summary() =>
        $"{Colour} {(Brand is null ? "" : Brand + " ")}{Category} lost at {Location} on {DateLost:dd MMM}";
}
