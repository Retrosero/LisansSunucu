using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using LisansSunucu.Api.Data;
using LisansSunucu.Api.Models;
using LisansSunucu.Api.Services;

namespace LisansSunucu.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CompaniesController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly IApiKeyService _apiKeyService;

    public CompaniesController(AppDbContext context, IApiKeyService apiKeyService)
    {
        _context = context;
        _apiKeyService = apiKeyService;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<CompanyDto>>> GetCompanies()
    {
        var companies = await _context.Companies
            .Select(c => new CompanyDto
            {
                Id = c.Id,
                Name = c.Name,
                Code = c.Code,
                Address = c.Address,
                Phone = c.Phone,
                Email = c.Email,
                ContactPerson = c.ContactPerson,
                CreatedAt = c.CreatedAt,
                LastSyncAt = c.LastSyncAt,
                IsActive = c.IsActive,
                LicenseCount = c.Licenses.Count,
                ApiKeyCount = c.ApiKeys.Count,
                UnresolvedErrorCount = c.ErrorLogs.Count(e => !e.IsResolved && e.Level >= AppLogLevel.Error)
            })
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();

        return Ok(companies);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<CompanyDto>> GetCompany(int id)
    {
        var company = await _context.Companies
            .Include(c => c.Licenses)
            .Include(c => c.ApiKeys)
            .Include(c => c.ErrorLogs)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (company == null)
            return NotFound();

        return Ok(new CompanyDto
        {
            Id = company.Id,
            Name = company.Name,
            Code = company.Code,
            Address = company.Address,
            Phone = company.Phone,
            Email = company.Email,
            ContactPerson = company.ContactPerson,
            CreatedAt = company.CreatedAt,
            LastSyncAt = company.LastSyncAt,
            IsActive = company.IsActive,
            LicenseCount = company.Licenses.Count,
            ApiKeyCount = company.ApiKeys.Count,
            UnresolvedErrorCount = company.ErrorLogs.Count(e => !e.IsResolved && e.Level >= AppLogLevel.Error)
        });
    }

    [HttpPost]
    public async Task<ActionResult<CompanyDto>> CreateCompany(CreateCompanyDto dto)
    {
        // Benzersiz kod kontrolü
        if (await _context.Companies.AnyAsync(c => c.Code == dto.Code))
            return BadRequest(new { message = "Bu şirket kodu zaten kullanılıyor" });

        var company = new Company
        {
            Name = dto.Name,
            Code = dto.Code,
            Address = dto.Address,
            Phone = dto.Phone,
            Email = dto.Email,
            ContactPerson = dto.ContactPerson
        };

        _context.Companies.Add(company);
        await _context.SaveChangesAsync();

        // API key oluştur
        var (rawKey, apiKey) = await _apiKeyService.CreateApiKeyAsync(
            company.Id, 
            "Varsayılan API Anahtarı", 
            expiryDate: DateTime.UtcNow.AddYears(1));

        return CreatedAtAction(nameof(GetCompany), new { id = company.Id }, new
        {
            company.Id,
            company.Name,
            company.Code,
            company.Email,
            ApiKey = rawKey, // Sadece oluşturma anında döndürülür
            Message = "API anahtarı bir kez gösterilir. Güvenli bir yerde saklayın!"
        });
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateCompany(int id, UpdateCompanyDto dto)
    {
        var company = await _context.Companies.FindAsync(id);
        if (company == null)
            return NotFound();

        company.Name = dto.Name ?? company.Name;
        company.Address = dto.Address ?? company.Address;
        company.Phone = dto.Phone ?? company.Phone;
        company.Email = dto.Email ?? company.Email;
        company.ContactPerson = dto.ContactPerson ?? company.ContactPerson;
        company.IsActive = dto.IsActive ?? company.IsActive;

        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteCompany(int id)
    {
        var company = await _context.Companies.FindAsync(id);
        if (company == null)
            return NotFound();

        _context.Companies.Remove(company);
        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("{id}/activity")]
    public async Task<ActionResult<CompanyActivityDto>> GetCompanyActivity(int id)
    {
        var company = await _context.Companies.FindAsync(id);
        if (company == null)
            return NotFound();

        var recentLogs = await _context.ErrorLogs
            .Where(l => l.CompanyId == id)
            .OrderByDescending(l => l.Timestamp)
            .Take(20)
            .ToListAsync();

        var apiKeys = await _apiKeyService.GetApiKeysByCompanyAsync(id);

        return Ok(new CompanyActivityDto
        {
            CompanyId = id,
            CompanyName = company.Name,
            LastSyncAt = company.LastSyncAt,
            RecentErrors = recentLogs,
            ApiKeys = apiKeys.Select(a => new ApiKeyInfoDto
            {
                Id = a.Id,
                Name = a.Name,
                Status = a.Status.ToString(),
                ExpiryDate = a.ExpiryDate,
                LastUsedAt = a.LastUsedAt,
                RequestCount = a.RequestCount
            })
        });
    }
}

// DTOs
public class CompanyDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? Address { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? ContactPerson { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? LastSyncAt { get; set; }
    public bool IsActive { get; set; }
    public int LicenseCount { get; set; }
    public int ApiKeyCount { get; set; }
    public int UnresolvedErrorCount { get; set; }
}

public class CreateCompanyDto
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? Address { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? ContactPerson { get; set; }
}

public class UpdateCompanyDto
{
    public string? Name { get; set; }
    public string? Address { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? ContactPerson { get; set; }
    public bool? IsActive { get; set; }
}

public class CompanyActivityDto
{
    public int CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public DateTime? LastSyncAt { get; set; }
    public List<ErrorLog> RecentErrors { get; set; } = new();
    public IEnumerable<ApiKeyInfoDto> ApiKeys { get; set; } = new List<ApiKeyInfoDto>();
}

public class ApiKeyInfoDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime? ExpiryDate { get; set; }
    public DateTime? LastUsedAt { get; set; }
    public int RequestCount { get; set; }
}
