using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using LisansSunucu.Api.Data;
using LisansSunucu.Api.Models;

namespace LisansSunucu.Api.Services;

public interface IApiKeyService
{
    Task<(string Key, ApiKey Entity)> CreateApiKeyAsync(int companyId, string name, DateTime? expiryDate = null, string? permissions = null);
    Task<(bool IsValid, ApiKey? ApiKey)> ValidateApiKeyAsync(string key);
    Task<bool> RevokeApiKeyAsync(int id);
    Task<IEnumerable<ApiKey>> GetExpiringApiKeysAsync(int daysThreshold = 7);
    Task<IEnumerable<ApiKey>> GetApiKeysByCompanyAsync(int companyId);
    Task IncrementUsageAsync(string key);
}

public class ApiKeyService : IApiKeyService
{
    private readonly AppDbContext _context;

    public ApiKeyService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<(string Key, ApiKey Entity)> CreateApiKeyAsync(int companyId, string name, DateTime? expiryDate = null, string? permissions = null)
    {
        var company = await _context.Companies.FindAsync(companyId);
        if (company == null)
            throw new ArgumentException("Şirket bulunamadı", nameof(companyId));

        var rawKey = GenerateApiKey();
        var hashedKey = HashKey(rawKey);

        var apiKey = new ApiKey
        {
            Key = hashedKey,
            CompanyId = companyId,
            Name = name,
            Status = ApiKeyStatus.Active,
            ExpiryDate = expiryDate,
            Permissions = permissions ?? "sync:write,sync:read,logs:write"
        };

        _context.ApiKeys.Add(apiKey);
        await _context.SaveChangesAsync();

        // Raw key sadece oluşturulma anında döndürülür, sonra saklanmaz
        return (rawKey, apiKey);
    }

    public async Task<(bool IsValid, ApiKey? ApiKey)> ValidateApiKeyAsync(string key)
    {
        var hashedKey = HashKey(key);
        
        var apiKey = await _context.ApiKeys
            .Include(a => a.Company)
            .FirstOrDefaultAsync(a => a.Key == hashedKey);

        if (apiKey == null)
            return (false, null);

        if (apiKey.Status != ApiKeyStatus.Active)
            return (false, apiKey);

        if (apiKey.ExpiryDate.HasValue && apiKey.ExpiryDate.Value < DateTime.UtcNow)
        {
            apiKey.Status = ApiKeyStatus.Expired;
            await _context.SaveChangesAsync();
            return (false, apiKey);
        }

        if (apiKey.Company != null && !apiKey.Company.IsActive)
            return (false, apiKey);

        return (true, apiKey);
    }

    public async Task<bool> RevokeApiKeyAsync(int id)
    {
        var apiKey = await _context.ApiKeys.FindAsync(id);
        if (apiKey == null)
            return false;

        apiKey.Status = ApiKeyStatus.Revoked;
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<IEnumerable<ApiKey>> GetExpiringApiKeysAsync(int daysThreshold = 7)
    {
        var thresholdDate = DateTime.UtcNow.AddDays(daysThreshold);
        return await _context.ApiKeys
            .Include(a => a.Company)
            .Where(a => a.Status == ApiKeyStatus.Active && 
                       a.ExpiryDate.HasValue && 
                       a.ExpiryDate.Value <= thresholdDate && 
                       a.ExpiryDate.Value > DateTime.UtcNow)
            .OrderBy(a => a.ExpiryDate)
            .ToListAsync();
    }

    public async Task<IEnumerable<ApiKey>> GetApiKeysByCompanyAsync(int companyId)
    {
        return await _context.ApiKeys
            .Where(a => a.CompanyId == companyId)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();
    }

    public async Task IncrementUsageAsync(string key)
    {
        var hashedKey = HashKey(key);
        var apiKey = await _context.ApiKeys.FirstOrDefaultAsync(a => a.Key == hashedKey);
        
        if (apiKey != null)
        {
            apiKey.RequestCount++;
            apiKey.LastUsedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }
    }

    private static string GenerateApiKey()
    {
        // Format: ls_api_XXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXX
        var bytes = RandomNumberGenerator.GetBytes(24);
        return "ls_api_" + Convert.ToHexString(bytes).ToLower();
    }

    private static string HashKey(string key)
    {
        using var sha256 = SHA256.Create();
        var bytes = Encoding.UTF8.GetBytes(key);
        var hash = sha256.ComputeHash(bytes);
        return Convert.ToHexString(hash).ToLower();
    }
}
