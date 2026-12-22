namespace LostLink.Remote.Models;

// Shapes of the JSON returned by the LostLink Web API.

public enum ItemCategory { Electronics, Keys, Wallets, Bags, Clothing, Documents, Accessories, Jewellery, Other }
public enum ItemStatus { Active, Matched, Resolved, Withdrawn }
public enum ClaimStatus { Pending, Approved, Rejected }

public record Match(int Score, string Level, int ReportId, string Summary, List<string> Reasons);

public record LostItem(int Id, ItemCategory Category, string Colour, string? Brand, string Location,
    DateTime DateLost, string Description, int? EstimatedValueOmr, ItemStatus Status, string Summary,
    bool IsOwner, string? OwnerName, string? ContactEmail);

public record Handover(string ClaimantName, string ClaimantEmail, string FinderName, string FinderEmail, string PickupPoint);

public record FoundItem(int Id, ItemCategory Category, string Colour, string? Brand, string Location,
    DateTime DateFound, string Description, string SecretQuestion, ItemStatus Status, string Summary,
    bool IsOwner, string? FinderName, string? ContactEmail, string? SecretAnswer, string? PickupPoint,
    Handover? Handover);

public record Claim(int Id, int FoundItemId, string FoundItemSummary, string SecretQuestion, int? LostItemId,
    string ClaimantName, string ClaimantEmail, string AnswerGiven, ClaimStatus Status, DateTime SubmittedAt);

public record TokenResponse(string AccessToken, int ExpiresIn);
