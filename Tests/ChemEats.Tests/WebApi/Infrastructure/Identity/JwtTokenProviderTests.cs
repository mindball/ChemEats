using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Domain.Infrastructure.Identity;
using WebApi.Infrastructure.Identity;

namespace ChemEats.Tests.WebApi.Infrastructure.Identity;

public class JwtTokenProviderTests
{
    [Fact]
    public void GenerateToken_WhenUserIsNull_ShouldThrow()
    {
        JwtTokenProvider provider = CreateProvider();

        Assert.Throws<ArgumentNullException>(() => provider.GenerateToken(null!, []));
    }

    [Fact]
    public void GenerateToken_WhenUserNameOrEmailMissing_ShouldThrow()
    {
        JwtTokenProvider provider = CreateProvider();
        ApplicationUser user = new()
        {
            Id = Guid.NewGuid().ToString(),
            UserName = null,
            Email = "mail@cpachem.com"
        };

        Assert.Throws<ArgumentException>(() => provider.GenerateToken(user, []));
    }

    [Fact]
    public void GenerateToken_WhenEmailIsMissing_ShouldOmitEmailClaim()
    {
        JwtTokenProvider provider = CreateProvider();
        ApplicationUser user = ApplicationUser.CreateEmployee("MM", "Mincho", null);

        string token = provider.GenerateToken(user, ["Employee"]);

        System.IdentityModel.Tokens.Jwt.JwtSecurityToken jwt = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler().ReadJwtToken(token);
        Assert.DoesNotContain(jwt.Claims, claim => claim.Type == System.Security.Claims.ClaimTypes.Email);
        Assert.DoesNotContain(jwt.Claims, claim => claim.Type == PasswordChangeRequirement.ClaimType);
    }

    [Fact]
    public void GenerateToken_WhenPasswordChangeRequired_ShouldAddClaim()
    {
        JwtTokenProvider provider = CreateProvider();
        ApplicationUser user = ApplicationUser.CreateEmployee("MM", "Mincho", null);

        string token = provider.GenerateToken(user, ["Employee"], mustChangePassword: true);

        System.IdentityModel.Tokens.Jwt.JwtSecurityToken jwt = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler().ReadJwtToken(token);
        Assert.Contains(jwt.Claims, claim => claim.Type == PasswordChangeRequirement.ClaimType);
    }

    [Fact]
    public void GenerateToken_ShouldContainExpectedClaims()
    {
        JwtTokenProvider provider = CreateProvider();
        ApplicationUser user = new()
        {
            Id = Guid.NewGuid().ToString(),
            UserName = "MM",
            Email = "mm@cpachem.com"
        };

        string token = provider.GenerateToken(user, ["Admin", "Employee"]);

        JwtSecurityTokenHandler tokenHandler = new();
        JwtSecurityToken jwt = tokenHandler.ReadJwtToken(token);

        Assert.Equal("issuer", jwt.Issuer);
        Assert.Equal("audience", jwt.Audiences.Single());
        Assert.Contains(jwt.Claims, claim => claim.Type == ClaimTypes.NameIdentifier && claim.Value == user.Id);
        Assert.Contains(jwt.Claims, claim => claim.Type == ClaimTypes.Name && claim.Value == "MM");
        Assert.Contains(jwt.Claims, claim => claim.Type == ClaimTypes.Email && claim.Value == "mm@cpachem.com");
        Assert.Contains(jwt.Claims, claim => claim.Type == ClaimTypes.Role && claim.Value == "Admin");
        Assert.Contains(jwt.Claims, claim => claim.Type == ClaimTypes.Role && claim.Value == "Employee");
    }

    private static JwtTokenProvider CreateProvider()
    {
        JwtSettings settings = new("issuer", "audience", "super_secret_key_that_is_long_enough_123", 60);
        return new JwtTokenProvider(settings);
    }

    [Theory]
    [InlineData(true, false, 30 * 24 * 60)]
    [InlineData(false, false, 60)]
    [InlineData(true, true, 60)]
    public void GenerateToken_WhenRememberMeVaries_ShouldSetMatchingExpiry(bool rememberMe, bool mustChangePassword, int expectedMinutes)
    {
        JwtTokenProvider provider = new(new JwtSettings("issuer", "audience", "super_secret_key_that_is_long_enough_123", 60));
        ApplicationUser user = new() { Id = "u1", UserName = "MM" };

        string token = provider.GenerateToken(user, [], mustChangePassword, rememberMe);

        DateTime validTo = new JwtSecurityTokenHandler().ReadJwtToken(token).ValidTo;
        Assert.Equal(DateTime.UtcNow.AddMinutes(expectedMinutes), validTo, TimeSpan.FromMinutes(1));
    }
}
