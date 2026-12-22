namespace LostLink.Models;

public class Claim
{
    public int Id { get; set; }
    public int UserId { get; set; }                 // FK to dbo.Users
    public int FoundItemId { get; set; }            // FK to dbo.FoundItems
    public int? LostItemId { get; set; }            // optional FK to dbo.LostItems
    public string ClaimantName { get; set; } = "";
    public string ClaimantEmail { get; set; } = "";
    public string AnswerGiven { get; set; } = "";
    public ClaimStatus Status { get; set; }
    public DateTime SubmittedAt { get; set; }       // filled by the database default

    public AppUser? User { get; set; }
    public FoundItem? FoundItem { get; set; }
    public LostItem? LostItem { get; set; }

    // word-overlap pre-check shown to the admin next to the expected answer
    public int AnswerOverlap(FoundItem found)
    {
        var expected = TextHelpers.Words(found.SecretAnswer);
        if (expected.Count == 0) return 0;
        var given = TextHelpers.Words(AnswerGiven);
        return (int)Math.Round(100.0 * expected.Intersect(given).Count() / expected.Count);
    }
}
