using System.Net;
using ChemEats.Tests.TestInfrastructure;
using Microsoft.JSInterop;
using Moq;
using WebApp.Infrastructure.States;

namespace ChemEats.Tests.WebApp.Infrastructure.States;

public class AuthMessageHandlerTests
{
    private readonly TestNavigationManager _navigationManager = new();
    private readonly Mock<IJSRuntime> _jsRuntimeMock = new();

    [Fact]
    public async Task SendAsync_WhenSessionExpired_ShouldNavigateToLoginWithoutFailingTheCaller()
    {
        StoreToken();
        _navigationManager.NavigateTo("menus");
        using CancellationTokenSource cancellation = new();

        Task<HttpResponseMessage> request = CreateClient(HttpStatusCode.Unauthorized).GetAsync("api/suppliers", cancellation.Token);
        await Task.WhenAny(request, Task.Delay(200));

        Assert.False(request.IsCompleted);
        Assert.Equal("http://localhost/Account/Login", _navigationManager.Uri);
        await cancellation.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => request);
    }

    [Fact]
    public async Task SendAsync_WhenGuestIsOnHomePage_ShouldReturnUnauthorizedResponse()
    {
        HttpResponseMessage response = await CreateClient(HttpStatusCode.Unauthorized).GetAsync("api/menus/active");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("http://localhost/", _navigationManager.Uri);
    }

    [Fact]
    public async Task SendAsync_WhenTokenIsRemembered_ShouldAttachItToTheRequest()
    {
        StoreToken();

        HttpResponseMessage response = await CreateClient(HttpStatusCode.OK).GetAsync("api/suppliers");

        Assert.Equal("Bearer token", response.RequestMessage!.Headers.Authorization!.ToString());
    }

    private void StoreToken() =>
        _jsRuntimeMock.Setup(runtime => runtime.InvokeAsync<string>("localStorage.getItem", It.IsAny<object?[]?>()))
            .ReturnsAsync("\"token\"");

    private HttpClient CreateClient(HttpStatusCode statusCode)
    {
        AuthMessageHandler handler = new(new SessionStorageService(_jsRuntimeMock.Object), _navigationManager)
        {
            InnerHandler = new StatusCodeHandler(statusCode)
        };

        return new HttpClient(handler) { BaseAddress = new Uri("http://localhost/") };
    }

    private sealed class StatusCodeHandler(HttpStatusCode statusCode) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(statusCode) { RequestMessage = request });
    }
}
