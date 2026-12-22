using LostLink.Remote.Services;

var builder = WebApplication.CreateBuilder(args);

// This application has no database. Everything goes through the LostLink Web API.
builder.Services.AddHttpClient<LostLinkApi>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["ApiBaseUrl"]
        ?? throw new InvalidOperationException("Set ApiBaseUrl in appsettings.json."));
    client.Timeout = TimeSpan.FromSeconds(15);
});
builder.Services.AddHttpContextAccessor();
builder.Services.AddDistributedMemoryCache();

// Browsers share cookies between ports on localhost, so the names must differ from LostLink.Web.
builder.Services.AddSession(options =>
{
    options.Cookie.Name = "LostLink.Remote.Session";
    options.Cookie.IsEssential = true;
});
builder.Services.AddAntiforgery(options => options.Cookie.Name = "LostLink.Remote.Antiforgery");
builder.Services.AddControllersWithViews().AddSessionStateTempDataProvider();

var app = builder.Build();
app.UseExceptionHandler("/Home/Error");
app.UseStatusCodePagesWithReExecute("/Home/Error", "?code={0}");
if (!app.Environment.IsDevelopment()) app.UseHsts();
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");
app.Run();
