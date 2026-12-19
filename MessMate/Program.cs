using System.Text;
using MessMate.BLL;
using MessMate.DAL;
using MessMate.DAL.EF;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();

// One string for both layers so the API and the services never point at different databases.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? string.Empty;
// Missing setting means SqlServer, so local development behaves exactly as before.
var databaseProvider = builder.Configuration["DatabaseProvider"] ?? "SqlServer";
builder.Services.AddBll(connectionString, databaseProvider);

// Scan the BLL assembly so every Profile written by any member is picked up.
builder.Services.AddAutoMapper(config => { }, typeof(MessMate.BLL.DependencyInjection).Assembly);

// The client runs on another origin, so allowed origins come from config (comma separated).
var allowedOrigins = (builder.Configuration["Cors:AllowedOrigins"] ?? string.Empty)
    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
if (allowedOrigins.Length == 0)
{
    allowedOrigins = ["http://localhost:5173"];
}

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        // Auth uses the Bearer header, not cookies, so AllowCredentials is not needed.
        policy.WithOrigins(allowedOrigins);
        policy.AllowAnyHeader();
        policy.AllowAnyMethod();
    });
});

// Redis is optional: connect only when configured, otherwise keep an in-memory cache.
var redisConnection = builder.Configuration["Redis:ConnectionString"];
if (!string.IsNullOrWhiteSpace(redisConnection))
{
    // abortConnect=false so an unreachable Redis never stops the API from starting.
    builder.Services.AddSingleton<IConnectionMultiplexer>(_ =>
        ConnectionMultiplexer.Connect(redisConnection + ",abortConnect=false"));
    builder.Services.AddStackExchangeRedisCache(options => options.Configuration = redisConnection);
}
else
{
    builder.Services.AddDistributedMemoryCache();
}

var jwtSettings = builder.Configuration.GetSection("JwtSettings");
var jwtKey = jwtSettings["Key"] ?? string.Empty;

// The committed appsettings key is public, so a deployed API must refuse to sign tokens with it or a weak key.
if (!builder.Environment.IsDevelopment())
{
    string loweredJwtKey = jwtKey.ToLowerInvariant();
    bool looksLikePlaceholder = loweredJwtKey.Contains("replace_this") || loweredJwtKey.Contains("placeholder") || loweredJwtKey.Contains("change_me");
    if (jwtKey.Length < 32 || looksLikePlaceholder)
    {
        throw new InvalidOperationException("JwtSettings:Key must be a real secret of at least 32 characters outside Development.");
    }
}

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtSettings["Issuer"],
            ValidateAudience = true,
            ValidAudience = jwtSettings["Audience"],
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ValidateLifetime = true,
            // Default skew is 5 minutes; zero keeps token expiry exact for tests.
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

// Neon starts empty and the SQL Server migrations do not apply there, so create the schema on boot.
if (string.Equals(databaseProvider, "Postgres", StringComparison.OrdinalIgnoreCase))
{
    using var scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreated();
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
else
{
    // Plain HTTP stays usable while developing, but production traffic is forced to HTTPS.
    app.UseHttpsRedirection();
}

app.UseCors("Frontend");

// Authentication must run before Authorization so [Authorize] sees the JWT claims.
app.UseAuthentication();
app.UseAuthorization();

// Shallow liveness check for Render/UptimeRobot: touches no database or Redis, so Neon free hours are saved.
app.MapGet("/health", () => Results.Ok(new { status = "healthy", timestamp = DateTime.UtcNow }));

// Deeper check for manual debugging only; it does wake the database.
app.MapGet("/health/ready", async (AppDbContext db) =>
{
    try
    {
        return await db.Database.CanConnectAsync()
            ? Results.Ok(new { status = "ready", timestamp = DateTime.UtcNow })
            : Results.Json(new { status = "unavailable", timestamp = DateTime.UtcNow }, statusCode: 503);
    }
    catch
    {
        return Results.Json(new { status = "unavailable", timestamp = DateTime.UtcNow }, statusCode: 503);
    }
});

app.MapControllers();

app.Run();
