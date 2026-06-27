using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using LisansSunucu.Api.Data;
using LisansSunucu.Api.Models;
using LisansSunucu.Api.Services;

namespace LisansSunucu.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class LicensesController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ILicenseService _licenseService;

    public LicensesController(AppDbContext context, ILicenseService licenseService)
    {
        _context = context;
        _licenseService = licenseService;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<LicenseDto>>> GetLicenses(
        [FromQuery] int? companyId = null,
        [FromQuery] LicenseStatus? status = null)
    {
        var query = _context.Licenses
            .Include(l => l.Company)
            .AsQueryable();

        if (companyId.HasValue)
            query = query.Where(l => l.CompanyId == companyId.Value);

        if (status.HasValue)
            query = query.Where(l => l.Status == status.Value);

        var licenses = await query
            .OrderByDescending(l => l.CreatedAt)
            .Select(l => new LicenseDto
            {
                Id = l.Id,
                LicenseKey = l.LicenseKey,
                CompanyId = l.CompanyId,
                CompanyName = l.Company!.Name,
                Type = l.Type.ToString(),
                Status = l.Status.ToString(),
                StartDate = l.StartDate,
                ExpiryDate = l.ExpiryDate,
                MachineFingerprint = l.MachineFingerprint,
                CreatedAt = l.CreatedAt,
                ActivatedAt = l.ActivatedAt,
                DaysRemaining = (int)(l.ExpiryDate - DateTime.UtcNow).TotalDays
            })
            .ToListAsync();

        return Ok(licenses);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<LicenseDto>> GetLicense(int id)
    {
        var license = await _context.Licenses
            .Include(l => l.Company)
            .FirstOrDefaultAsync(l => l.Id == id);

        if (license == null)
            return NotFound();

        return Ok(new LicenseDto
        {
            Id = license.Id,
            LicenseKey = license.LicenseKey,
            CompanyId = license.CompanyId,
            CompanyName = license.Company?.Name,
            Type = license.Type.ToString(),
            Status = license.Status.ToString(),
            StartDate = license.StartDate,
            ExpiryDate = license.ExpiryDate,
            MachineFingerprint = license.MachineFingerprint,
            CreatedAt = license.CreatedAt,
            ActivatedAt = license.ActivatedAt,
            DaysRemaining = (int)(license.ExpiryDate - DateTime.UtcNow).TotalDays,
            MaxUsers = license.MaxUsers,
            MaxDevices = license.MaxDevices
        });
    }

    [HttpPost]
    public async Task<ActionResult<LicenseDto>> CreateLicense(CreateLicenseDto dto)
    {
        var company = await _context.Companies.FindAsync(dto.CompanyId);
        if (company == null)
            return BadRequest(new { message = "Şirket bulunamadı" });

        DateTime? expiryDate = dto.ExpiryDate;
        if (dto.DurationDays.HasValue)
            expiryDate = DateTime.UtcNow.AddDays(dto.DurationDays.Value);

        var license = await _licenseService.CreateLicenseAsync(
            dto.CompanyId, 
            dto.Type, 
            expiryDate);

        return CreatedAtAction(nameof(GetLicense), new { id = license.Id }, new LicenseDto
        {
            Id = license.Id,
            LicenseKey = license.LicenseKey,
            CompanyId = license.CompanyId,
            Type = license.Type.ToString(),
            Status = license.Status.ToString(),
            StartDate = license.StartDate,
            ExpiryDate = license.ExpiryDate,
            CreatedAt = license.CreatedAt,
            DaysRemaining = (int)(license.ExpiryDate - DateTime.UtcNow).TotalDays
        });
    }

    [HttpPost("{id}/activate")]
    public async Task<IActionResult> ActivateLicense(int id, [FromBody] ActivateLicenseDto dto)
    {
        var license = await _context.Licenses.FindAsync(id);
        if (license == null)
            return NotFound();

        var success = await _licenseService.ActivateLicenseAsync(license.LicenseKey, dto.MachineFingerprint);
        
        if (!success)
            return BadRequest(new { message = "Lisans aktifleştirilemedi" });

        return Ok(new { message = "Lisans başarıyla aktifleştirildi" });
    }

    [HttpPost("{id}/revoke")]
    public async Task<IActionResult> RevokeLicense(int id)
    {
        var success = await _licenseService.RevokeLicenseAsync(id);
        
        if (!success)
            return NotFound();

        return Ok(new { message = "Lisans iptal edildi" });
    }

    [HttpGet("expiring")]
    public async Task<ActionResult<IEnumerable<LicenseDto>>> GetExpiringLicenses([FromQuery] int days = 7)
    {
        var licenses = await _licenseService.GetExpiringLicensesAsync(days);
        
        return Ok(licenses.Select(l => new LicenseDto
        {
            Id = l.Id,
            LicenseKey = l.LicenseKey,
            CompanyId = l.CompanyId,
            CompanyName = l.Company?.Name,
            Type = l.Type.ToString(),
            Status = l.Status.ToString(),
            ExpiryDate = l.ExpiryDate,
            DaysRemaining = (int)(l.ExpiryDate - DateTime.UtcNow).TotalDays
        }));
    }

    // Sync adapter'ların lisans doğrulaması için endpoint
    [HttpPost("validate")]
    public async Task<ActionResult<LicenseValidationResult>> ValidateLicense([FromBody] ValidateLicenseDto dto)
    {
        var (isValid, message, license) = await _licenseService.ValidateLicenseAsync(
            dto.LicenseKey, 
            dto.MachineFingerprint);

        return Ok(new LicenseValidationResult
        {
            IsValid = isValid,
            Message = message,
            LicenseType = license?.Type.ToString(),
            ExpiryDate = license?.ExpiryDate,
            CompanyName = license?.Company?.Name,
            MaxUsers = license?.MaxUsers ?? 0,
            MaxDevices = license?.MaxDevices ?? 0
        });
    }
}

public class LicenseDto
{
    public int Id { get; set; }
    public string LicenseKey { get; set; } = string.Empty;
    public int CompanyId { get; set; }
    public string? CompanyName { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime ExpiryDate { get; set; }
    public string? MachineFingerprint { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ActivatedAt { get; set; }
    public int DaysRemaining { get; set; }
    public int MaxUsers { get; set; }
    public int MaxDevices { get; set; }
}

public class CreateLicenseDto
{
    public int CompanyId { get; set; }
    public LicenseType Type { get; set; } = LicenseType.Trial;
    public DateTime? ExpiryDate { get; set; }
    public int? DurationDays { get; set; }
}

public class ActivateLicenseDto
{
    public string MachineFingerprint { get; set; } = string.Empty;
}

public class ValidateLicenseDto
{
    public string LicenseKey { get; set; } = string.Empty;
    public string? MachineFingerprint { get; set; }
}

public class LicenseValidationResult
{
    public bool IsValid { get; set; }
    public string? Message { get; set; }
    public string? LicenseType { get; set; }
    public DateTime? ExpiryDate { get; set; }
    public string? CompanyName { get; set; }
    public int MaxUsers { get; set; }
    public int MaxDevices { get; set; }
}
