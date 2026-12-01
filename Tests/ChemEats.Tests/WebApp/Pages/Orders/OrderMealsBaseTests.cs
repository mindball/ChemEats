using WebApp.Resources;
using ChemEats.Tests.TestInfrastructure;
using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using Moq;
using Shared.DTOs.Meals;
using Shared.DTOs.Menus;
using WebApp.Pages.Orders;
using WebApp.Services.Menus;
using WebApp.Services.Orders;

namespace ChemEats.Tests.WebApp.Pages.Orders;

public class OrderMealsBaseTests
{
    [Fact]
    public void UpdateQuantity_ShouldAddAndRemoveSelection()
    {
        Mock<IMenuDataService> menuDataServiceMock = new();
        Mock<IOrderDataService> orderDataServiceMock = new();
        AuthenticationState authenticationState = CreateAuthenticationState(isAuthenticated: true, "user1");
        OrderMealsBaseTestHarness harness = new(menuDataServiceMock.Object, orderDataServiceMock.Object, Task.FromResult(authenticationState));

        (Guid MealId, DateTime Date) key = (Guid.NewGuid(), DateTime.Today.AddDays(1));

        harness.UpdateQuantityPublic(key, "3");
        Assert.Equal(3, harness.GetQuantityPublic(key));

        harness.UpdateQuantityPublic(key, "0");
        Assert.False(harness.IsSelectedPublic(key));
    }

    [Fact]
    public async Task CapturePlacedOrderConfirmation_WhenItemsAreSelected_ShouldGroupOrderedItemsByMenuDate()
    {
        DateTime tomorrow = DateTime.Today.AddDays(1);
        Guid menuId = Guid.NewGuid();
        MealDto salad = new(Guid.NewGuid(), menuId, "Salad", 4.29m);
        MealDto soup = new(Guid.NewGuid(), menuId, "Soup", 2.69m);
        MenuDto menu = new(menuId, Guid.NewGuid(), "Pizza America", tomorrow, tomorrow.AddHours(16), true, false, [salad, soup]);
        OrderMealsBaseTestHarness harness = await CreateLoadedHarnessAsync(menu);

        harness.SetSelection((salad.Id, tomorrow), 2);
        harness.SetSelection((soup.Id, tomorrow), 1);
        harness.CapturePlacedOrderConfirmationPublic();

        Assert.True(harness.HasConfirmation);
        Assert.Equal(1, harness.ConfirmationDayCount);
        Assert.Equal(2, harness.ConfirmationItems.Count);
        Assert.Contains(("Salad", 2, "Pizza America"), harness.ConfirmationItems);
    }

    [Fact]
    public async Task ClosePlacedOrderConfirmation_WhenConfirmationIsShown_ShouldHideIt()
    {
        DateTime tomorrow = DateTime.Today.AddDays(1);
        Guid menuId = Guid.NewGuid();
        MealDto salad = new(Guid.NewGuid(), menuId, "Salad", 4.29m);
        MenuDto menu = new(menuId, Guid.NewGuid(), "Pizza America", tomorrow, tomorrow.AddHours(16), true, false, [salad]);
        OrderMealsBaseTestHarness harness = await CreateLoadedHarnessAsync(menu);
        harness.SetSelection((salad.Id, tomorrow), 1);
        harness.CapturePlacedOrderConfirmationPublic();

        harness.ClosePlacedOrderConfirmationPublic();

        Assert.False(harness.HasConfirmation);
    }

    [Fact]
    public void CapturePlacedOrderConfirmation_WhenNothingIsSelected_ShouldBeEmpty()
    {
        OrderMealsBaseTestHarness harness = new();

        harness.CapturePlacedOrderConfirmationPublic();

        Assert.True(harness.HasConfirmation);
        Assert.Equal(0, harness.ConfirmationDayCount);
    }

    private static async Task<OrderMealsBaseTestHarness> CreateLoadedHarnessAsync(MenuDto menu)
    {
        Mock<IMenuDataService> menuDataServiceMock = new();
        menuDataServiceMock.Setup(x => x.GetAllMenusAsync(It.IsAny<bool>())).ReturnsAsync([menu]);
        Mock<IOrderDataService> orderDataServiceMock = new();
        AuthenticationState authenticationState = CreateAuthenticationState(isAuthenticated: true, "user1");
        OrderMealsBaseTestHarness harness = new(menuDataServiceMock.Object, orderDataServiceMock.Object, Task.FromResult(authenticationState));
        await harness.InitializePublicAsync();
        return harness;
    }

    private static AuthenticationState CreateAuthenticationState(bool isAuthenticated, string userName)
    {
        ClaimsIdentity identity = isAuthenticated
            ? new ClaimsIdentity([new Claim(ClaimTypes.Name, userName)], "TestAuth")
            : new ClaimsIdentity();

        return new AuthenticationState(new ClaimsPrincipal(identity));
    }

    private sealed class OrderMealsBaseTestHarness : OrderMealsBase
    {
        public OrderMealsBaseTestHarness()
        {
            L = new PassThroughStringLocalizer<SharedResource>();
        }

        public OrderMealsBaseTestHarness(
            IMenuDataService menuDataService,
            IOrderDataService orderDataService,
            Task<AuthenticationState> authenticationStateTask) : this()
        {
            MenuDataService = menuDataService;
            OrderDataService = orderDataService;
            AuthenticationStateTask = authenticationStateTask;
        }

        public int GetQuantityPublic((Guid MealId, DateTime Date) key) => GetQuantity(key);

        public bool IsSelectedPublic((Guid MealId, DateTime Date) key) => IsSelected(key);

        public void SetSelection((Guid MealId, DateTime Date) key, int quantity)
        {
            Selected[key] = quantity;
        }

        public void UpdateQuantityPublic((Guid MealId, DateTime Date) key, string value) => UpdateQuantity(key, value);

        public bool HasConfirmation => PlacedOrderConfirmation is not null;

        public int ConfirmationDayCount => PlacedOrderConfirmation?.Count ?? 0;

        public List<(string Name, int Quantity, string SupplierName)> ConfirmationItems =>
            PlacedOrderConfirmation?.SelectMany(d => d.Items).Select(i => (i.Name, i.Quantity, i.SupplierName)).ToList() ?? [];

        // Loading "my orders" re-renders via InvokeAsync, which needs a renderer; menus are already loaded by then.
        public Task InitializePublicAsync() => OnInitializedAsync();

        public void CapturePlacedOrderConfirmationPublic() => CapturePlacedOrderConfirmation();

        public void ClosePlacedOrderConfirmationPublic() => ClosePlacedOrderConfirmation();
    }
}
