using System.Text;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.JSInterop;
using Moq;
using WebApp.Infrastructure.States;

namespace ChemEats.Tests.WebApp.Infrastructure.States;

public class CustomAuthStateProviderTests
{
    [Theory]
    [InlineData(60, true)]
    [InlineData(-60, false)]
    public async Task GetAuthenticationStateAsync_WhenTokenIsRemembered_ShouldAuthenticateOnlyUntilItExpires(int expiresInMinutes, bool expected)
    {
        long expiresAt = DateTimeOffset.UtcNow.AddMinutes(expiresInMinutes).ToUnixTimeSeconds();
        string payload = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{{\"name\":\"MM\",\"exp\":{expiresAt}}}")).TrimEnd('=');
        Mock<IJSRuntime> jsRuntimeMock = new();
        jsRuntimeMock.Setup(runtime => runtime.InvokeAsync<string>("localStorage.getItem", It.IsAny<object?[]?>()))
            .ReturnsAsync($"\"e30.{payload}.signature\"");
        CustomAuthStateProvider provider = new(new HttpClient(), new SessionStorageService(jsRuntimeMock.Object));

        AuthenticationState state = await provider.GetAuthenticationStateAsync();

        Assert.Equal(expected, state.User.Identity!.IsAuthenticated);
    }
}
