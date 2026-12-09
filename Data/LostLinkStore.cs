using System.Data;
using LostLink.Models;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Caching.Memory;

namespace LostLink.Data;

public sealed class LostLinkStore(IConfiguration config, IMemoryCache cache)
{
    private SqlConnection Open()
    {
        var connection = new SqlConnection(config.GetConnectionString("LostLink"));
        try { connection.Open(); }
        catch { connection.Dispose(); throw; }
        return connection;
    }

    private static SqlParameter Int(string name, int? value) =>
        new(name, SqlDbType.Int) { Value = (object?)value ?? DBNull.Value };

    private static SqlParameter Text(string name, string? value) =>
        new(name, SqlDbType.NVarChar, -1) { Value = (object?)value ?? DBNull.Value };

    private static SqlParameter Date(string name, DateTime value) =>
        new(name, SqlDbType.Date) { Value = value.Date };

    private List<T> Query<T>(string sql, Func<SqlDataReader, T> read, params SqlParameter[] parameters)
    {
        using var connection = Open();
        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddRange(parameters);
        using var reader = command.ExecuteReader();
        var rows = new List<T>();
        while (reader.Read()) rows.Add(read(reader));
        return rows;
    }

    private int Write(string sql, params SqlParameter[] parameters)
    {
        using var connection = Open();
        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddRange(parameters);
        var result = Convert.ToInt32(command.ExecuteScalar());
        cache.Remove("DashboardCounts");
        return result;
    }

    private const string LostItemColumns = "Id, ContactEmail, Category, Colour, Brand, Location, Description, Status, ReportedAt, OwnerName, DateLost, EstimatedValueOmr";

    private static LostItem ReadLostItem(SqlDataReader r) => new()
    {
        Id = r.GetInt32(0),
        ContactEmail = r.GetString(1),
        Category = (ItemCategory)r.GetInt32(2),
        Colour = r.GetString(3),
        Brand = r.IsDBNull(4) ? null : r.GetString(4),
        Location = r.GetString(5),
        Description = r.GetString(6),
        Status = (ItemStatus)r.GetInt32(7),
        ReportedAt = r.GetDateTime(8),
        OwnerName = r.GetString(9),
        DateLost = r.GetDateTime(10),
        EstimatedValueOmr = r.IsDBNull(11) ? null : r.GetInt32(11)
    };

    private const string FoundItemColumns = "Id, ContactEmail, Category, Colour, Brand, Location, Description, Status, ReportedAt, FinderName, DateFound, SecretQuestion, SecretAnswer, PickupPoint";

    private static FoundItem ReadFoundItem(SqlDataReader r) => new()
    {
        Id = r.GetInt32(0),
        ContactEmail = r.GetString(1),
        Category = (ItemCategory)r.GetInt32(2),
        Colour = r.GetString(3),
        Brand = r.IsDBNull(4) ? null : r.GetString(4),
        Location = r.GetString(5),
        Description = r.GetString(6),
        Status = (ItemStatus)r.GetInt32(7),
        ReportedAt = r.GetDateTime(8),
        FinderName = r.GetString(9),
        DateFound = r.GetDateTime(10),
        SecretQuestion = r.GetString(11),
        SecretAnswer = r.GetString(12),
        PickupPoint = r.GetString(13)
    };

    private const string ClaimColumns = "Id, FoundItemId, LostItemId, ClaimantName, ClaimantEmail, AnswerGiven, Status, SubmittedAt";

    private static Claim ReadClaim(SqlDataReader r) => new()
    {
        Id = r.GetInt32(0),
        FoundItemId = r.GetInt32(1),
        LostItemId = r.IsDBNull(2) ? null : r.GetInt32(2),
        ClaimantName = r.GetString(3),
        ClaimantEmail = r.GetString(4),
        AnswerGiven = r.GetString(5),
        Status = (ClaimStatus)r.GetInt32(6),
        SubmittedAt = r.GetDateTime(7)
    };

    public List<LostItem> LostItems => Query($"SELECT {LostItemColumns} FROM dbo.LostItems", ReadLostItem);
    public List<FoundItem> FoundItems => Query($"SELECT {FoundItemColumns} FROM dbo.FoundItems", ReadFoundItem);

    public LostItem? GetLost(int id) => Query($"SELECT {LostItemColumns} FROM dbo.LostItems WHERE Id = @id",
        ReadLostItem, Int("@id", id)).SingleOrDefault();

    public FoundItem? GetFound(int id) => Query($"SELECT {FoundItemColumns} FROM dbo.FoundItems WHERE Id = @id",
        ReadFoundItem, Int("@id", id)).SingleOrDefault();

    public List<Claim> PendingClaims() => Query($"SELECT {ClaimColumns} FROM dbo.Claims WHERE Status = 0 ORDER BY SubmittedAt", ReadClaim);

    public Claim? ApprovedClaim(int foundId, int? viewer, bool admin) => Query(
        $"SELECT {ClaimColumns} FROM dbo.Claims WHERE FoundItemId = @found AND Status = 1 AND " +
        "(@admin = 1 OR UserId = @viewer OR EXISTS (SELECT 1 FROM dbo.FoundItems WHERE Id = @found AND UserId = @viewer))",
        ReadClaim, Int("@found", foundId), Int("@viewer", viewer), Int("@admin", admin ? 1 : 0)).SingleOrDefault();

    public List<DirectoryRow> Browse() => Query(
        "SELECT Id, IsLost, Category, Colour, Brand, Location, ItemDate, Status FROM dbo.ReportDirectory ORDER BY ItemDate DESC, Id DESC",
        r => new DirectoryRow(r.GetInt32(0), r.GetBoolean(1), (ItemCategory)r.GetInt32(2),
            r.GetString(3), r.IsDBNull(4) ? null : r.GetString(4), r.GetString(5), r.GetDateTime(6), (ItemStatus)r.GetInt32(7)));

    public (int Lost, int Found, int Reunited) DashboardCounts() => cache.GetOrCreate("DashboardCounts", entry =>
    {
        entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(30);
        return Query("SELECT (SELECT COUNT(*) FROM dbo.LostItems), (SELECT COUNT(*) FROM dbo.FoundItems), " +
            "(SELECT COUNT(*) FROM dbo.Claims WHERE Status = 1)",
            r => (r.GetInt32(0), r.GetInt32(1), r.GetInt32(2))).Single();
    });

    public int AddLost(LostItem item, int userId) => Write("""
        INSERT dbo.LostItems (UserId,OwnerName,ContactEmail,Category,Colour,Brand,Location,DateLost,Description,EstimatedValueOmr)
        OUTPUT INSERTED.Id VALUES (@user,@owner,@email,@category,@colour,@brand,@location,@date,@description,@value)
        """, Int("@user", userId), Text("@owner", item.OwnerName), Text("@email", item.ContactEmail),
        Int("@category", (int)item.Category), Text("@colour", item.Colour), Text("@brand", item.Brand),
        Text("@location", item.Location), Date("@date", item.DateLost), Text("@description", item.Description),
        Int("@value", item.EstimatedValueOmr));

    public int AddFound(FoundItem item, int userId) => Write("""
        INSERT dbo.FoundItems (UserId,FinderName,ContactEmail,Category,Colour,Brand,Location,DateFound,Description,SecretQuestion,SecretAnswer,PickupPoint)
        OUTPUT INSERTED.Id VALUES (@user,@finder,@email,@category,@colour,@brand,@location,@date,@description,@question,@answer,@pickup)
        """, Int("@user", userId), Text("@finder", item.FinderName), Text("@email", item.ContactEmail),
        Int("@category", (int)item.Category), Text("@colour", item.Colour), Text("@brand", item.Brand),
        Text("@location", item.Location), Date("@date", item.DateFound), Text("@description", item.Description),
        Text("@question", item.SecretQuestion), Text("@answer", item.SecretAnswer), Text("@pickup", item.PickupPoint ?? ""));

    public int AddClaim(Claim item, int userId) => Write("""
        INSERT dbo.Claims (UserId,FoundItemId,LostItemId,ClaimantName,ClaimantEmail,AnswerGiven)
        OUTPUT INSERTED.Id
        SELECT @user, Id, (SELECT Id FROM dbo.LostItems WHERE Id = @lost AND UserId = @user AND Status = 0),
               @name,@email,@answer
        FROM dbo.FoundItems WITH (UPDLOCK, HOLDLOCK)
        WHERE Id = @found AND Status = 0 AND UserId <> @user
        """, Int("@user", userId), Int("@found", item.FoundItemId), Int("@lost", item.LostItemId),
        Text("@name", item.ClaimantName), Text("@email", item.ClaimantEmail), Text("@answer", item.AnswerGiven));

    public bool DecideClaim(int id, bool approve) => Write("""
        SET XACT_ABORT ON;
        BEGIN TRANSACTION;
        DECLARE @found int, @lost int, @status int, @changed int = 0;
        SELECT @found = FoundItemId FROM dbo.Claims WHERE Id = @id AND Status = 0;
        SELECT @status = Status FROM dbo.FoundItems WITH (UPDLOCK, HOLDLOCK) WHERE Id = @found;
        IF @status = 0 OR @approve = 0
        BEGIN
            UPDATE dbo.Claims SET Status = CASE WHEN @approve = 1 THEN 1 ELSE 2 END,
                @lost = LostItemId WHERE Id = @id AND Status = 0;
            SET @changed = @@ROWCOUNT;
            IF @approve = 1 AND @changed = 1
            BEGIN
                UPDATE dbo.FoundItems SET Status = 1 WHERE Id = @found;
                UPDATE dbo.LostItems SET Status = 1 WHERE Id = @lost AND Status = 0;
                UPDATE dbo.Claims SET Status = 2 WHERE FoundItemId = @found AND Status = 0;
            END;
        END;
        COMMIT;
        SELECT @changed;
        """, Int("@id", id), Int("@approve", approve ? 1 : 0)) == 1;

    public List<Claim> MyClaims(int userId) => Query(
        $"SELECT {ClaimColumns} FROM dbo.Claims WHERE UserId = @user ORDER BY SubmittedAt DESC",
        ReadClaim, Int("@user", userId));

    public bool WithdrawClaim(int id, int userId) => Write("""
        DELETE FROM dbo.Claims WHERE Id = @id AND UserId = @user AND Status = 0;
        SELECT @@ROWCOUNT;
        """, Int("@id", id), Int("@user", userId)) == 1;

    public Account? FindAccount(string username) => Query("""
        SELECT Id, Username, PasswordHash, IsAdmin FROM dbo.Users WHERE Username = @username
        """, r => new Account(r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetBoolean(3)),
        Text("@username", username)).SingleOrDefault();

    public void Register(string username, string hash, string email, string phone) => Write("""
        INSERT dbo.Users (Username, PasswordHash, Email, Phone) OUTPUT INSERTED.Id
        VALUES (@username,@hash,@email,@phone)
        """, Text("@username", username), Text("@hash", hash), Text("@email", email), Text("@phone", phone));

    public bool SetDemoPassword(string username, string hash) => Write("""
        UPDATE dbo.Users SET PasswordHash = @hash
        WHERE Username = @username AND Username IN (N'campus-admin', N'campus-student');
        SELECT @@ROWCOUNT;
        """, Text("@username", username), Text("@hash", hash)) == 1;
}

public sealed record DirectoryRow(int Id, bool IsLost, ItemCategory Category, string Colour,
    string? Brand, string Location, DateTime Date, ItemStatus Status)
{
    public string Summary => $"{Colour} {Brand} {Category} {(IsLost ? "lost" : "found")} at {Location} on {Date:dd MMM}".Trim();
}
