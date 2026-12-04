using Microsoft.AspNetCore.Components.Authorization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using Shared;
using Shared.DTOs.Employees;
using WebApp.Infrastructure.Helpers;

namespace WebApp.Infrastructure.States;

public class CustomAuthStateProvider : AuthenticationStateProvider
{
    private readonly HttpClient _httpClient;
    private readonly SessionStorageService _sessionStorage;

    private ClaimsPrincipal _currentUser = new(new ClaimsIdentity());

    public CustomAuthStateProvider(HttpClient httpClient, SessionStorageService sessionStorage)
    {
        _httpClient = httpClient;
        _sessionStorage = sessionStorage;
    }

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        string? savedToken = await _sessionStorage.GetAuthTokenAsync();

        if (string.IsNullOrWhiteSpace(savedToken))
            return new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity()));

        List<Claim> claims = JwtClaimParser.ParseClaims(savedToken).ToList();
        if (IsExpired(claims))
        {
            await _sessionStorage.RemoveAuthTokenAsync();
            _httpClient.DefaultRequestHeaders.Authorization = null;
            _currentUser = new ClaimsPrincipal(new ClaimsIdentity());
            return new AuthenticationState(_currentUser);
        }

        _httpClient.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", savedToken);

        ClaimsIdentity identity = new(claims, "jwt");
        ClaimsPrincipal user = new(identity);

        _currentUser = user;

        return new AuthenticationState(user);
    }

    public async Task<FormResult> LoginAsync(string email, string password, bool rememberMe = false)
    {
        HttpResponseMessage response = await _httpClient.PostAsJsonAsync(
            ApiRoutes.Employees.Login,
            new LoginRequestDto(email, password, rememberMe));
        if (response.StatusCode == System.Net.HttpStatusCode.Locked)
            return new FormResult { Succeeded = false, Errors = ["Too many failed attempts. The account is locked for 15 minutes."] };

        if (!response.IsSuccessStatusCode)
            return new FormResult { Succeeded = false, Errors = ["Bad Email or Password"] };

        string json = await response.Content.ReadAsStringAsync();
        JsonDocument doc = JsonDocument.Parse(json);
        string? token = doc.RootElement.GetProperty("accessToken").GetString();
        bool requiresPasswordChange = false;

        if (doc.RootElement.TryGetProperty("requiresPasswordChange", out JsonElement requiresPasswordElement)
            && requiresPasswordElement.ValueKind == JsonValueKind.True)
        {
            requiresPasswordChange = true;
        }

        if (string.IsNullOrWhiteSpace(token))
            return new FormResult { Succeeded = false, Errors = ["No token received"] };

        await _sessionStorage.SetAuthTokenAsync(token, rememberMe);

        _httpClient.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        List<Claim> claims = JwtClaimParser.ParseClaims(token).ToList();
        ClaimsIdentity identity = new(claims, "jwt");
        _currentUser = new ClaimsPrincipal(identity);

        NotifyAuthenticationStateChanged(Task.FromResult(new AuthenticationState(_currentUser)));

        return new FormResult
        {
            Succeeded = true,
            RequiresPasswordChange = requiresPasswordChange
        };
    }

    public async Task LogoutAsync()
    {
        await _sessionStorage.RemoveAuthTokenAsync();
        _httpClient.DefaultRequestHeaders.Authorization = null;

        _currentUser = new ClaimsPrincipal(new ClaimsIdentity());

        NotifyAuthenticationStateChanged(
            Task.FromResult(new AuthenticationState(_currentUser)));
    }   

    private static bool IsExpired(IEnumerable<Claim> claims) =>
        long.TryParse(claims.FirstOrDefault(claim => claim.Type == "exp")?.Value, out long expiresAt)
        && DateTimeOffset.FromUnixTimeSeconds(expiresAt) <= DateTimeOffset.UtcNow;

    public class FormResult
    {
        public bool Succeeded { get; set; }
        public bool RequiresPasswordChange { get; set; }
        public string[] Errors { get; set; } = Array.Empty<string>();
    }
}