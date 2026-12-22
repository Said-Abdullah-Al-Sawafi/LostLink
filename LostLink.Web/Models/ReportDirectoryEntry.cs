namespace LostLink.Models;

// One row of the dbo.ReportDirectory view, which combines lost and found reports.
public class ReportDirectoryEntry
{
    public int Id { get; set; }
    public bool IsLost { get; set; }
    public ItemCategory Category { get; set; }
    public string Colour { get; set; } = "";
    public string? Brand { get; set; }
    public string Location { get; set; } = "";
    public DateTime ItemDate { get; set; }
    public ItemStatus Status { get; set; }

    public string Summary => $"{Colour} {(Brand is null ? "" : Brand + " ")}{Category}";
}
