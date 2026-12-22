namespace LostLink.Models;

// Maps to dbo.Users. Named AppUser so it does not clash with Controller.User.
public class AppUser
{
    public int Id { get; set; }
    public string Username { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string Email { get; set; } = "";
    public string Phone { get; set; } = "";
    public bool IsAdmin { get; set; }

    public ICollection<LostItem> LostItems { get; set; } = [];
    public ICollection<FoundItem> FoundItems { get; set; } = [];
    public ICollection<Claim> Claims { get; set; } = [];
}
