using Microsoft.EntityFrameworkCore;
using LisansSunucu.Api.Data;
using LisansSunucu.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// Database
Directory.CreateDirectory(Path.Combine(builder.Environment.ContentRootPath, "data"));
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") 
    ?? "Data Source=data/lisans_sunucu.db";
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(connectionString));

// Services
builder.Services.AddScoped<ILicenseService, LicenseService>();
builder.Services.AddScoped<IApiKeyService, ApiKeyService>();
builder.Services.AddScoped<LisansSunucu.Api.Filters.ApiKeyAuthorizationFilter>();
builder.Services.AddScoped<ILogService, LogService>();

// MVC + API
builder.Services.AddControllersWithViews();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() 
    { 
        Title = "Lisans Sunucusu API", 
        Version = "v1",
        Description = "SyncAdapter Lisans ve API Key yönetim servisi"
    });
    
    // API Key authentication
    c.AddSecurityDefinition("ApiKey", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Description = "API Key authentication. Format: \"X-API-Key: {key}\"",
        Name = "X-API-Key",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey
    });
    
    c.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "ApiKey"
                }
            },
            Array.Empty<string>()
        }
    });
});

// CORS
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

// Initialize database
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    
    // Veritabanını sıfırla (development için)
    context.Database.EnsureCreated();
    Console.WriteLine("  [DB] Veritabanı sıfırlandı!");
    
    // Seed data
    if (app.Environment.IsDevelopment() && !context.Companies.Any()) SeedData(context);
}

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.UseCors();
app.UseStaticFiles();
app.UseRouting();
app.MapControllers();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Dashboard}/{action=Index}/{id?}");

Console.WriteLine("═══════════════════════════════════════════════════════════════");
Console.WriteLine("  Lisans Sunucusu API");
Console.WriteLine("  Dashboard: http://localhost:5000/Dashboard");
Console.WriteLine("  Swagger:  http://localhost:5000/swagger");
Console.WriteLine("═══════════════════════════════════════════════════════════════");

app.Run();

static void SeedData(AppDbContext context)
{
    Console.WriteLine("  [Seed] Demo veriler oluşturuluyor...");

    // Demo şirketler
    var companies = new[]
    {
        new LisansSunucu.Api.Models.Company
        {
            Name = "Gürbüz Oyuncak",
            Code = "GURBUZ01",
            Email = "info@gurbuzoyuncak.com",
            Phone = "0212 555 0001",
            ContactPerson = "Serhan Gürbüz",
            IsActive = true
        },
        new LisansSunucu.Api.Models.Company
        {
            Name = "Demo Firma A.Ş.",
            Code = "DEMO001",
            Email = "demo@firma.com",
            Phone = "0212 555 0002",
            ContactPerson = "Ahmet Yılmaz",
            IsActive = true
        },
        new LisansSunucu.Api.Models.Company
        {
            Name = "Test Şirket Ltd.",
            Code = "TEST001",
            Email = "test@sirket.com",
            Phone = "0212 555 0003",
            ContactPerson = "Mehmet Kaya",
            IsActive = true
        }
    };

    context.Companies.AddRange(companies);
    context.SaveChanges();

    // Demo lisanslar
    var licenses = new[]
    {
        new LisansSunucu.Api.Models.License
        {
            LicenseKey = "DEMO-0001-0001-0001-0001",
            CompanyId = 1,
            Type = LisansSunucu.Api.Models.LicenseType.Premium,
            Status = LisansSunucu.Api.Models.LicenseStatus.Active,
            StartDate = DateTime.UtcNow.AddMonths(-6),
            ExpiryDate = DateTime.UtcNow.AddMonths(6),
            ActivatedAt = DateTime.UtcNow.AddMonths(-6),
            MaxUsers = 20,
            MaxDevices = 10,
            MachineFingerprint = "DEMO-FP-001"
        },
        new LisansSunucu.Api.Models.License
        {
            LicenseKey = "DEMO-0002-0002-0002-0002",
            CompanyId = 2,
            Type = LisansSunucu.Api.Models.LicenseType.Standard,
            Status = LisansSunucu.Api.Models.LicenseStatus.Active,
            StartDate = DateTime.UtcNow.AddMonths(-1),
            ExpiryDate = DateTime.UtcNow.AddDays(5), // Yakında süresi dolacak!
            ActivatedAt = DateTime.UtcNow.AddMonths(-1),
            MaxUsers = 5,
            MaxDevices = 3,
            MachineFingerprint = "DEMO-FP-002"
        },
        new LisansSunucu.Api.Models.License
        {
            LicenseKey = "DEMO-0003-0003-0003-0003",
            CompanyId = 3,
            Type = LisansSunucu.Api.Models.LicenseType.Trial,
            Status = LisansSunucu.Api.Models.LicenseStatus.Expired,
            StartDate = DateTime.UtcNow.AddMonths(-1),
            ExpiryDate = DateTime.UtcNow.AddDays(-1),
            MaxUsers = 1,
            MaxDevices = 1
        }
    };

    context.Licenses.AddRange(licenses);
    context.SaveChanges();

    // Demo error logları
    var logs = new[]
    {
        new LisansSunucu.Api.Models.ErrorLog
        {
            CompanyId = 1,
            Source = "SyncAdapter.Worker",
            Level = LisansSunucu.Api.Models.AppLogLevel.Error,
            Message = "MSSQL bağlantısı zaman aşımına uğradı",
            Details = "Timeout expired. The timeout period elapsed prior to completion of the operation...",
            MachineName = "SERVER-01",
            AppVersion = "1.0.5",
            EventType = "DatabaseTimeout",
            Timestamp = DateTime.UtcNow.AddMinutes(-5),
            CorrelationId = Guid.NewGuid().ToString()
        },
        new LisansSunucu.Api.Models.ErrorLog
        {
            CompanyId = 1,
            Source = "SyncAdapter.Worker",
            Level = LisansSunucu.Api.Models.AppLogLevel.Warning,
            Message = "Mikro API yanıt vermesi yavaş",
            Details = "Response time exceeded 30 seconds",
            MachineName = "SERVER-01",
            AppVersion = "1.0.5",
            EventType = "SlowResponse",
            Timestamp = DateTime.UtcNow.AddMinutes(-15)
        },
        new LisansSunucu.Api.Models.ErrorLog
        {
            CompanyId = 2,
            Source = "SyncAdapter.Api",
            Level = LisansSunucu.Api.Models.AppLogLevel.Critical,
            Message = "Lisans doğrulama hatası - makine fingerprint uyuşmuyor",
            Details = "License machine fingerprint mismatch. Expected: ABC123, Got: XYZ789",
            MachineName = "CLIENT-02",
            AppVersion = "1.0.5",
            EventType = "LicenseMismatch",
            Timestamp = DateTime.UtcNow.AddMinutes(-30)
        },
        new LisansSunucu.Api.Models.ErrorLog
        {
            CompanyId = 2,
            Source = "SyncAdapter.Worker",
            Level = LisansSunucu.Api.Models.AppLogLevel.Error,
            Message = "Evrak senkronizasyonu başarısız",
            Details = "Failed to sync invoice INV-2024-001. Record not found in Mikro DB.",
            MachineName = "SERVER-02",
            AppVersion = "1.0.5",
            EventType = "SyncFailed",
            Timestamp = DateTime.UtcNow.AddHours(-1)
        },
        new LisansSunucu.Api.Models.ErrorLog
        {
            CompanyId = 1,
            Source = "SyncAdapter.Worker",
            Level = LisansSunucu.Api.Models.AppLogLevel.Info,
            Message = "Günlük senkronizasyon tamamlandı",
            Details = "Synced 150 invoices, 45 orders, 200 stock movements",
            MachineName = "SERVER-01",
            AppVersion = "1.0.5",
            EventType = "SyncCompleted",
            Timestamp = DateTime.UtcNow.AddHours(-2)
        }
    };

    context.ErrorLogs.AddRange(logs);
    context.SaveChanges();

    Console.WriteLine("  [Seed] Tamamlandı!");
    Console.WriteLine($"    - {companies.Length} şirket");
    Console.WriteLine($"    - {licenses.Length} lisans");
    Console.WriteLine($"    - {logs.Length} log kaydı");
}
