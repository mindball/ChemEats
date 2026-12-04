
using System.Text.Json;
using Microsoft.JSInterop;

namespace WebApp.Infrastructure.States;


public class SessionStorageService
{
    private const string AuthTokenKey = "authToken";

    private readonly IJSRuntime _js;

    public SessionStorageService(IJSRuntime js)
    {
        _js = js;
    }

    public async Task SetItemAsync<T>(string key, T value)
    {
        await _js.InvokeVoidAsync("sessionStorage.setItem", key, JsonSerializer.Serialize(value));
    }

    public async Task<T?> GetItemAsync<T>(string key)
    {
        string? json = await _js.InvokeAsync<string>("sessionStorage.getItem", key);
        if (string.IsNullOrEmpty(json))
            return default;

        return JsonSerializer.Deserialize<T>(json);
    }

    public async Task RemoveItemAsync(string key)
    {
        await _js.InvokeVoidAsync("sessionStorage.removeItem", key);
    }

    // "Remember me" keeps the token in localStorage: sessionStorage is wiped when the installed PWA is closed.
    public async Task SetAuthTokenAsync(string token, bool rememberMe)
    {
        await RemoveAuthTokenAsync();

        if (rememberMe)
            await _js.InvokeVoidAsync("localStorage.setItem", AuthTokenKey, JsonSerializer.Serialize(token));
        else
            await SetItemAsync(AuthTokenKey, token);
    }

    public async Task<string?> GetAuthTokenAsync()
    {
        string? token = await GetItemAsync<string>(AuthTokenKey);
        if (!string.IsNullOrWhiteSpace(token))
            return token;

        string? json = await _js.InvokeAsync<string>("localStorage.getItem", AuthTokenKey);
        return string.IsNullOrEmpty(json) ? null : JsonSerializer.Deserialize<string>(json);
    }

    public async Task RemoveAuthTokenAsync()
    {
        await RemoveItemAsync(AuthTokenKey);
        await _js.InvokeVoidAsync("localStorage.removeItem", AuthTokenKey);
    }
}
