using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using LostLink.Remote.Models;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.AspNetCore.Mvc;

namespace LostLink.Remote.Services;

// Status is null when the Web API could not be reached.
public record ApiResult<T>(HttpStatusCode? Status, T? Value, string Error, IDictionary<string, string[]> FieldErrors)
{
    public bool Succeeded => Status is not null && (int)Status is >= 200 and < 300;
}

// Every request to the LostLink Web API goes through this class.
public class LostLinkApi(HttpClient http, IHttpContextAccessor accessor, ILogger<LostLinkApi> logger)
{
    private const string TokenKey = "ApiToken", UserKey = "ApiUser", CallsKey = "ApiCalls";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private ISession Session => accessor.HttpContext!.Session;
    public string BaseUrl => http.BaseAddress!.ToString();
    public string? Username => Session.GetString(UserKey);
    public bool SignedIn => Session.GetString(TokenKey) is not null;

    // ---------- account ----------

    public async Task<ApiResult<TokenResponse>> LoginAsync(LoginForm form)
    {
        var result = await SendAsync<TokenResponse>(HttpMethod.Post, "api/account/login",
            new { form.Username, form.Password });
        if (result.Succeeded)
        {
            Session.SetString(TokenKey, result.Value!.AccessToken);
            Session.SetString(UserKey, form.Username.Trim());
        }
        return result;
    }

    public void SignOut()
    {
        Session.Remove(TokenKey);
        Session.Remove(UserKey);
    }

    public Task<ApiResult<object>> RegisterAsync(RegisterForm form) =>
        SendAsync<object>(HttpMethod.Post, "api/account/register", form);

    // ---------- lost and found reports: path is "lostitems" or "founditems" ----------

    public Task<ApiResult<List<T>>> SearchReportsAsync<T>(string path, ReportSearch search) =>
        SendAsync<List<T>>(HttpMethod.Get, Query($"api/{path}", new()
        {
            ["q"] = search.Q,
            ["category"] = search.Category?.ToString(),
            ["status"] = search.Status?.ToString(),
            ["mine"] = search.Mine ? "true" : null
        }));

    public Task<ApiResult<List<Match>>> MatchesAsync(string path, int id) =>
        SendAsync<List<Match>>(HttpMethod.Get, $"api/{path}/{id}/matches");

    // ---------- claims ----------

    public Task<ApiResult<List<Claim>>> SearchClaimsAsync(string? q, ClaimStatus? status) =>
        SendAsync<List<Claim>>(HttpMethod.Get, Query("api/claims", new()
        {
            ["q"] = q,
            ["status"] = status?.ToString()
        }));

    // ---------- one record of any kind ----------

    public Task<ApiResult<T>> GetAsync<T>(string path, int id) => SendAsync<T>(HttpMethod.Get, $"api/{path}/{id}");
    public Task<ApiResult<T>> AddAsync<T>(string path, object form) => SendAsync<T>(HttpMethod.Post, $"api/{path}", form);
    public Task<ApiResult<object>> UpdateAsync(string path, int id, object form) =>
        SendAsync<object>(HttpMethod.Put, $"api/{path}/{id}", form);
    public Task<ApiResult<object>> DeleteAsync(string path, int id) =>
        SendAsync<object>(HttpMethod.Delete, $"api/{path}/{id}");

    // ---------- request log shown under each page ----------

    public List<ApiCall> TakeCalls()
    {
        var calls = ReadCalls();
        Session.Remove(CallsKey);
        return calls;
    }

    private List<ApiCall> ReadCalls() =>
        Session.GetString(CallsKey) is { } json ? JsonSerializer.Deserialize<List<ApiCall>>(json)! : [];

    private void Log(HttpMethod method, string url, HttpResponseMessage? response)
    {
        var calls = ReadCalls();
        calls.Add(new ApiCall(method.Method, "/" + url, (int?)response?.StatusCode, response?.ReasonPhrase));
        Session.SetString(CallsKey, JsonSerializer.Serialize(calls.TakeLast(8)));
    }

    // ---------- HTTP ----------

    private static string Query(string path, Dictionary<string, string?> values) =>
        QueryHelpers.AddQueryString(path, values.Where(v => !string.IsNullOrWhiteSpace(v.Value)));

    private async Task<ApiResult<T>> SendAsync<T>(HttpMethod method, string url, object? body = null)
    {
        using var request = new HttpRequestMessage(method, url);
        if (Session.GetString(TokenKey) is { } token)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null)
            request.Content = JsonContent.Create(body, body.GetType(), options: Json);

        try
        {
            using var response = await http.SendAsync(request);
            Log(method, url, response);
            if (response.IsSuccessStatusCode)
            {
                var hasBody = typeof(T) != typeof(object) && response.StatusCode != HttpStatusCode.NoContent;
                var value = hasBody ? await response.Content.ReadFromJsonAsync<T>(Json) : default;
                return new(response.StatusCode, value, "", new Dictionary<string, string[]>());
            }

            var problem = await ReadProblemAsync(response);
            return new(response.StatusCode, default, problem?.Detail ?? problem?.Title ?? "The request failed.",
                problem?.Errors ?? new Dictionary<string, string[]>());
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            logger.LogError(ex, "The Web API did not answer {Method} {Url}", method, url);
            Log(method, url, null);
            return new(null, default, $"The LostLink Web API did not answer at {BaseUrl}. Check that LostLink.Web is running.",
                new Dictionary<string, string[]>());
        }
    }

    private static async Task<ValidationProblemDetails?> ReadProblemAsync(HttpResponseMessage response)
    {
        try { return await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(Json); }
        catch (JsonException) { return null; }      // an empty or non-JSON error body
    }
}
