using LuxeWear.Infrastructure.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace LuxeWear.Tests.Integration;

public class LuxeWearApiFactory : WebApplicationFactory<Program>
{
    private readonly string _dbName = $"LuxeWearTest_{Guid.NewGuid():N}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Testing");
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] =
                    "Server=(localdb)\\mssqllocaldb;Database=LuxeWear_Integration_Unused;Trusted_Connection=True;TrustServerCertificate=True",
                ["Serilog:WriteToSql"] = "false",
                ["Jwt:Key"] = "LuxeWear-Integration-Test-Key-Min-32-Chars!!",
                ["Jwt:Issuer"] = "LuxeWear",
                ["Jwt:Audience"] = "LuxeWearClients",
                ["Jwt:DurationInMinutes"] = "60",
                ["IpRateLimiting:EnableEndpointRateLimiting"] = "false"
            });
        });

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
            services.RemoveAll<ApplicationDbContext>();

            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseInMemoryDatabase(_dbName));
        });
    }
}
