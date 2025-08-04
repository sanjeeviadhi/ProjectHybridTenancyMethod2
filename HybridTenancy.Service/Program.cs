using HybridTenancy.Application.Services;
using HybridTenancy.Service.Middleware;
using HybridTenancy.Service.Multitenancy;
using HybridTenancy.Service.Services;
using HybridTenancy.Persistence.DbContexts;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;
using System.Text;
using Persistence.Services;
using HybridTenancy.Service.Mappers;

var builder = WebApplication.CreateBuilder(args);

// ➤ Logging
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .CreateLogger();

builder.Host.UseSerilog();

// ➤ JWT Setup
var jwtKey = builder.Configuration["Jwt:Key"];
var jwtIssuer = builder.Configuration["Jwt:Issuer"];

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtIssuer,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey!))
        };
    });

// ➤ Swagger
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Hybrid Tenancy API", Version = "v1" });
    c.EnableAnnotations();
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        In = ParameterLocation.Header,
        Description = "Enter JWT Bearer token:",
        Name = "Authorization",
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement {
        {
            new OpenApiSecurityScheme {
                Reference = new OpenApiReference {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

// ➤ Static/shared connection string
var adminConnection = builder.Configuration.GetConnectionString("SharedConnection");

// ➤ DbContexts
builder.Services.AddDbContext<TenantDbContext>(options =>
    options.UseNpgsql(adminConnection, x => x.MigrationsAssembly("HybridTenancy.Persistence")));

// ➤ Core services
builder.Services.AddControllers();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ITenantService, TenantService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();
builder.Services.AddScoped<ITenantMigrator, EfCoreTenantMigrator>();
builder.Services.AddScoped<TenantConnectionFactory>();
builder.Services.AddScoped<IEmployeeService, EmployeeService>();
builder.Services.AddSingleton<EmployeeMapper>();
builder.Services.AddDbContextFactory<ApplicationDbContext>(options =>
{
    options.UseNpgsql("DummyConnection"); // Placeholder for design-time, won’t be used at runtime
});

var app = builder.Build();

// ➤ Run migrations at startup
using (var scope = app.Services.CreateScope())
{
    var tenantDbContext = scope.ServiceProvider.GetRequiredService<TenantDbContext>();
    var tenantMigrator = scope.ServiceProvider.GetRequiredService<ITenantMigrator>();

}

// ➤ Middleware
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<TenantResolutionMiddleware>();

app.UseSwagger();
app.UseSwaggerUI();

app.MapGet("/", () => "Hybrid Tenancy Service is running");
app.MapControllers();

app.Run();
