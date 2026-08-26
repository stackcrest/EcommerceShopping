using System.Text;
using LuxeWear.Application.Interfaces;
using LuxeWear.Domain.Interfaces;
using LuxeWear.Infrastructure.Data;
using LuxeWear.Infrastructure.Data.Seed;
using LuxeWear.Infrastructure.Identity;
using LuxeWear.Infrastructure.Repositories;
using LuxeWear.Infrastructure.Services;
using LuxeWear.Infrastructure.Settings;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using Serilog.Events;
using Serilog.Sinks.MSSqlServer;

namespace LuxeWear.Infrastructure.DependencyInjection;

/// <summary>
/// Expected configuration keys:
/// ConnectionStrings:DefaultConnection
/// Jwt:Key, Jwt:Issuer, Jwt:Audience, Jwt:DurationInMinutes
/// Email:SmtpHost, Email:SmtpPort, Email:Username, Email:Password, Email:From
/// App:TaxRate, App:FreeShippingThreshold, App:Currency
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<JwtSettings>(configuration.GetSection(JwtSettings.SectionName));

        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured.");

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(connectionString, sql =>
            {
                sql.MigrationsAssembly(typeof(ApplicationDbContext).Assembly.FullName);
                sql.EnableRetryOnFailure(3);
            }));

        services
            .AddIdentity<ApplicationUser, ApplicationRole>(options =>
            {
                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.User.RequireUniqueEmail = true;
                options.SignIn.RequireConfirmedEmail = false;
                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                options.Lockout.MaxFailedAccessAttempts = 5;
            })
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();

        var jwtSettings = configuration.GetSection(JwtSettings.SectionName).Get<JwtSettings>()
            ?? new JwtSettings();

        if (string.IsNullOrWhiteSpace(jwtSettings.Key))
            throw new InvalidOperationException("Jwt:Key is not configured.");

        // Register JWT as an additional scheme only. Hosts choose the default:
        // Web → cookie (Identity), Api → JwtBearer.
        services.AddAuthentication()
            .AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, options =>
            {
                options.RequireHttpsMetadata = false;
                options.SaveToken = true;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = jwtSettings.Issuer,
                    ValidAudience = jwtSettings.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.Key)),
                    ClockSkew = TimeSpan.FromMinutes(1)
                };
            });

        services.AddAuthorization();
        services.AddMemoryCache();
        services.AddHttpContextAccessor();

        services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<ITokenService, TokenService>();
        services.AddScoped<IEmailService, EmailService>();
        services.AddScoped<IFileStorageService, FileStorageService>();
        services.AddScoped<IInvoicePdfService, InvoicePdfService>();
        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddScoped<DbSeeder>();

        return services;
    }

    /// <summary>
    /// Builds a Serilog logger with console + optional MS SQL Server sink.
    /// SQL sink is opt-in via configuration key Serilog:WriteToSql=true and is skipped in Testing.
    /// </summary>
    public static LoggerConfiguration CreateSerilogLogger(
        IConfiguration configuration,
        Microsoft.Extensions.Hosting.IHostEnvironment? environment = null)
    {
        var loggerConfig = new LoggerConfiguration()
            .MinimumLevel.Information()
            .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
            .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
            .Enrich.FromLogContext()
            .Enrich.WithProperty("Application", "LuxeWear")
            .WriteTo.Console();

        var envName = environment?.EnvironmentName
                      ?? Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")
                      ?? Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT");

        var writeToSql = configuration.GetValue("Serilog:WriteToSql", false);
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        var skipSqlSink = !writeToSql
                          || string.Equals(envName, "Testing", StringComparison.OrdinalIgnoreCase)
                          || string.IsNullOrWhiteSpace(connectionString);

        if (!skipSqlSink)
        {
            loggerConfig.WriteTo.MSSqlServer(
                connectionString: connectionString,
                sinkOptions: new MSSqlServerSinkOptions
                {
                    TableName = "SerilogLogs",
                    AutoCreateSqlTable = true
                });
        }

        return loggerConfig;
    }
}
