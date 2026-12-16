using System.Text;
using MessMate.BLL;
using MessMate.DAL;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();

// One string for both layers so the API and the services never point at different databases.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? string.Empty;
builder.Services.AddBll(connectionString);

// Scan the BLL assembly so every Profile written by any member is picked up.
builder.Services.AddAutoMapper(config => { }, typeof(MessMate.BLL.DependencyInjection).Assembly);

// The Vite client runs on another port, so the browser needs CORS permission.
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin();
        policy.AllowAnyHeader();
        policy.AllowAnyMethod();
    });
});

var jwtSettings = builder.Configuration.GetSection("JwtSettings");
var jwtKey = jwtSettings["Key"] ?? string.Empty;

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

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
else
{
    // Plain HTTP stays usable while developing, but production traffic is forced to HTTPS.
    app.UseHttpsRedirection();
}

app.UseCors("AllowAll");

// Authentication must run before Authorization so [Authorize] sees the JWT claims.
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
