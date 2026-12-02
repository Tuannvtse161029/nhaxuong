using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Nhaxuong.MODEL.Configurations;
using Nhaxuong.SERVICE.Services;

// 0. Ensure wwwroot and uploads/3d directories exist
var rootDir = Directory.GetCurrentDirectory();
var wwwrootDir = Path.Combine(rootDir, "wwwroot");
if (!Directory.Exists(wwwrootDir)) Directory.CreateDirectory(wwwrootDir);
var uploads3dDir = Path.Combine(wwwrootDir, "uploads", "3d");
if (!Directory.Exists(uploads3dDir)) Directory.CreateDirectory(uploads3dDir);

var builder = WebApplication.CreateBuilder(args);

// 1. Add Controllers
builder.Services.AddControllers();

// 2. Configure PostgreSQL Database Context (Supabase)
var connString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Host=aws-0-ap-south-1.pooler.supabase.com;Port=5432;Database=postgres;Username=postgres.bhsttwawrdxkssfufioy;Password=Baopro2147@;SSL Mode=Require;Trust Server Certificate=true;Timeout=15;Command Timeout=30;";

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connString, npgsqlOptions =>
    {
        npgsqlOptions.EnableRetryOnFailure(
            maxRetryCount: 3,
            maxRetryDelay: TimeSpan.FromSeconds(5),
            errorCodesToAdd: null);
        npgsqlOptions.CommandTimeout(30);
    }));
Console.WriteLine("--> [Database] Configured Supabase PostgreSQL");

// 3. Register Application Services (DI)
builder.Services.AddHttpClient();
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IPropertyService, PropertyService>();
builder.Services.AddScoped<ICategoryService, CategoryService>();
builder.Services.AddScoped<ISubscriberService, SubscriberService>();
builder.Services.AddScoped<INoticeService, NoticeService>();
builder.Services.AddScoped<IAi3DService, Ai3DService>();
builder.Services.AddScoped<IFinanceService, FinanceService>();

// 4. Configure JWT Authentication
var jwtKey = builder.Configuration["Jwt:Key"] ?? "Nhaxuong_DevOnly_LocalJwtSecretKey_ChangeInProduction_AtLeast32Bytes";
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "Nhaxuong";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "NhaxuongUsers";

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = false;
    options.SaveToken = true;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
        ValidateIssuer = true,
        ValidIssuer = jwtIssuer,
        ValidateAudience = true,
        ValidAudience = jwtAudience,
        ClockSkew = TimeSpan.Zero
    };
});

builder.Services.AddAuthorization();

// 5. Configure CORS for Vercel Frontend and local development
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

// 6. Configure Swagger with JWT Support
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Sàn Mua Bán Khung Nhà Xưởng & Bản Vẽ 3D API",
        Version = "v1",
        Description = "Hệ thống API RESTful quản lý Nhà Xưởng, Thép Hình I, Tôn Sàn, Ống PCCC, Xem Bản Vẽ 3D & Xác Thực."
    });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Nhập mã JWT Bearer token theo định dạng: Bearer {token}"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
    c.DocInclusionPredicate((docName, apiDesc) =>
    {
        var path = apiDesc.RelativePath ?? "";
        return path.StartsWith("api/", StringComparison.OrdinalIgnoreCase)
               || path == "healthz"
               || path == "";
    });
});

var app = builder.Build();

// 7. Apply Database Migrations, Ensure Schema & Sync Sequences on Startup
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var db = services.GetRequiredService<AppDbContext>();
        try
        {
            db.Database.Migrate();
            Console.WriteLine("--> [Database] PostgreSQL migrations verified.");
        }
        catch (Exception mEx)
        {
            Console.WriteLine($"--> [Database Migration Notice] {mEx.Message}");
        }

        await DbPersistenceHelper.EnsureSchemaAndSeedAsync(db);
        Console.WriteLine("--> [Database] Connected! Schema, categories (1..8), UploadedAssets & sequences verified.");
    }
    catch (Exception ex)
    {
        DbPersistenceHelper.MarkDisconnected(ex);
        Console.WriteLine($"--> [Database ERROR] Cannot connect to PostgreSQL: {DbPersistenceHelper.LastDatabaseError}");
    }
}

// 8. Configure HTTP Request Pipeline
app.UseCors("AllowAll");

// Static files for uploaded images / documents
app.UseStaticFiles();

// Enable Swagger UI in both Development and Production for Render
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Nhaxuong API v1");
    c.RoutePrefix = "swagger";
});

app.UseAuthentication();
app.UseAuthorization();

// 9. Map API Controllers
app.MapControllers();

// 10. Root & Healthcheck endpoints for Render deployment monitoring
app.MapGet("/", () => Results.Ok(new
{
    service = "Sàn Mua Bán Khung Nhà Xưởng & Thiết Kế 3D API",
    status = "Healthy",
    environment = app.Environment.EnvironmentName,
    swagger = "/swagger",
    endpoints = new
    {
        auth = "/api/v1/auth",
        properties = "/api/v1/properties",
        categories = "/api/v1/categories",
        subscribers = "/api/v1/subscribers",
        notices = "/api/v1/notices",
        uploads = "/api/v1/uploads"
    },
    timestamp = DateTime.UtcNow
}));

app.MapGet("/healthz", async (AppDbContext db) =>
{
    bool connected = false;
    string? error = null;
    int propertyCount = 0;
    int noticeCount = 0;
    try
    {
        connected = await db.Database.CanConnectAsync();
        if (connected)
        {
            propertyCount = await db.Properties.CountAsync();
            noticeCount = await db.Notices.CountAsync();
            DbPersistenceHelper.MarkConnected();
        }
        else
        {
            error = DbPersistenceHelper.LastDatabaseError ?? "Database returned CanConnect = false";
        }
    }
    catch (Exception ex)
    {
        DbPersistenceHelper.MarkDisconnected(ex);
        connected = false;
        error = DbPersistenceHelper.LastDatabaseError;
    }

    return Results.Ok(new
    {
        status = "Healthy",
        database = connected ? "Connected" : "Disconnected",
        databaseError = error,
        propertyCount,
        noticeCount,
        uptime = DateTime.UtcNow
    });
});

app.Run();
