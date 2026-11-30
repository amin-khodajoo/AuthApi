using System.Text;
using System.Security.Cryptography;
using AuthApi.Data;
using AuthApi.Models;
using AuthApi.Interfaces.Repositories;
using AuthApi.Interfaces.Services;
using AuthApi.Repositories;
using AuthApi.Services;
using AuthApi.Swagger;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

// Controllers
builder.Services.AddControllers();

// Database
builder.Services.AddDbContext<AppDbContext>(options =>
{
    options.UseSqlServer(
        builder.Configuration.GetConnectionString(
            "DefaultConnection"
        )
    );
});

// Dependency Injection
builder.Services.AddScoped<
    IUserRepository,
    UserRepository
>();

builder.Services.AddScoped<
    IAuthService,
    AuthService
>();

builder.Services.AddScoped<
    IPasswordHasher<User>,
    PasswordHasher<User>
>();

// JWT Configuration
var jwt = builder.Configuration.GetSection("Jwt");

var secret = jwt["Key"];
var usesTemporaryKey = false;

if (string.IsNullOrWhiteSpace(secret) && builder.Environment.IsDevelopment())
{
    // Share the temporary key with AuthService through configuration.
    secret = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
    jwt["Key"] = secret;
    usesTemporaryKey = true;
}

secret = secret
    ?? throw new InvalidOperationException(
        "JWT key is missing. Configure Jwt:Key using user secrets or the Jwt__Key environment variable."
    );

if (Encoding.UTF8.GetByteCount(secret) < 32)
{
    throw new InvalidOperationException(
        "JWT key must be at least 32 bytes."
    );
}

// Authentication
builder.Services
    .AddAuthentication(
        JwtBearerDefaults.AuthenticationScheme
    )
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters =
            new TokenValidationParameters
            {
                ValidateIssuer = true,

                ValidateAudience = true,

                ValidateLifetime = true,

                ValidateIssuerSigningKey = true,

                ValidIssuer = jwt["Issuer"],

                ValidAudience = jwt["Audience"],

                IssuerSigningKey =
                    new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(secret)
                    ),

                ClockSkew = TimeSpan.Zero
            };
    });

// Authorization
builder.Services.AddAuthorization();

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Enter the JWT token returned by /api/auth/login (without the Bearer prefix)."
    });

    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });

    options.OperationFilter<AllowAnonymousOperationFilter>();
});

var app = builder.Build();

if (usesTemporaryKey)
{
    app.Logger.LogWarning(
        "Using a temporary development JWT key. Tokens will expire on restart. " +
        "Configure Jwt:Key using user secrets to keep tokens valid across restarts.");
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

app.Run();
