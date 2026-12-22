using System.Text.Json.Serialization;
using LostLink.Data;
using LostLink.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddDbContext<LostLinkContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("LostLink")));
builder.Services.AddScoped<ReportService>();
builder.Services.AddScoped<ClaimService>();
builder.Services.AddScoped<AccountService>();
builder.Services.AddScoped<IPasswordHasher<string>, PasswordHasher<string>>();

builder.Services.AddDistributedMemoryCache();
builder.Services.AddMemoryCache();
builder.Services.AddSession(options => options.Cookie.IsEssential = true);
builder.Services.AddSingleton<ApplicationState>();
builder.Services.AddProblemDetails();

// The MVC pages sign in with a cookie. The Web API uses a bearer token instead.
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };
        options.Events.OnValidatePrincipal = async context =>
        {
            var accounts = context.HttpContext.RequestServices.GetRequiredService<AccountService>();
            var user = context.Principal!;
            if (user.FindUserId() is not int id || !await accounts.IsCurrentAsync(id, user.IsAdmin()))
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync();
            }
        };
    })
    .AddBearerToken(BearerTokenDefaults.AuthenticationScheme);
builder.Services.AddAuthorization();

var app = builder.Build();

if (args is ["--set-demo-password", var username])
{
    var password = Environment.GetEnvironmentVariable("LOSTLINK_DEMO_PASSWORD");
    if (password is null || password.Length is < 10 or > 128)
        throw new InvalidOperationException("Set LOSTLINK_DEMO_PASSWORD to a password of 10 to 128 characters.");
    using var scope = app.Services.CreateScope();
    if (!await scope.ServiceProvider.GetRequiredService<AccountService>().SetDemoPasswordAsync(username, password))
        throw new InvalidOperationException("Run Database/Setup.sql first and name one of its sample accounts.");
    Console.WriteLine($"Password updated for {username}.");
    return;
}

// API callers get JSON problem details, page visitors get the error page.
app.UseWhen(context => context.Request.Path.StartsWithSegments("/api"), api =>
{
    api.UseExceptionHandler();
    api.UseStatusCodePages();
});
app.UseWhen(context => !context.Request.Path.StartsWithSegments("/api"), pages =>
{
    pages.UseExceptionHandler("/Home/Error");
    pages.UseStatusCodePagesWithReExecute("/Home/Error", "?code={0}");
});

if (!app.Environment.IsDevelopment()) app.UseHsts();
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");
app.Run();
