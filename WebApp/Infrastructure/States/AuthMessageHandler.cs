using System.Net;
using System.Net.Http.Headers;
using Microsoft.AspNetCore.Components;
using Shared;

namespace WebApp.Infrastructure.States;

/// <summary>
/// Attaches the stored token to API requests and sends the user to the login page when the API answers 401.
/// </summary>
public class AuthMessageHandler : DelegatingHandler
{
    private const string LoginPage = "Account/Login";

    private readonly SessionStorageService _sessionStorage;
    private readonly NavigationManager _navigationManager;

    public AuthMessageHandler(SessionStorageService sessionStorage, NavigationManager navigationManager)
    {
        _sessionStorage = sessionStorage;
        _navigationManager = navigationManager;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        // A 401 from the login endpoint means wrong credentials, not an expired session.
        if (request.RequestUri?.AbsolutePath == $"/{ApiRoutes.Employees.Login}")
            return await base.SendAsync(request, cancellationToken);

        // Pages can send requests before the authentication state has set the default header.
        if (request.Headers.Authorization is null)
        {
            string? token = await _sessionStorage.GetAuthTokenAsync();
            if (!string.IsNullOrWhiteSpace(token))
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        HttpResponseMessage response = await base.SendAsync(request, cancellationToken);
        if (response.StatusCode != HttpStatusCode.Unauthorized || !ShouldRedirectToLogin(request))
            return response;

        response.Dispose();
        await _sessionStorage.RemoveAuthTokenAsync();
        _navigationManager.NavigateTo(LoginPage, forceLoad: true);

        // The page is being replaced: keep the caller waiting so it does not render an error in the meantime.
        await Task.Delay(Timeout.Infinite, cancellationToken);
        throw new OperationCanceledException(cancellationToken);
    }

    private bool ShouldRedirectToLogin(HttpRequestMessage request)
    {
        string page = _navigationManager.ToBaseRelativePath(_navigationManager.Uri).Split('?', '#')[0];
        if (page.Equals(LoginPage, StringComparison.OrdinalIgnoreCase))
            return false;

        // Guests may stay on the home page.
        return page.Length > 0 || request.Headers.Authorization is not null;
    }
}
