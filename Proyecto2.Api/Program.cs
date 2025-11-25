using Microsoft.AspNetCore.Authentication;
using Proyecto2.Api.Services;
using Microsoft.EntityFrameworkCore;
using Proyecto2.Authorization;
using Proyecto2.Data;
using Proyecto2.Api.Seed;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "Proyecto2 API",
        Version = "v1",
        Description = "Endpoints para la lógica de negocio de Proyecto2."
    });
});
builder.Services.AddHttpContextAccessor();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? Environment.GetEnvironmentVariable("DEFAULT_CONNECTION");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException("Configura la cadena de conexión (ConnectionStrings:DefaultConnection o variable DEFAULT_CONNECTION).");
}

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

var authenticationOptions = builder.Configuration.GetSection("AuthenticationOptions");
var maxFailedAttempts = authenticationOptions.GetValue<int?>("MaxFailedAttempts") ?? 5;
var lockoutMinutes = authenticationOptions.GetValue<double?>("LockoutMinutes") ?? 5;

builder.Services.AddSingleton<IPasswordHasher, PasswordHasher>();

builder.Services.AddScoped<IDocenteAuthService>(sp =>
{
    var context = sp.GetRequiredService<ApplicationDbContext>();
    var logger = sp.GetRequiredService<ILogger<DocenteAuthService>>();
    var hasher = sp.GetRequiredService<IPasswordHasher>();
    return new DocenteAuthService(context, logger, hasher, maxFailedAttempts, TimeSpan.FromMinutes(lockoutMinutes));
});

builder.Services.AddScoped<IAuditLogger, AuditLogger>();

builder.Services.AddAuthentication("Dev")
    .AddScheme<AuthenticationSchemeOptions, AllowAllAuthenticationHandler>("Dev", options => { });

builder.Services.AddAuthorization(options =>
{
    foreach (var permission in PermissionCatalog.All)
    {
        options.AddPolicy(permission.Code, policy =>
            policy.RequireClaim(CustomClaimTypes.Permission, permission.Code));
    }
});

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "Proyecto2 API v1");
    options.RoutePrefix = "swagger";
});

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// Migraciones y seed
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var dbContext = services.GetRequiredService<ApplicationDbContext>();
    var config = services.GetRequiredService<IConfiguration>();
    var recreate = config.GetValue<bool?>("RecreateDatabase") ?? false;
    try
    {
        if (recreate)
        {
            dbContext.Database.EnsureDeleted();
        }
        dbContext.Database.Migrate();
    }
    catch
    {
        dbContext.Database.EnsureCreated();
    }
    SeedData.EnsureSeededAsync(services).GetAwaiter().GetResult();
}

app.Run();
