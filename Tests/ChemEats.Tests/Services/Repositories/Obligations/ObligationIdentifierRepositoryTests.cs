using ChemEats.Tests.TestInfrastructure;
using Domain;
using Domain.Entities;
using Domain.Models.Obligations;
using Microsoft.EntityFrameworkCore;
using Services.Repositories.Obligations;

namespace ChemEats.Tests.Services.Repositories.Obligations;

public sealed class ObligationIdentifierRepositoryTests : IDisposable
{
    private readonly AppDbContext _context;
    private readonly ObligationIdentifierRepository _repository;
    private readonly ObligationType _gsmFee = TestDataFactory.CreateGsmObligationType("GSM fee");

    public ObligationIdentifierRepositoryTests()
    {
        _context = TestDbContextFactory.Create();
        _repository = new ObligationIdentifierRepository(_context);
    }

    [Fact]
    public async Task GetAllAsync_WhenNoFilter_ShouldReturnAllNumbersWithEmployeeAndTypeNames()
    {
        await SeedAsync();
        await _repository.AddAsync(TestDataFactory.CreateGsmNumber("user-1", _gsmFee, "0888111111", "Service"));
        await _repository.AddAsync(TestDataFactory.CreateGsmNumber("user-1", _gsmFee, "0888222222"));
        await _repository.AddAsync(TestDataFactory.CreateGsmNumber("user-2", _gsmFee, "0877333333"));

        IReadOnlyList<ObligationIdentifierItem> items = await _repository.GetAllAsync();

        Assert.Equal(3, items.Count);
        Assert.Equal(2, items.Count(i => i.UserId == "user-1"));
        ObligationIdentifierItem service = Assert.Single(items, i => i.Value == "0888111111");
        Assert.Equal("User One", service.EmployeeName);
        Assert.Equal("GSM fee", service.ObligationTypeName);
        Assert.Equal(ObligationIdentifierKind.GsmNumber, service.IdentifierKind);
        Assert.Equal("Service", service.Label);
    }

    [Theory]
    [InlineData("+359 877")]
    [InlineData("0877 33")]
    [InlineData("333333")]
    [InlineData("two")]
    public async Task GetAllAsync_WhenSearching_ShouldMatchPartialNumberInAnyFormatOrEmployeeName(string search)
    {
        await SeedAsync();
        await _repository.AddAsync(TestDataFactory.CreateGsmNumber("user-1", _gsmFee, "0888111111"));
        await _repository.AddAsync(TestDataFactory.CreateGsmNumber("user-2", _gsmFee, "0877333333"));

        IReadOnlyList<ObligationIdentifierItem> items = await _repository.GetAllAsync(search: search);

        ObligationIdentifierItem match = Assert.Single(items);
        Assert.Equal("user-2", match.UserId);
    }

    [Fact]
    public async Task GetAllAsync_WhenSearchMatchesNothing_ShouldReturnEmpty()
    {
        await SeedAsync();
        await _repository.AddAsync(TestDataFactory.CreateGsmNumber("user-1", _gsmFee, "0888111111"));

        Assert.Empty(await _repository.GetAllAsync(search: "0899"));
    }

    [Fact]
    public async Task GetAllAsync_WhenFilteringByUser_ShouldReturnOnlyThatEmployeesNumbers()
    {
        await SeedAsync();
        await _repository.AddAsync(TestDataFactory.CreateGsmNumber("user-1", _gsmFee, "0888111111"));
        await _repository.AddAsync(TestDataFactory.CreateGsmNumber("user-2", _gsmFee, "0877333333"));

        IReadOnlyList<ObligationIdentifierItem> items = await _repository.GetAllAsync(userId: "user-1");

        Assert.Equal("0888111111", Assert.Single(items).Value);
    }

    [Fact]
    public async Task GetOwnerUserIdAsync_ShouldReturnOwnerOrNull()
    {
        await SeedAsync();
        await _repository.AddAsync(TestDataFactory.CreateGsmNumber("user-1", _gsmFee, "0888111111"));

        Assert.Equal("user-1", await _repository.GetOwnerUserIdAsync(_gsmFee.Id, "0888111111"));
        Assert.Null(await _repository.GetOwnerUserIdAsync(_gsmFee.Id, "0888999999"));
        Assert.True(await _repository.AnyForTypeAsync(_gsmFee.Id));
    }

    [Fact]
    public async Task AddAsync_WhenUserDoesNotExist_ShouldThrowArgumentException()
    {
        await SeedAsync();

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _repository.AddAsync(TestDataFactory.CreateGsmNumber("missing-user", _gsmFee)));
    }

    [Fact]
    public async Task AddAsync_WhenNumberAlreadyExistsForType_ShouldFailOnUniqueIndex()
    {
        await SeedAsync();
        await _repository.AddAsync(TestDataFactory.CreateGsmNumber("user-1", _gsmFee, "0888111111"));
        _context.ChangeTracker.Clear();

        await Assert.ThrowsAsync<DbUpdateException>(() =>
            _repository.AddAsync(TestDataFactory.CreateGsmNumber("user-2", _gsmFee, "+359 888 111 111")));
    }

    [Fact]
    public async Task DeleteAsync_WhenReferencedByObligation_ShouldRemoveNumberAndKeepObligationSnapshot()
    {
        await SeedAsync();
        EmployeeObligationIdentifier number = TestDataFactory.CreateGsmNumber("user-1", _gsmFee, "0888111111");
        await _repository.AddAsync(number);
        OtherObligation obligation = OtherObligation.Create("user-1", _gsmFee, 25m, DateTime.Today, DateTime.Now, "user-1", number);
        _context.OtherObligations.Add(obligation);
        await _context.SaveChangesAsync();
        _context.ChangeTracker.Clear();

        bool deleted = await _repository.DeleteAsync(number.Id);

        Assert.True(deleted);
        Assert.Empty(await _repository.GetAllAsync());
        OtherObligation stored = await _context.OtherObligations.AsNoTracking().SingleAsync(o => o.Id == obligation.Id);
        Assert.Null(stored.IdentifierId);
        Assert.Equal("0888111111", stored.IdentifierValue);
    }

    [Fact]
    public async Task DeleteAsync_WhenNumberDoesNotExist_ShouldReturnFalse()
    {
        Assert.False(await _repository.DeleteAsync(Guid.NewGuid()));
    }

    private async Task SeedAsync()
    {
        _context.Users.AddRange(
            TestDataFactory.CreateUser("user-1", "U1", "User One"),
            TestDataFactory.CreateUser("user-2", "U2", "User Two"));
        _context.ObligationTypes.Add(_gsmFee);
        await _context.SaveChangesAsync();
        _context.ChangeTracker.Clear();
    }

    public void Dispose()
    {
        _context.Dispose();
    }
}
