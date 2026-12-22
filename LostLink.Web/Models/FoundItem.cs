namespace LostLink.Models;

public class FoundItem
{
    public int Id { get; set; }
    public int UserId { get; set; }                 // FK to dbo.Users
    public string FinderName { get; set; } = "";
    public string ContactEmail { get; set; } = "";
    public ItemCategory Category { get; set; }
    public string Colour { get; set; } = "";
    public string? Brand { get; set; }
    public string Location { get; set; } = "";
    public DateTime DateFound { get; set; }
    public string Description { get; set; } = "";
    public string SecretQuestion { get; set; } = "";
    public string SecretAnswer { get; set; } = "";
    public string PickupPoint { get; set; } = "";
    public ItemStatus Status { get; set; }
    public DateTime ReportedAt { get; set; }        // filled by the database default

    public AppUser? User { get; set; }
    public ICollection<Claim> Claims { get; set; } = [];

    public string Summary() =>
        $"{Colour} {(Brand is null ? "" : Brand + " ")}{Category} found at {Location} on {DateFound:dd MMM}";
}
