using System.Text.Json.Serialization;
using LisansSunucu.Api.Data;
using LisansSunucu.Api.Filters;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LisansSunucu.Api.Controllers;

/// <summary>
/// Read-only endpoints consumed by the field-sales Android application.
/// The company is derived from the validated API key.
/// </summary>
[ApiController]
[Route("api/mobile")]
public sealed class MobileSyncController : ControllerBase
{
    private readonly AppDbContext _context;

    public MobileSyncController(AppDbContext context) => _context = context;

    [HttpGet("cari")]
    [ServiceFilter(typeof(ApiKeyAuthorizationFilter))]
    [ProducesResponseType(typeof(IReadOnlyList<MobileCariDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<MobileCariDto>>> GetCariler(
        [FromQuery] string? search = null,
        [FromQuery] DateTime? updatedSince = null,
        CancellationToken cancellationToken = default)
    {
        var companyId = HttpContext.Items[ApiKeyAuthorizationFilter.CompanyIdItemKey] as int?;
        if (!companyId.HasValue)
            return Unauthorized(new { message = "API key company context is missing." });

        var query = _context.CariHesaplar
            .AsNoTracking()
            .Include(c => c.Adresler)
            .Where(c => c.CompanyId == companyId.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var normalizedSearch = search.Trim();
            query = query.Where(c => c.CariKodu.Contains(normalizedSearch)
                || (c.CariAdi != null && c.CariAdi.Contains(normalizedSearch)));
        }

        if (updatedSince.HasValue)
            query = query.Where(c => c.LastSyncAt >= updatedSince.Value);

        var customers = await query
            .OrderBy(c => c.CariKodu)
            .Select(c => new MobileCariDto
            {
                Id = c.CariKodu,
                Unvan = c.CariAdi,
                CariKodu = c.CariKodu,
                Bakiye = c.Bakiye,
                Telefon = c.Adresler.OrderBy(a => a.Id).Select(a => a.Telefon1).FirstOrDefault(),
                Adres = c.Adresler.OrderBy(a => a.Id).Select(a => a.AdresSatiri1).FirstOrDefault(),
                VergiDairesi = c.VergiDairesi,
                VergiNo = c.VergiNumarasi
            })
            .ToListAsync(cancellationToken);

        return Ok(customers);
    }

    /// <summary>
    /// Backward-compatible endpoint for existing Android builds. New builds
    /// should use GET /api/mobile/cari with an X-API-Key header.
    /// </summary>
    [HttpPost("/api/v1/android/sync/cari")]
    public async Task<ActionResult<AndroidCariSyncResponse>> SyncCariler(
        [FromBody] AndroidCariSyncRequest request,
        [FromServices] LisansSunucu.Api.Services.IApiKeyService apiKeyService,
        CancellationToken cancellationToken = default)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.ApiKey))
            return Unauthorized(new { message = "api_key is required." });

        var (isValid, key) = await apiKeyService.ValidateApiKeyAsync(request.ApiKey);
        if (!isValid || key is null)
            return Unauthorized(new { message = "API key is invalid or expired." });

        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, 500);
        var baseQuery = _context.CariHesaplar.AsNoTracking()
            .Include(c => c.Adresler)
            .Where(c => c.CompanyId == key.CompanyId);

        var total = await baseQuery.CountAsync(cancellationToken);
        var items = await baseQuery.OrderBy(c => c.CariKodu)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new AndroidCariDto
            {
                Id = c.CariKodu,
                ErpKod = c.CariKodu,
                CariKod = c.CariKodu,
                Unvan = c.CariAdi,
                CariUnvan = c.CariAdi,
                CariTip = c.CariTipi == "SAHIS" ? 1 : 2,
                VergiNo = c.VergiNumarasi,
                VergiDairesi = c.VergiDairesi,
                Telefon = c.Adresler.OrderBy(a => a.Id).Select(a => a.Telefon1).FirstOrDefault(),
                Email = c.Adresler.OrderBy(a => a.Id).Select(a => a.Eposta).FirstOrDefault(),
                Adres = c.Adresler.OrderBy(a => a.Id).Select(a => a.AdresSatiri1).FirstOrDefault(),
                Il = c.Adresler.OrderBy(a => a.Id).Select(a => a.Il).FirstOrDefault(),
                Ilce = c.Adresler.OrderBy(a => a.Id).Select(a => a.Ilce).FirstOrDefault(),
                UpdatedAt = c.LastSyncAt
            })
            .ToListAsync(cancellationToken);

        await apiKeyService.IncrementUsageAsync(request.ApiKey);
        return Ok(new AndroidCariSyncResponse
        {
            Entity = "cari",
            Page = page,
            PageSize = pageSize,
            Total = total,
            Items = items
        });
    }
}

public sealed class MobileCariDto
{
    [JsonPropertyName("id")] public string Id { get; set; } = string.Empty;
    [JsonPropertyName("unvan")] public string? Unvan { get; set; }
    [JsonPropertyName("cari_kodu")] public string? CariKodu { get; set; }
    [JsonPropertyName("bakiye")] public decimal? Bakiye { get; set; }
    [JsonPropertyName("yetkili_kisi")] public string? YetkiliKisi { get; set; }
    [JsonPropertyName("telefon")] public string? Telefon { get; set; }
    [JsonPropertyName("adres")] public string? Adres { get; set; }
    [JsonPropertyName("vergi_dairesi")] public string? VergiDairesi { get; set; }
    [JsonPropertyName("vergi_no")] public string? VergiNo { get; set; }
}

public sealed class AndroidCariSyncRequest
{
    [JsonPropertyName("api_key")] public string ApiKey { get; set; } = string.Empty;
    [JsonPropertyName("page")] public int Page { get; set; } = 1;
    [JsonPropertyName("pageSize")] public int PageSize { get; set; } = 100;
}

public sealed class AndroidCariSyncResponse
{
    [JsonPropertyName("success")] public bool Success { get; set; } = true;
    [JsonPropertyName("entity")] public string Entity { get; set; } = "cari";
    [JsonPropertyName("page")] public int Page { get; set; }
    [JsonPropertyName("pageSize")] public int PageSize { get; set; }
    [JsonPropertyName("total")] public int Total { get; set; }
    [JsonPropertyName("items")] public List<AndroidCariDto> Items { get; set; } = [];
}

public sealed class AndroidCariDto
{
    [JsonPropertyName("id")] public string Id { get; set; } = string.Empty;
    [JsonPropertyName("erpKod")] public string? ErpKod { get; set; }
    [JsonPropertyName("cariKod")] public string? CariKod { get; set; }
    [JsonPropertyName("unvan")] public string? Unvan { get; set; }
    [JsonPropertyName("cariUnvan")] public string? CariUnvan { get; set; }
    [JsonPropertyName("cariTip")] public int? CariTip { get; set; }
    [JsonPropertyName("vergiNo")] public string? VergiNo { get; set; }
    [JsonPropertyName("vergiDairesi")] public string? VergiDairesi { get; set; }
    [JsonPropertyName("telefon")] public string? Telefon { get; set; }
    [JsonPropertyName("email")] public string? Email { get; set; }
    [JsonPropertyName("adres")] public string? Adres { get; set; }
    [JsonPropertyName("il")] public string? Il { get; set; }
    [JsonPropertyName("ilce")] public string? Ilce { get; set; }
    [JsonPropertyName("updatedAt")] public DateTime UpdatedAt { get; set; }
}
