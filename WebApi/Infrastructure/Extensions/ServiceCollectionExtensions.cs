using Domain;
using Domain.Infrastructure.Identity;
using Mapster;
using MapsterMapper;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using WebApi.Extensions.DI;
using WebApi.Infrastructure.Employees;
using WebApi.Infrastructure.Identity;
using WebApi.Infrastructure.Menus;
using WebApi.Infrastructure.Notifications;

namespace WebApi.Infrastructure.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddAppOpenApi(this IServiceCollection services)
    {
        services.AddOpenApi();
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen();
        return services;
    }

    public const string CorsPolicyName = "AllowedOrigins";

    // The WASM client is served by this API (same origin), so no cross-origin access is needed by default.
    // Extra origins can be allowed via the "Cors:AllowedOrigins" configuration array.
    public static IServiceCollection AddAppCors(this IServiceCollection services, IConfiguration configuration)
    {
        string[] allowedOrigins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];

        services.AddCors(options =>
        {
            options.AddPolicy(CorsPolicyName, cors =>
            {
                if (allowedOrigins.Length > 0)
                    cors.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod();
            });
        });
        return services;
    }

    public static IServiceCollection AddAppDb(this IServiceCollection services, IConfiguration configuration)
    {
        string? connectionString = configuration.GetConnectionString("DefaultConnection");
        services.AddDbContext<AppDbContext>(options =>
        {
            options.UseFirebird(connectionString, providerOptions =>
            {
                providerOptions
                    .WithExplicitStringLiteralTypes(false)
                    .WithExplicitParameterTypes(false)
                    .MigrationsAssembly("WebApi");
            })
            .UseQueryTrackingBehavior(QueryTrackingBehavior.TrackAll);
        }, ServiceLifetime.Transient, ServiceLifetime.Singleton);

        return services;
    }

    public static IServiceCollection AddAppIdentity(this IServiceCollection services)
    {
        services.AddIdentityApiEndpoints<ApplicationUser>()
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<AppDbContext>()
            .AddDefaultTokenProviders();

        services.Configure<IdentityOptions>(options =>
        {
            // The app is reachable from the internet: enforce a real password policy and lockout.
            options.Password.RequireDigit = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireNonAlphanumeric = false;
            options.Password.RequireUppercase = false;
            options.Password.RequiredLength = 8;
            options.Password.RequiredUniqueChars = 4;
            options.Lockout.AllowedForNewUsers = true;
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            options.User.RequireUniqueEmail = false;
            options.SignIn.RequireConfirmedEmail = false;
        });

        services.AddAuthorization(options =>
        {
            options.AddPolicy("AdminPolicy", policy => policy.RequireRole("Admin"));
            options.AddPolicy("SupplierManagementPolicy", policy =>
                policy.RequireRole("Admin", "Supervisor"));
        });

        return services;
    }

    public static IServiceCollection AddAppJwt(this IServiceCollection services, IConfiguration configuration)
    {
        // Jwt settings provider used for issuing tokens
        services.AddSingleton<JwtTokenProvider>(sp =>
        {
            IConfiguration config = sp.GetRequiredService<IConfiguration>();
            JwtSettings jwtSettings = new(
                config["Jwt:Issuer"] ?? throw new InvalidOperationException("Jwt:Issuer not configured"),
                config["Jwt:Audience"] ?? throw new InvalidOperationException("Jwt:Audience not configured"),
                config["Jwt:Secret"] ?? throw new InvalidOperationException("Jwt:Secret not configured"),
                int.TryParse(config["Jwt:ExpiryMinutes"], out int expiry) ? expiry : 60,
                int.TryParse(config["Jwt:RememberMeDays"], out int rememberMeDays) ? rememberMeDays : 30
            );
            return new JwtTokenProvider(jwtSettings);
        });

        // Jwt bearer validation for incoming requests
        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer(options =>
        {
            string issuer = configuration["Jwt:Issuer"]!;
            string audience = configuration["Jwt:Audience"]!;
            string secret = configuration["Jwt:Secret"]!;

            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = issuer,
                ValidateAudience = true,
                ValidAudience = audience,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret)),
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromSeconds(30)
            };
        });

        return services;
    }

    public static IServiceCollection AddAppMapster(this IServiceCollection services)
    {
        TypeAdapterConfig mapsterConfig = TypeAdapterConfig.GlobalSettings;
        mapsterConfig.Scan(typeof(SupplierMappingConfig).Assembly);
        services.AddSingleton(mapsterConfig);
        services.AddScoped<IMapper, ServiceMapper>();
        return services;
    }

    public static IServiceCollection AddAppEmployees(this IServiceCollection services, IConfiguration configuration)
    {
        // The external HR employee integration (IEmployeeExternalService / sync / cache) is disabled:
        // the isolated host cannot reach the HR service, so employees are created manually by an admin.
        services.Configure<BootstrapAdminOptions>(configuration.GetSection(BootstrapAdminOptions.SectionName));
        services.AddScoped<IIdentitySeedService, IdentitySeedService>();
        return services;
    }

    public static IServiceCollection AddAppEmail(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<EmailSettings>(configuration.GetSection("EmailSettings"));
        services.AddTransient<IEmailSender<ApplicationUser>, SmtpEmailSender>();
        return services;
    }

    public static IServiceCollection AddAppNotifications(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<OrderReminderOptions>(configuration.GetSection(OrderReminderOptions.SectionName));
        services.AddTransient<IEmailService, SmtpEmailService>();
        services.AddScoped<IOrderReminderService, OrderReminderService>();
        services.AddHostedService<OrderReminderBackgroundService>();
        return services;
    }

    public static IServiceCollection AddAppMenuAutoFinalize(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<MenuAutoFinalizeOptions>(configuration.GetSection(MenuAutoFinalizeOptions.SectionName));
        services.AddScoped<IMenuAutoFinalizeService, MenuAutoFinalizeService>();
        services.AddHostedService<MenuAutoFinalizeBackgroundService>();
        return services;
    }

    public static IServiceCollection AddAppRazorComponents(this IServiceCollection services)
    {
        services.AddRazorComponents().AddInteractiveWebAssemblyComponents();
        return services;
    }

    public static IServiceCollection AddAppRepositories(this IServiceCollection services)
    {
        services.RegisterRepositories();
        return services;
    }
}