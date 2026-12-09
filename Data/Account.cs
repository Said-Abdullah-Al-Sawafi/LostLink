namespace LostLink.Data;

public sealed record Account(int Id, string Username, string PasswordHash, bool IsAdmin);
