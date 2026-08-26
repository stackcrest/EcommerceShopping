using System.Diagnostics;
using AspNetCoreRateLimit;
using LuxeWear.Application.Options;
using LuxeWear.Infrastructure.Data.Seed;
using LuxeWear.Web.Authorization;
using LuxeWear.Web.Hubs;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Serilog;
using AppDi = LuxeWear.Application.DependencyInjection.DependencyInjection;
using InfraDi = LuxeWear.Infrastructure.DependencyInjection.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

Log.Logger = InfraDi.CreateSerilogLogger(builder.Configuration, builder.Environment).CreateLogger();
builder.Host.UseSerilog();

try
{
    var configuration = builder.Configuration;

    AppDi.AddApplication(builder.Services);
    InfraDi.AddInfrastructure(builder.Services, configuration);
    builder.Services.AddMenuAccessAuthorization();

    builder.Services.Configure<StoreSettings>(opts =>
    {
        opts.TaxPercentage = configuration.GetValue("App:TaxRate", 18m);
        opts.FreeShippingThreshold = configuration.GetValue("App:FreeShippingThreshold", 999m);
        opts.ShippingFee = configuration.GetValue("App:ShippingFee", 99m);
        opts.GiftWrapFee = configuration.GetValue("App:GiftWrapFee", 49m);
    });

    builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(options =>
    {
        options.ValueCountLimit = 8192;
        options.ValueLengthLimit = 1024 * 1024;
        options.MultipartBodyLengthLimit = 32 * 1024 * 1024;
    });

    builder.Services.PostConfigure<AuthenticationOptions>(options =>
    {
        options.DefaultScheme = IdentityConstants.ApplicationScheme;
        options.DefaultAuthenticateScheme = IdentityConstants.ApplicationScheme;
        options.DefaultChallengeScheme = IdentityConstants.ApplicationScheme;
        options.DefaultSignInScheme = IdentityConstants.ApplicationScheme;
    });

    builder.Services.ConfigureApplicationCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromDays(14);
        options.SlidingExpiration = true;
        options.Cookie.Name = "LuxeWear.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.IsEssential = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    });

    builder.Services.Configure<SecurityStampValidatorOptions>(options =>
    {
        // Pick up Menu Access claim changes soon after SuperAdmin saves them.
        options.ValidationInterval = TimeSpan.FromMinutes(1);
    });

    builder.Services.AddHttpClient();
    builder.Services.AddHttpClient("Nominatim", client =>
    {
        client.Timeout = TimeSpan.FromSeconds(12);
    });

    var mvcBuilder = builder.Services.AddControllersWithViews();
    if (builder.Environment.IsDevelopment())
        mvcBuilder.AddRazorRuntimeCompilation();
    builder.Services.AddRazorPages();
    builder.Services.AddSignalR();
    builder.Services.AddMemoryCache();
    builder.Services.AddDistributedMemoryCache();
    builder.Services.AddSession(options =>
    {
        options.IdleTimeout = TimeSpan.FromHours(24);
        options.Cookie.HttpOnly = true;
        options.Cookie.IsEssential = true;
        options.Cookie.Name = "LuxeWear.Session";
    });

    builder.Services.Configure<IpRateLimitOptions>(configuration.GetSection("IpRateLimiting"));
    builder.Services.AddInMemoryRateLimiting();
    builder.Services.AddSingleton<IRateLimitConfiguration, RateLimitConfiguration>();

    var app = builder.Build();

    if (app.Environment.IsDevelopment())
        app.UseDeveloperExceptionPage();
    else
    {
        app.UseExceptionHandler("/Home/Error");
        app.UseHsts();
    }

    app.UseSerilogRequestLogging();
    app.UseHttpsRedirection();
    app.UseStaticFiles();
    app.UseRouting();
    app.UseSession();
    app.UseIpRateLimiting();
    app.UseAuthentication();
    app.UseAuthorization();

    app.MapHub<ChatHub>("/hubs/chat");

    app.MapControllerRoute(
        name: "areas",
        pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

    app.MapControllerRoute(
        name: "category-slug",
        pattern: "c/{slug}",
        defaults: new { controller = "Shop", action = "Category" });

    app.MapControllerRoute(
        name: "collections",
        pattern: "collections/{slug}",
        defaults: new { controller = "Shop", action = "Collection" });

    app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Home}/{action=Index}/{id?}");

    app.MapRazorPages();

    using (var scope = app.Services.CreateScope())
    {
        var seeder = scope.ServiceProvider.GetRequiredService<DbSeeder>();
        await seeder.SeedAsync();
    }

    await app.RunAsync();
}
catch (Exception ex)
{
    Log.Fatal(ex, "LuxeWear.Web terminated unexpectedly");
    throw;
}
finally
{
    await Log.CloseAndFlushAsync();
}
