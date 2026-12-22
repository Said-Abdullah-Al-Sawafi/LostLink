using System.ComponentModel.DataAnnotations;
using LostLink.Models;

namespace LostLink.ViewModels;

// The fields a user may send. The MVC forms and the Web API share these classes,
// so both apply the same validation and neither can set Id, UserId or Status.

public sealed class NotInFutureAttribute() : ValidationAttribute("Choose today or an earlier date.")
{
    public override bool IsValid(object? value) => value is not DateTime date || date.Date <= DateTime.Today;
}

public abstract class ItemForm
{
    [Required, EmailAddress, StringLength(100)]
    [Display(Name = "Contact email")]
    public string ContactEmail { get; set; } = "";

    [Required, EnumDataType(typeof(ItemCategory))]
    public ItemCategory? Category { get; set; }

    [Required, StringLength(30)]
    public string Colour { get; set; } = "";

    [StringLength(30)]
    public string? Brand { get; set; }

    [Required, StringLength(400, MinimumLength = 10)]
    public string Description { get; set; } = "";
}

public class LostItemForm : ItemForm
{
    [Required, StringLength(60, MinimumLength = 2)]
    [Display(Name = "Your name")]
    public string OwnerName { get; set; } = "";

    [Required, StringLength(60)]
    [Display(Name = "Where you lost it")]
    public string Location { get; set; } = "";

    [Required, DataType(DataType.Date), NotInFuture]
    [Display(Name = "Date lost")]
    public DateTime? DateLost { get; set; }

    [Range(0, 5000)]
    [Display(Name = "Estimated value (OMR)")]
    public int? EstimatedValueOmr { get; set; }

    public static LostItemForm From(LostItem item) => new()
    {
        OwnerName = item.OwnerName, ContactEmail = item.ContactEmail, Category = item.Category,
        Colour = item.Colour, Brand = item.Brand, Location = item.Location, DateLost = item.DateLost,
        Description = item.Description, EstimatedValueOmr = item.EstimatedValueOmr
    };

    public void CopyTo(LostItem item)
    {
        item.OwnerName = OwnerName.Trim();
        item.ContactEmail = ContactEmail.Trim();
        item.Category = Category!.Value;
        item.Colour = Colour.Trim();
        item.Brand = string.IsNullOrWhiteSpace(Brand) ? null : Brand.Trim();
        item.Location = Location.Trim();
        item.DateLost = DateLost!.Value.Date;
        item.Description = Description.Trim();
        item.EstimatedValueOmr = EstimatedValueOmr;
    }
}

public class FoundItemForm : ItemForm
{
    [Required, StringLength(60, MinimumLength = 2)]
    [Display(Name = "Finder name")]
    public string FinderName { get; set; } = "";

    [Required, StringLength(60)]
    [Display(Name = "Where it was found")]
    public string Location { get; set; } = "";

    [Required, DataType(DataType.Date), NotInFuture]
    [Display(Name = "Date found")]
    public DateTime? DateFound { get; set; }

    [Required, StringLength(200, MinimumLength = 8)]
    [Display(Name = "Secret question (only the real owner can answer)")]
    public string SecretQuestion { get; set; } = "";

    [Required, StringLength(200, MinimumLength = 2)]
    [Display(Name = "Expected answer")]
    public string SecretAnswer { get; set; } = "";

    [StringLength(100)]
    [Display(Name = "Pickup point")]
    public string? PickupPoint { get; set; }

    public static FoundItemForm From(FoundItem item) => new()
    {
        FinderName = item.FinderName, ContactEmail = item.ContactEmail, Category = item.Category,
        Colour = item.Colour, Brand = item.Brand, Location = item.Location, DateFound = item.DateFound,
        Description = item.Description, SecretQuestion = item.SecretQuestion,
        SecretAnswer = item.SecretAnswer, PickupPoint = item.PickupPoint
    };

    public void CopyTo(FoundItem item)
    {
        item.FinderName = FinderName.Trim();
        item.ContactEmail = ContactEmail.Trim();
        item.Category = Category!.Value;
        item.Colour = Colour.Trim();
        item.Brand = string.IsNullOrWhiteSpace(Brand) ? null : Brand.Trim();
        item.Location = Location.Trim();
        item.DateFound = DateFound!.Value.Date;
        item.Description = Description.Trim();
        item.SecretQuestion = SecretQuestion.Trim();
        item.SecretAnswer = SecretAnswer.Trim();
        item.PickupPoint = PickupPoint?.Trim() ?? "";
    }
}

public class ClaimForm
{
    [Range(1, int.MaxValue, ErrorMessage = "Choose a found item.")]
    public int FoundItemId { get; set; }

    [Display(Name = "Link one of my lost reports")]
    public int? LostItemId { get; set; }

    [Required, StringLength(60, MinimumLength = 2)]
    [Display(Name = "Your name")]
    public string ClaimantName { get; set; } = "";

    [Required, EmailAddress, StringLength(100)]
    [Display(Name = "Contact email")]
    public string ClaimantEmail { get; set; } = "";

    [Required, StringLength(200, MinimumLength = 2)]
    [Display(Name = "Your answer")]
    public string AnswerGiven { get; set; } = "";

    public static ClaimForm From(Claim claim) => new()
    {
        FoundItemId = claim.FoundItemId, LostItemId = claim.LostItemId, ClaimantName = claim.ClaimantName,
        ClaimantEmail = claim.ClaimantEmail, AnswerGiven = claim.AnswerGiven
    };
}

public class LoginForm
{
    [Required, StringLength(40)]
    public string Username { get; set; } = "";

    [Required, DataType(DataType.Password), StringLength(128)]
    public string Password { get; set; } = "";

    [Display(Name = "Keep me signed in")]
    public bool RememberMe { get; set; }

    public string? ReturnUrl { get; set; }
}

public class RegisterForm
{
    [Required, RegularExpression("[a-zA-Z0-9_-]{3,40}",
        ErrorMessage = "Use 3 to 40 letters, digits, underscores or hyphens.")]
    public string Username { get; set; } = "";

    [Required, EmailAddress, StringLength(100)]
    public string Email { get; set; } = "";

    [Required, Phone, StringLength(25)]
    public string Phone { get; set; } = "";

    [Required, DataType(DataType.Password), StringLength(128, MinimumLength = 10)]
    public string Password { get; set; } = "";
}

public class CreateUserForm : RegisterForm
{
    [Display(Name = "Administrator")]
    public bool IsAdmin { get; set; }
}

public class EditUserForm
{
    public int Id { get; set; }
    public string? Username { get; set; }           // shown, never changed

    [Required, EmailAddress, StringLength(100)]
    public string Email { get; set; } = "";

    [Required, Phone, StringLength(25)]
    public string Phone { get; set; } = "";

    [Display(Name = "Administrator")]
    public bool IsAdmin { get; set; }
}
