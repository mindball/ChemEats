using Domain.Repositories.Employees;
using Domain.Repositories.MealOrders;
using Domain.Repositories.Meals;
using Domain.Repositories.Menus;
using Domain.Repositories.Notifications;
using Domain.Repositories.Obligations;
using Domain.Repositories.Settings;
using Domain.Repositories.Suppliers;
using Services.Repositories.Employees;
using Services.Repositories.MealOrders;
using Services.Repositories.Meals;
using Services.Repositories.Menus;
using Services.Repositories.Notifications;
using Services.Repositories.Obligations;
using Services.Repositories.Settings;
using Services.Repositories.Suppliers;


namespace WebApi.Extensions.DI;

public static class RepositoriesExtension
{
    internal static IServiceCollection RegisterRepositories(this IServiceCollection services)
    {
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IMealOrderRepository, MealOrderRepository>();
        services.AddScoped<IMealRepository, MealRepository>();
        services.AddScoped<IMenuRepository, MenuRepository>();
        services.AddScoped<ISupplierRepository, SupplierRepository>();
        services.AddScoped<IOrderReminderRepository, OrderReminderRepository>();
        services.AddScoped<IOtherObligationRepository, OtherObligationRepository>();
        services.AddScoped<IObligationTypeRepository, ObligationTypeRepository>();
        services.AddScoped<IObligationIdentifierRepository, ObligationIdentifierRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IMealOrderRepository, MealOrderRepository>();
        services.AddScoped<IMealRepository, MealRepository>();
        services.AddSingleton<ISettingsRepository>(sp =>
        {
            IWebHostEnvironment env = sp.GetRequiredService<IWebHostEnvironment>();
            string filePath = Path.Combine(env.ContentRootPath, "App_Data", "company-settings.json");
            return new JsonFileSettingsRepository(filePath);
        });
        return services;
    }
}