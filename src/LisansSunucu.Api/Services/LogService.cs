using Microsoft.EntityFrameworkCore;
using LisansSunucu.Api.Data;
using LisansSunucu.Api.Models;

namespace LisansSunucu.Api.Services;

public interface ILogService
{
    Task<ErrorLog> LogErrorAsync(ErrorLog log);
    Task<IEnumerable<ErrorLog>> GetLogsAsync(int page = 1, int pageSize = 50, int? companyId = null, AppLogLevel? minLevel = null, bool? unresolved = null);
    Task<ErrorLog?> GetLogByIdAsync(int id);
    Task<bool> ResolveLogAsync(int id, string resolvedBy);
    Task<IEnumerable<ErrorLog>> GetRecentErrorsAsync(int count = 20);
    Task<Dictionary<string, int>> GetErrorCountByCompanyAsync();
    Task<IEnumerable<ErrorLog>> SearchLogsAsync(string searchTerm, int page = 1, int pageSize = 50);
    Task<DashboardStats> GetDashboardStatsAsync();
}

public class LogService : ILogService
{
    private readonly AppDbContext _context;

    public LogService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<ErrorLog> LogErrorAsync(ErrorLog log)
    {
        log.Timestamp = DateTime.UtcNow;
        _context.ErrorLogs.Add(log);
        await _context.SaveChangesAsync();
        return log;
    }

    public async Task<IEnumerable<ErrorLog>> GetLogsAsync(int page = 1, int pageSize = 50, int? companyId = null, AppLogLevel? minLevel = null, bool? unresolved = null)
    {
        var query = _context.ErrorLogs
            .Include(l => l.Company)
            .AsQueryable();

        if (companyId.HasValue)
            query = query.Where(l => l.CompanyId == companyId);

        if (minLevel.HasValue)
            query = query.Where(l => l.Level >= minLevel.Value);

        if (unresolved.HasValue)
            query = query.Where(l => l.IsResolved == !unresolved.Value);

        return await query
            .OrderByDescending(l => l.Timestamp)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
    }

    public async Task<ErrorLog?> GetLogByIdAsync(int id)
    {
        return await _context.ErrorLogs
            .Include(l => l.Company)
            .FirstOrDefaultAsync(l => l.Id == id);
    }

    public async Task<bool> ResolveLogAsync(int id, string resolvedBy)
    {
        var log = await _context.ErrorLogs.FindAsync(id);
        if (log == null)
            return false;

        log.IsResolved = true;
        log.ResolvedAt = DateTime.UtcNow;
        log.ResolvedBy = resolvedBy;

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<IEnumerable<ErrorLog>> GetRecentErrorsAsync(int count = 20)
    {
        return await _context.ErrorLogs
            .Include(l => l.Company)
            .Where(l => l.Level >= AppLogLevel.Error)
            .OrderByDescending(l => l.Timestamp)
            .Take(count)
            .ToListAsync();
    }

    public async Task<Dictionary<string, int>> GetErrorCountByCompanyAsync()
    {
        return await _context.ErrorLogs
            .Where(l => !l.IsResolved && l.Level >= AppLogLevel.Error)
            .Include(l => l.Company)
            .GroupBy(l => l.Company != null ? l.Company.Name : "Bilinmeyen")
            .Select(g => new { Company = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Company, x => x.Count);
    }

    public async Task<IEnumerable<ErrorLog>> SearchLogsAsync(string searchTerm, int page = 1, int pageSize = 50)
    {
        var term = searchTerm.ToLower();
        return await _context.ErrorLogs
            .Include(l => l.Company)
            .Where(l => l.Message.ToLower().Contains(term) ||
                       (l.Details != null && l.Details.ToLower().Contains(term)) ||
                       (l.EventType != null && l.EventType.ToLower().Contains(term)))
            .OrderByDescending(l => l.Timestamp)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
    }

    public async Task<DashboardStats> GetDashboardStatsAsync()
    {
        var now = DateTime.UtcNow;
        var today = now.Date;
        var weekAgo = now.AddDays(-7);

        var stats = new DashboardStats
        {
            TotalCompanies = await _context.Companies.CountAsync(c => c.IsActive),
            TotalLicenses = await _context.Licenses.CountAsync(l => l.Status == LicenseStatus.Active),
            TotalApiKeys = await _context.ApiKeys.CountAsync(a => a.Status == ApiKeyStatus.Active),
            
            UnresolvedErrors = await _context.ErrorLogs.CountAsync(l => !l.IsResolved && l.Level >= AppLogLevel.Error),
            UnresolvedCritical = await _context.ErrorLogs.CountAsync(l => !l.IsResolved && l.Level == AppLogLevel.Critical),
            
            TodayErrors = await _context.ErrorLogs.CountAsync(l => l.Timestamp >= today && l.Level >= AppLogLevel.Error),
            WeekErrors = await _context.ErrorLogs.CountAsync(l => l.Timestamp >= weekAgo && l.Level >= AppLogLevel.Error),
            
            ExpiringLicenses = await _context.Licenses.CountAsync(l => 
                l.Status == LicenseStatus.Active && 
                l.ExpiryDate <= now.AddDays(7) && 
                l.ExpiryDate > now),
            
            ExpiringApiKeys = await _context.ApiKeys.CountAsync(a => 
                a.Status == ApiKeyStatus.Active && 
                a.ExpiryDate.HasValue && 
                a.ExpiryDate.Value <= now.AddDays(7) && 
                a.ExpiryDate.Value > now),
            
            RecentErrors = await GetRecentErrorsAsync(10)
        };

        return stats;
    }
}

public class DashboardStats
{
    public int TotalCompanies { get; set; }
    public int TotalLicenses { get; set; }
    public int TotalApiKeys { get; set; }
    public int UnresolvedErrors { get; set; }
    public int UnresolvedCritical { get; set; }
    public int TodayErrors { get; set; }
    public int WeekErrors { get; set; }
    public int ExpiringLicenses { get; set; }
    public int ExpiringApiKeys { get; set; }
    public IEnumerable<ErrorLog> RecentErrors { get; set; } = new List<ErrorLog>();
}
