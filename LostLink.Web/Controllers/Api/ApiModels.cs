using LostLink.Models;

namespace LostLink.Controllers.Api;

// JSON sent to remote clients. Private fields are null unless the caller may see them.

public record MatchDto(int Score, MatchLevel Level, int ReportId, string Summary, IReadOnlyList<string> Reasons);

public record LostItemDto(int Id, ItemCategory Category, string Colour, string? Brand, string Location,
    DateTime DateLost, string Description, int? EstimatedValueOmr, ItemStatus Status, string Summary,
    bool IsOwner, string? OwnerName, string? ContactEmail)
{
    public static LostItemDto From(LostItem item, int? viewerId)
    {
        var isOwner = item.UserId == viewerId;
        return new(item.Id, item.Category, item.Colour, item.Brand, item.Location, item.DateLost,
            item.Description, item.EstimatedValueOmr, item.Status, item.Summary(), isOwner,
            isOwner ? item.OwnerName : null, isOwner ? item.ContactEmail : null);
    }
}

public record HandoverDto(string ClaimantName, string ClaimantEmail, string FinderName, string FinderEmail, string PickupPoint);

public record FoundItemDto(int Id, ItemCategory Category, string Colour, string? Brand, string Location,
    DateTime DateFound, string Description, string SecretQuestion, ItemStatus Status, string Summary,
    bool IsOwner, string? FinderName, string? ContactEmail, string? SecretAnswer, string? PickupPoint,
    HandoverDto? Handover)
{
    // approvedClaim is null unless the caller is the claimant or the finder.
    public static FoundItemDto From(FoundItem item, int? viewerId, Claim? approvedClaim = null)
    {
        var isOwner = item.UserId == viewerId;
        return new(item.Id, item.Category, item.Colour, item.Brand, item.Location, item.DateFound,
            item.Description, item.SecretQuestion, item.Status, item.Summary(), isOwner,
            isOwner ? item.FinderName : null, isOwner ? item.ContactEmail : null,
            isOwner ? item.SecretAnswer : null, isOwner ? item.PickupPoint : null,
            approvedClaim is null ? null : new(approvedClaim.ClaimantName, approvedClaim.ClaimantEmail,
                item.FinderName, item.ContactEmail, item.PickupPoint));
    }
}

public record ClaimDto(int Id, int FoundItemId, string FoundItemSummary, string SecretQuestion, int? LostItemId,
    string ClaimantName, string ClaimantEmail, string AnswerGiven, ClaimStatus Status, DateTime SubmittedAt)
{
    public static ClaimDto From(Claim claim) => new(claim.Id, claim.FoundItemId, claim.FoundItem!.Summary(),
        claim.FoundItem.SecretQuestion, claim.LostItemId, claim.ClaimantName, claim.ClaimantEmail,
        claim.AnswerGiven, claim.Status, claim.SubmittedAt);
}
