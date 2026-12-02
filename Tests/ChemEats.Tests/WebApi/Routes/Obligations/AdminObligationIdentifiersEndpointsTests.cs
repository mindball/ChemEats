using ChemEats.Tests.TestInfrastructure;
using Domain.Entities;
using Domain.Infrastructure.Identity;
using Domain.Models.Obligations;
using Domain.Repositories.Obligations;
using MapsterMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Moq;
using Shared.Common.Enums;
using Shared.DTOs.Obligations;
using System.Reflection;
using WebApi.Routes.Obligations;

namespace ChemEats.Tests.WebApi.Routes.Obligations;

public class AdminObligationIdentifiersEndpointsTests
{
    private static readonly ApplicationUser Admin = new() { Id = "admin-id", UserName = "admin" };
    private static readonly ApplicationUser Employee = new() { Id = "user-1", UserName = "user1" };
    private static readonly ObligationType GsmFee = TestDataFactory.CreateGsmObligationType();
    private static readonly ObligationType Toner = TestDataFactory.CreateObligationType();

    [Fact]
    public async Task GetIdentifiersAsync_ShouldPassFiltersAndReturnMappedItems()
    {
        ObligationIdentifierItem item = CreateItem(Guid.NewGuid());
        Mock<IObligationIdentifierRepository> repositoryMock = new();
        repositoryMock.Setup(repository => repository.GetAllAsync(GsmFee.Id, null, "+359 88", It.IsAny<CancellationToken>()))
            .ReturnsAsync([item]);

        IResult result = await InvokePrivateResultMethodAsync(
            "GetIdentifiersAsync",
            GsmFee.Id,
            null,
            "+359 88",
            repositoryMock.Object,
            CreateMapper(),
            CreateProgramLogger(),
            CancellationToken.None);

        Ok<List<ObligationIdentifierDto>> ok = Assert.IsType<Ok<List<ObligationIdentifierDto>>>(result);
        Assert.Equal(item.Id, Assert.Single(ok.Value!).Id);
    }

    [Fact]
    public async Task CreateIdentifierAsync_WhenValid_ShouldAddNormalizedNumberAndReturnCreated()
    {
        EmployeeObligationIdentifier? added = null;
        Mock<IObligationIdentifierRepository> repositoryMock = new();
        repositoryMock.Setup(repository => repository.GetOwnerUserIdAsync(GsmFee.Id, "0888123456", It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);
        repositoryMock.Setup(repository => repository.AddAsync(It.IsAny<EmployeeObligationIdentifier>(), It.IsAny<CancellationToken>()))
            .Callback<EmployeeObligationIdentifier, CancellationToken>((identifier, _) => added = identifier)
            .Returns(Task.CompletedTask);
        repositoryMock.Setup(repository => repository.GetItemByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid id, CancellationToken _) => CreateItem(id));

        IResult result = await InvokeCreateAsync(
            new CreateObligationIdentifierDto("user-1", GsmFee.Id, "+359 888 123 456", "Service"),
            repositoryMock.Object);

        Created<ObligationIdentifierDto> created = Assert.IsType<Created<ObligationIdentifierDto>>(result);
        Assert.NotNull(added);
        Assert.Equal("user-1", added.UserId);
        Assert.Equal("0888123456", added.Value);
        Assert.Equal("Service", added.Label);
        Assert.Equal($"api/admin/obligation-identifiers/{added.Id}", created.Location);
    }

    [Fact]
    public async Task CreateIdentifierAsync_WhenNumberBelongsToAnotherEmployee_ShouldReturnConflict()
    {
        Mock<IObligationIdentifierRepository> repositoryMock = new();
        repositoryMock.Setup(repository => repository.GetOwnerUserIdAsync(GsmFee.Id, "0888123456", It.IsAny<CancellationToken>()))
            .ReturnsAsync("user-2");

        IResult result = await InvokeCreateAsync(
            new CreateObligationIdentifierDto("user-1", GsmFee.Id, "0888 123 456", null),
            repositoryMock.Object);

        AssertHttpResultType(result, "Conflict");
        repositoryMock.Verify(repository => repository.AddAsync(It.IsAny<EmployeeObligationIdentifier>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData("", "0888123456")]
    [InlineData("user-1", "")]
    [InlineData("user-1", "not a number")]
    public async Task CreateIdentifierAsync_WhenRequestIsInvalid_ShouldReturnBadRequest(string userId, string value)
    {
        Mock<IObligationIdentifierRepository> repositoryMock = new();

        IResult result = await InvokeCreateAsync(new CreateObligationIdentifierDto(userId, GsmFee.Id, value, null), repositoryMock.Object);

        AssertHttpResultType(result, "BadRequest");
        repositoryMock.Verify(repository => repository.AddAsync(It.IsAny<EmployeeObligationIdentifier>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateIdentifierAsync_WhenTypeDoesNotUseIdentifiers_ShouldReturnBadRequest()
    {
        Mock<IObligationIdentifierRepository> repositoryMock = new();

        IResult result = await InvokeCreateAsync(new CreateObligationIdentifierDto("user-1", Toner.Id, "0888123456", null), repositoryMock.Object);

        AssertHttpResultType(result, "BadRequest");
    }

    [Fact]
    public async Task CreateIdentifierAsync_WhenEmployeeDoesNotExist_ShouldReturnNotFound()
    {
        IResult result = await InvokeCreateAsync(
            new CreateObligationIdentifierDto("missing", GsmFee.Id, "0888123456", null),
            new Mock<IObligationIdentifierRepository>().Object);

        AssertHttpResultType(result, "NotFound");
    }

    [Fact]
    public async Task DeleteIdentifierAsync_WhenFound_ShouldReturnNoContent()
    {
        Guid id = Guid.NewGuid();
        Mock<IObligationIdentifierRepository> repositoryMock = new();
        repositoryMock.Setup(repository => repository.DeleteAsync(id, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        IResult result = await InvokePrivateResultMethodAsync(
            "DeleteIdentifierAsync",
            id,
            repositoryMock.Object,
            CreateUserManagerMock(Admin).Object,
            CreateHttpContext("admin"),
            CreateProgramLogger(),
            CancellationToken.None);

        AssertHttpResultType(result, "NoContent");
    }

    [Fact]
    public async Task DeleteIdentifierAsync_WhenMissing_ShouldReturnNotFound()
    {
        Mock<IObligationIdentifierRepository> repositoryMock = new();
        repositoryMock.Setup(repository => repository.DeleteAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);

        IResult result = await InvokePrivateResultMethodAsync(
            "DeleteIdentifierAsync",
            Guid.NewGuid(),
            repositoryMock.Object,
            CreateUserManagerMock(Admin).Object,
            CreateHttpContext("admin"),
            CreateProgramLogger(),
            CancellationToken.None);

        AssertHttpResultType(result, "NotFound");
    }

    private static Task<IResult> InvokeCreateAsync(CreateObligationIdentifierDto request, IObligationIdentifierRepository repository)
    {
        Mock<IObligationTypeRepository> typeRepositoryMock = new();
        typeRepositoryMock.Setup(r => r.GetByIdAsync(GsmFee.Id, It.IsAny<CancellationToken>())).ReturnsAsync(GsmFee);
        typeRepositoryMock.Setup(r => r.GetByIdAsync(Toner.Id, It.IsAny<CancellationToken>())).ReturnsAsync(Toner);

        return InvokePrivateResultMethodAsync(
            "CreateIdentifierAsync",
            request,
            repository,
            typeRepositoryMock.Object,
            CreateUserManagerMock(Admin, Employee).Object,
            CreateHttpContext("admin"),
            CreateMapper(),
            CreateProgramLogger(),
            CancellationToken.None);
    }

    private static ObligationIdentifierItem CreateItem(Guid id) =>
        new(id, "user-1", "User One", GsmFee.Id, GsmFee.Name, ObligationIdentifierKind.GsmNumber, "0888123456", null, DateTime.Now);

    private static IMapper CreateMapper()
    {
        Mock<IMapper> mapperMock = new();
        mapperMock.Setup(mapper => mapper.Map<ObligationIdentifierDto>(It.IsAny<ObligationIdentifierItem>()))
            .Returns((object source) =>
            {
                ObligationIdentifierItem item = (ObligationIdentifierItem)source;
                return new ObligationIdentifierDto(item.Id, item.UserId, item.EmployeeName, item.ObligationTypeId,
                    item.ObligationTypeName, ObligationIdentifierKindDto.GsmNumber, item.Value, item.Label, item.CreatedAt);
            });
        return mapperMock.Object;
    }

    private static Mock<UserManager<ApplicationUser>> CreateUserManagerMock(ApplicationUser? currentUser, ApplicationUser? employee = null)
    {
        Mock<IUserStore<ApplicationUser>> userStoreMock = new();
        Mock<UserManager<ApplicationUser>> userManagerMock = new(
            userStoreMock.Object, null!, null!, null!, null!, null!, null!, null!, null!);

        userManagerMock.Setup(manager => manager.GetUserAsync(It.IsAny<System.Security.Claims.ClaimsPrincipal>()))
            .ReturnsAsync(currentUser);
        userManagerMock.Setup(manager => manager.FindByIdAsync(It.IsAny<string>()))
            .ReturnsAsync((string id) => employee is not null && employee.Id == id ? employee : null);

        return userManagerMock;
    }

    private static async Task<IResult> InvokePrivateResultMethodAsync(string methodName, params object?[] parameters)
    {
        MethodInfo? methodInfo = typeof(AdminObligationIdentifiersEndpoints)
            .GetMethod(methodName, BindingFlags.Static | BindingFlags.NonPublic);

        Assert.NotNull(methodInfo);

        object? invocationResult = methodInfo.Invoke(null, parameters);
        Task<IResult> task = Assert.IsType<Task<IResult>>(invocationResult);
        return await task;
    }

    private static object CreateProgramLogger()
    {
        Type programType = typeof(AdminObligationIdentifiersEndpoints).Assembly.GetType("Program")
            ?? throw new InvalidOperationException("Program type not found.");

        ILoggerFactory loggerFactory = LoggerFactory.Create(_ => { });
        Type loggerType = typeof(Logger<>).MakeGenericType(programType);

        return Activator.CreateInstance(loggerType, loggerFactory)
            ?? throw new InvalidOperationException("Unable to create program logger.");
    }

    private static DefaultHttpContext CreateHttpContext(string userName)
    {
        DefaultHttpContext httpContext = new();
        httpContext.User = new System.Security.Claims.ClaimsPrincipal(
            new System.Security.Claims.ClaimsIdentity(
            [
                new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.Name, userName)
            ],
            "TestAuth"));
        return httpContext;
    }

    private static void AssertHttpResultType(IResult result, string expectedTypeName)
    {
        Assert.Contains(expectedTypeName, result.GetType().Name, StringComparison.Ordinal);
    }
}
