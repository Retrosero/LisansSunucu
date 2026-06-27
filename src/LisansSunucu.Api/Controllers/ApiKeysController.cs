using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using LisansSunucu.Api.Data;
using LisansSunucu.Api.Models;
using LisansSunucu.Api.Services;

namespace LisansSunucu.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ApiKeysController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly IApiKeyService _apiKeyService;

    public ApiKeysController(AppDbContext context, IApiKeyService apiKeyService)
    {
        _context = context;
        _apiKeyService = apiKeyService;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<ApiKeyDto>>> GetApiKeys([FromQuery] int? companyId = null)
    {
        var query = _context.ApiKeys
            .Include(a => a.Company)
            .AsQueryable();

        if (companyId.HasValue)
            query = query.Where(a => a.CompanyId == companyId.Value);

        var apiKeys = await query
            .OrderByDescending(a => a.CreatedAt)
            .Select(a => new ApiKeyDto
            {
                Id = a.Id,
                Name = a.Name,
                CompanyId = a.CompanyId,
                CompanyName = a.Company!.Name,
                Status = a.Status.ToString(),
                CreatedAt = a.CreatedAt,
                ExpiryDate = a.ExpiryDate,
                LastUsedAt = a.LastUsedAt,
                LastUsedIp = a.LastUsedIp,
                RequestCount = a.RequestCount,
                DaysRemaining = a.ExpiryDate.HasValue ? (int)(a.ExpiryDate.Value - DateTime.UtcNow).TotalDays : -1,
                Permissions = a.Permissions
            })
            .ToListAsync();

        return Ok(apiKeys);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<ApiKeyDto>> GetApiKey(int id)
    {
        var apiKey = await _context.ApiKeys
            .Include(a => a.Company)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (apiKey == null)
            return NotFound();

        return Ok(new ApiKeyDto
        {
            Id = apiKey.Id,
            Name = apiKey.Name,
            CompanyId = apiKey.CompanyId,
            CompanyName = apiKey.Company?.Name,
            Status = apiKey.Status.ToString(),
            CreatedAt = apiKey.CreatedAt,
            ExpiryDate = apiKey.ExpiryDate,
            LastUsedAt = apiKey.LastUsedAt,
            LastUsedIp = apiKey.LastUsedIp,
            RequestCount = apiKey.RequestCount,
            DaysRemaining = apiKey.ExpiryDate.HasValue ? (int)(apiKey.ExpiryDate.Value - DateTime.UtcNow).TotalDays : -1,
            Permissions = apiKey.Permissions
        });
    }

    [HttpPost]
    public async Task<ActionResult<ApiKeyCreatedDto>> CreateApiKey(CreateApiKeyDto dto)
    {
        var company = await _context.Companies.FindAsync(dto.CompanyId);
        if (company == null)
            return BadRequest(new { message = "Şirket bulunamadı" });

        DateTime? expiryDate = dto.ExpiryDate;
        if (dto.DurationDays.HasValue)
            expiryDate = DateTime.UtcNow.AddDays(dto.DurationDays.Value);

        var (rawKey, apiKey) = await _apiKeyService.CreateApiKeyAsync(
            dto.CompanyId,
            dto.Name,
            expiryDate,
            dto.Permissions);

        return CreatedAtAction(nameof(GetApiKey), new { id = apiKey.Id }, new ApiKeyCreatedDto
        {
            Id = apiKey.Id,
            Name = apiKey.Name,
            RawKey = rawKey,
            CompanyId = apiKey.CompanyId,
            ExpiryDate = apiKey.ExpiryDate,
            Permissions = apiKey.Permissions,
            Message = "API anahtarı bir kez gösterilir. Güvenli bir yerde saklayın!"
        });
    }

    [HttpPost("{id}/revoke")]
    public async Task<IActionResult> RevokeApiKey(int id)
    {
        var success = await _apiKeyService.RevokeApiKeyAsync(id);
        
        if (!success)
            return NotFound();

        return Ok(new { message = "API anahtarı iptal edildi" });
    }

    [HttpGet("expiring")]
    public async Task<ActionResult<IEnumerable<ApiKeyDto>>> GetExpiringApiKeys([FromQuery] int days = 7)
    {
        var apiKeys = await _apiKeyService.GetExpiringApiKeysAsync(days);
        
        return Ok(apiKeys.Select(a => new ApiKeyDto
        {
            Id = a.Id,
            Name = a.Name,
            CompanyId = a.CompanyId,
            CompanyName = a.Company?.Name,
            Status = a.Status.ToString(),
            ExpiryDate = a.ExpiryDate,
            DaysRemaining = a.ExpiryDate.HasValue ? (int)(a.ExpiryDate.Value - DateTime.UtcNow).TotalDays : -1
        }));
    }

    // Sync adapter'ların API key doğrulaması için endpoint
    [HttpPost("validate")]
    public async Task<ActionResult<ApiKeyValidationResult>> ValidateApiKey([FromBody] ValidateApiKeyDto dto)
    {
        var (isValid, apiKey) = await _apiKeyService.ValidateApiKeyAsync(dto.Key);

        // IP kontrolü (opsiyonel)
        string? clientIp = HttpContext.Connection.RemoteIpAddress?.ToString();
        if (apiKey != null && !string.IsNullOrEmpty(clientIp))
        {
            apiKey.LastUsedIp = clientIp;
            await _context.SaveChangesAsync();
        }

        return Ok(new ApiKeyValidationResult
        {
            IsValid = isValid,
            Message = isValid ? "API anahtarı geçerli" : "API anahtarı geçersiz veya süresi dolmuş",
            CompanyId = apiKey?.CompanyId,
            CompanyName = apiKey?.Company?.Name,
            Permissions = apiKey?.Permissions
        });
    }
}

public class ApiKeyDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int CompanyId { get; set; }
    public string? CompanyName { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? ExpiryDate { get; set; }
    public DateTime? LastUsedAt { get; set; }
    public string? LastUsedIp { get; set; }
    public int RequestCount { get; set; }
    public int DaysRemaining { get; set; }
    public string? Permissions { get; set; }
}

public class ApiKeyCreatedDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string RawKey { get; set; } = string.Empty;
    public int CompanyId { get; set; }
    public DateTime? ExpiryDate { get; set; }
    public string? Permissions { get; set; }
    public string Message { get; set; } = string.Empty;
}

public class CreateApiKeyDto
{
    public int CompanyId { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTime? ExpiryDate { get; set; }
    public int? DurationDays { get; set; }
    public string? Permissions { get; set; }
}

public class ValidateApiKeyDto
{
    public string Key { get; set; } = string.Empty;
}

public class ApiKeyValidationResult
{
    public bool IsValid { get; set; }
    public string? Message { get; set; }
    public int? CompanyId { get; set; }
    public string? CompanyName { get; set; }
    public string? Permissions { get; set; }
}
