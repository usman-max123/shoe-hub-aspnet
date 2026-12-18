using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using ShoeHub.Web.Configuration;
using ShoeHub.Web.Data;
using ShoeHub.Web.Models;
using ShoeHub.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// ---------------------------------------------------------------- Database (EF Core + SQL Server)
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Connection string 'DefaultConnection' is missing. Set it in appsettings.Development.json, " +
        "user-secrets, or the ConnectionStrings__DefaultConnection environment variable.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure()));

// ---------------------------------------------------------------- Authentication & authorization (ASP.NET Core Identity)
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.ExpireTimeSpan = TimeSpan.FromDays(7);
    options.SlidingExpiration = true;
});

// Keep users logged in after a container restart (keys stored on a volume when a path is configured).
var keysPath = builder.Configuration["Storage:KeysPath"];
if (!string.IsNullOrWhiteSpace(keysPath))
{
    Directory.CreateDirectory(keysPath);
    builder.Services.AddDataProtection()
        .SetApplicationName("ShoeHub")
        .PersistKeysToFileSystem(new DirectoryInfo(keysPath));
}

// ---------------------------------------------------------------- MVC + dependency injection
builder.Services.AddControllersWithViews(options =>
{
    // Every POST/PUT/DELETE is protected against CSRF automatically.
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
});

builder.Services.Configure<ShopOptions>(builder.Configuration.GetSection("Shop"));

var uploadsRoot = builder.Configuration["Storage:UploadsPath"];
if (string.IsNullOrWhiteSpace(uploadsRoot))
    uploadsRoot = Path.Combine(builder.Environment.WebRootPath ?? Path.Combine(AppContext.BaseDirectory, "wwwroot"), "uploads");
Directory.CreateDirectory(uploadsRoot);
builder.Services.AddSingleton(new StoragePaths(uploadsRoot));

builder.Services.AddScoped<PricingCalculator>();
builder.Services.AddScoped<ICartService, CartService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddSingleton<IImageService, ImageService>();

var app = builder.Build();

// ---------------------------------------------------------------- Database migration + seed
using (var scope = app.Services.CreateScope())
{
    var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("Startup");
    try
    {
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        // AutoMigrate is ON for local Docker/dev and OFF in production (production migrations are
        // applied by the approved CI/CD step, after a backup).
        if (app.Configuration.GetValue<bool>("Database:AutoMigrate"))
        {
            logger.LogInformation("Applying database migrations...");
            await db.Database.MigrateAsync();
        }

        if (app.Configuration.GetValue("Database:Seed", true))
            await DbSeeder.SeedAsync(scope.ServiceProvider);
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Database initialisation failed. Check the connection string and that migrations were applied.");
    }
}

// ---------------------------------------------------------------- HTTP pipeline
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/Home/HttpStatus", "?code={0}");

app.UseStaticFiles();
// Uploaded product images live outside wwwroot in Docker/Azure (volume), so they are served separately.
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(uploadsRoot),
    RequestPath = "/uploads"
});

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

// Used by Docker, CI smoke tests and Azure to verify the app AND the database are reachable.
app.MapGet("/health", async (ApplicationDbContext db) =>
{
    var canConnect = await db.Database.CanConnectAsync();
    return canConnect
        ? Results.Ok(new { status = "Healthy", database = "connected" })
        : Results.Json(new { status = "Unhealthy", database = "unreachable" }, statusCode: 503);
});

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
