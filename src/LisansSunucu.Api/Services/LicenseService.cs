using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using LisansSunucu.Api.Data;
using LisansSunucu.Api.Models;

namespace LisansSunucu.Api.Services;

public interface ILicenseService
{
    Task<(bool IsValid, string? Message, License? License)> ValidateLicenseAsync(string licenseKey, string? machineFingerprint = null);
    Task<License?> GetLicenseByKeyAsync(string licenseKey);
    Task<License> CreateLicenseAsync(int companyId, LicenseType type, DateTime? expiryDate = null);
    Task<bool> ActivateLicenseAsync(string licenseKey, string machineFingerprint);
    Task<bool> RevokeLicenseAsync(int licenseId);
    Task<IEnumerable<License>> GetExpiringLicensesAsync(int daysThreshold = 7);
}

public class LicenseService : ILicenseService
{
    private readonly AppDbContext _context;

    public LicenseService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<(bool IsValid, string? Message, License? License)> ValidateLicenseAsync(string licenseKey, string? machineFingerprint = null)
    {
        var license = await _context.Licenses
            .Include(l => l.Company)
            .FirstOrDefaultAsync(l => l.LicenseKey == licenseKey);

        if (license == null)
            return (false, "Lisans bulunamadı", null);

        if (license.Status == LicenseStatus.Revoked)
            return (false, "Lisans iptal edilmiş", license);

        if (license.Status == LicenseStatus.Pending)
            return (false, "Lisans henüz aktifleştirilmemiş", license);

        if (license.Status == LicenseStatus.Expired || license.ExpiryDate < DateTime.UtcNow)
        {
            license.Status = LicenseStatus.Expired;
            await _context.SaveChangesAsync();
            return (false, "Lisans süresi dolmuş", license);
        }

        if (!string.IsNullOrEmpty(machineFingerprint) && 
            !string.IsNullOrEmpty(license.MachineFingerprint) &&
            license.MachineFingerprint != machineFingerprint)
        {
            return (false, "Lisans farklı bir makinede kullanılıyor", license);
        }

        if (license.Company != null && !license.Company.IsActive)
            return (false, "Şirket hesabı pasif", license);

        return (true, "Lisans geçerli", license);
    }

    public async Task<License?> GetLicenseByKeyAsync(string licenseKey)
    {
        return await _context.Licenses
            .Include(l => l.Company)
            .FirstOrDefaultAsync(l => l.LicenseKey == licenseKey);
    }

    public async Task<License> CreateLicenseAsync(int companyId, LicenseType type, DateTime? expiryDate = null)
    {
        var company = await _context.Companies.FindAsync(companyId);
        if (company == null)
            throw new ArgumentException("Şirket bulunamadı", nameof(companyId));

        var licenseKey = GenerateLicenseKey();
        
        var license = new License
        {
            LicenseKey = licenseKey,
            CompanyId = companyId,
            Type = type,
            Status = LicenseStatus.Pending,
            StartDate = DateTime.UtcNow,
            ExpiryDate = expiryDate ?? CalculateExpiryDate(type),
            MaxUsers = GetMaxUsers(type),
            MaxDevices = GetMaxDevices(type)
        };

        _context.Licenses.Add(license);
        await _context.SaveChangesAsync();

        return license;
    }

    public async Task<bool> ActivateLicenseAsync(string licenseKey, string machineFingerprint)
    {
        var license = await _context.Licenses
            .FirstOrDefaultAsync(l => l.LicenseKey == licenseKey);

        if (license == null)
            return false;

        if (license.Status != LicenseStatus.Pending)
            return false;

        license.Status = LicenseStatus.Active;
        license.MachineFingerprint = machineFingerprint;
        license.ActivatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> RevokeLicenseAsync(int licenseId)
    {
        var license = await _context.Licenses.FindAsync(licenseId);
        if (license == null)
            return false;

        license.Status = LicenseStatus.Revoked;
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<IEnumerable<License>> GetExpiringLicensesAsync(int daysThreshold = 7)
    {
        var thresholdDate = DateTime.UtcNow.AddDays(daysThreshold);
        return await _context.Licenses
            .Include(l => l.Company)
            .Where(l => l.Status == LicenseStatus.Active && 
                       l.ExpiryDate <= thresholdDate && 
                       l.ExpiryDate > DateTime.UtcNow)
            .OrderBy(l => l.ExpiryDate)
            .ToListAsync();
    }

    private static string GenerateLicenseKey()
    {
        // Format: XXXX-XXXX-XXXX-XXXX (16 byte random = 32 hex chars)
        var bytes = RandomNumberGenerator.GetBytes(16);
        var hex = Convert.ToHexString(bytes);
        return $"{hex[..4].ToUpper()}-{hex[4..8].ToUpper()}-{hex[8..12].ToUpper()}-{hex[12..16].ToUpper()}";
    }

    private static DateTime CalculateExpiryDate(LicenseType type)
    {
        return type switch
        {
            LicenseType.Trial => DateTime.UtcNow.AddDays(14),
            LicenseType.Standard => DateTime.UtcNow.AddYears(1),
            LicenseType.Premium => DateTime.UtcNow.AddYears(1),
            LicenseType.Enterprise => DateTime.UtcNow.AddYears(5),
            _ => DateTime.UtcNow.AddDays(14)
        };
    }

    private static int GetMaxUsers(LicenseType type)
    {
        return type switch
        {
            LicenseType.Trial => 1,
            LicenseType.Standard => 5,
            LicenseType.Premium => 20,
            LicenseType.Enterprise => 100,
            _ => 1
        };
    }

    private static int GetMaxDevices(LicenseType type)
    {
        return type switch
        {
            LicenseType.Trial => 1,
            LicenseType.Standard => 3,
            LicenseType.Premium => 10,
            LicenseType.Enterprise => 50,
            _ => 1
        };
    }
}
