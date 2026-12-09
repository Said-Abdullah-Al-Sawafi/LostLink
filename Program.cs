using LostLink.Data;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorPages();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddMemoryCache();
builder.Services.AddSession(options => options.Cookie.IsEssential = true);
builder.Services.AddSingleton<ApplicationState>();
builder.Services.AddScoped<LostLinkStore>();
builder.Services.AddScoped<IPasswordHasher<string>, PasswordHasher<string>>();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Login";
        options.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };
    });
builder.Services.AddAuthorization();

var app = builder.Build();

if (args is ["--set-demo-password", var username])
{
    var password = Environment.GetEnvironmentVariable("LOSTLINK_DEMO_PASSWORD");
    if (password is null || password.Length is < 10 or > 128)
        throw new InvalidOperationException("Set LOSTLINK_DEMO_PASSWORD to a password of 10 to 128 characters.");
    using var scope = app.Services.CreateScope();
    var services = scope.ServiceProvider;
    var hash = services.GetRequiredService<IPasswordHasher<string>>().HashPassword(username, password);
    if (!services.GetRequiredService<LostLinkStore>().SetDemoPassword(username, hash))
        throw new InvalidOperationException("Run Database/Setup.sql first and specify campus-admin or campus-student.");
    Console.WriteLine($"Password updated for {username}.");
    return;
}

app.UseExceptionHandler("/Error");
if (!app.Environment.IsDevelopment()) app.UseHsts();
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseStatusCodePagesWithReExecute("/Error", "?code={0}");
app.UseRouting();
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();
app.MapRazorPages();
app.Run();
