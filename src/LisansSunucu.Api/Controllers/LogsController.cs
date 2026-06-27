using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using LisansSunucu.Api.Data;
using LisansSunucu.Api.Models;
using LisansSunucu.Api.Services;

namespace LisansSunucu.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class LogsController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ILogService _logService;

    public LogsController(AppDbContext context, ILogService logService)
    {
        _context = context;
        _logService = logService;
    }

    [HttpGet]
    public async Task<ActionResult<LogsResponseDto>> GetLogs(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        [FromQuery] int? companyId = null,
        [FromQuery] AppLogLevel? minLevel = null,
        [FromQuery] bool? unresolved = null,
        [FromQuery] string? search = null)
    {
        IEnumerable<ErrorLog> logs;
        
        if (!string.IsNullOrEmpty(search))
        {
            logs = await _logService.SearchLogsAsync(search, page, pageSize);
        }
        else
        {
            logs = await _logService.GetLogsAsync(page, pageSize, companyId, minLevel, unresolved);
        }

        var totalCount = await GetLogsCountAsync(companyId, minLevel, unresolved);
        
        var logDtos = logs.Select(l => new LogDto
        {
            Id = l.Id,
            CompanyId = l.CompanyId,
            CompanyName = l.Company?.Name,
            Source = l.Source,
            Level = l.Level.ToString(),
            Message = l.Message,
            Details = l.Details,
            MachineName = l.MachineName,
            AppVersion = l.AppVersion,
            CorrelationId = l.CorrelationId,
            EventType = l.EventType,
            Timestamp = l.Timestamp,
            IsResolved = l.IsResolved,
            ResolvedAt = l.ResolvedAt,
            ResolvedBy = l.ResolvedBy
        });

        return Ok(new LogsResponseDto
        {
            Logs = logDtos,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            TotalPages = (int)Math.Ceiling((double)totalCount / pageSize)
        });
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<LogDto>> GetLog(int id)
    {
        var log = await _logService.GetLogByIdAsync(id);
        if (log == null)
            return NotFound();

        return Ok(new LogDto
        {
            Id = log.Id,
            CompanyId = log.CompanyId,
            CompanyName = log.Company?.Name,
            Source = log.Source,
            Level = log.Level.ToString(),
            Message = log.Message,
            Details = log.Details,
            MachineName = log.MachineName,
            AppVersion = log.AppVersion,
            CorrelationId = log.CorrelationId,
            EventType = log.EventType,
            Timestamp = log.Timestamp,
            IsResolved = log.IsResolved,
            ResolvedAt = log.ResolvedAt,
            ResolvedBy = log.ResolvedBy
        });
    }

    [HttpPost]
    public async Task<ActionResult<LogDto>> CreateLog([FromBody] CreateLogDto dto)
    {
        // API key validation (basit implementasyon)
        if (!Request.Headers.TryGetValue("X-API-Key", out var apiKeyHeader))
            return Unauthorized(new { message = "API anahtarı gerekli" });

        var apiKey = await _context.ApiKeys
            .Include(a => a.Company)
            .FirstOrDefaultAsync(a => a.Key == apiKeyHeader.ToString().Replace("Bearer ", ""));

        // Şirket otomatik belirlenir
        var companyId = dto.CompanyId;
        if (apiKey != null && apiKey.CompanyId > 0)
            companyId = apiKey.CompanyId;

        var log = new ErrorLog
        {
            CompanyId = companyId,
            Source = dto.Source,
            Level = dto.Level,
            Message = dto.Message,
            Details = dto.Details,
            MachineName = dto.MachineName,
            AppVersion = dto.AppVersion,
            CorrelationId = dto.CorrelationId,
            EventType = dto.EventType
        };

        var created = await _logService.LogErrorAsync(log);

        return CreatedAtAction(nameof(GetLog), new { id = created.Id }, new LogDto
        {
            Id = created.Id,
            Level = created.Level.ToString(),
            Message = created.Message,
            Timestamp = created.Timestamp
        });
    }

    [HttpPost("{id}/resolve")]
    public async Task<IActionResult> ResolveLog(int id, [FromBody] ResolveLogDto dto)
    {
        var success = await _logService.ResolveLogAsync(id, dto.ResolvedBy);
        
        if (!success)
            return NotFound();

        return Ok(new { message = "Log çözüldü olarak işaretlendi" });
    }

    [HttpGet("stats")]
    public async Task<ActionResult<LogStatsDto>> GetStats()
    {
        var stats = await _logService.GetDashboardStatsAsync();

        return Ok(new LogStatsDto
        {
            TotalCompanies = stats.TotalCompanies,
            TotalLicenses = stats.TotalLicenses,
            TotalApiKeys = stats.TotalApiKeys,
            UnresolvedErrors = stats.UnresolvedErrors,
            UnresolvedCritical = stats.UnresolvedCritical,
            TodayErrors = stats.TodayErrors,
            WeekErrors = stats.WeekErrors,
            ExpiringLicenses = stats.ExpiringLicenses,
            ExpiringApiKeys = stats.ExpiringApiKeys
        });
    }

    [HttpGet("by-company")]
    public async Task<ActionResult<Dictionary<string, int>>> GetErrorsByCompany()
    {
        return Ok(await _logService.GetErrorCountByCompanyAsync());
    }

    private async Task<int> GetLogsCountAsync(int? companyId, AppLogLevel? minLevel, bool? unresolved)
    {
        var query = _context.ErrorLogs.AsQueryable();

        if (companyId.HasValue)
            query = query.Where(l => l.CompanyId == companyId);

        if (minLevel.HasValue)
            query = query.Where(l => l.Level >= minLevel.Value);

        if (unresolved.HasValue)
            query = query.Where(l => l.IsResolved == !unresolved.Value);

        return await query.CountAsync();
    }
}

// DTOs
public class LogsResponseDto
{
    public IEnumerable<LogDto> Logs { get; set; } = new List<LogDto>();
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }
    public int TotalPages { get; set; }
}

public class LogDto
{
    public int Id { get; set; }
    public int? CompanyId { get; set; }
    public string? CompanyName { get; set; }
    public string Source { get; set; } = string.Empty;
    public string Level { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? Details { get; set; }
    public string? MachineName { get; set; }
    public string? AppVersion { get; set; }
    public string? CorrelationId { get; set; }
    public string? EventType { get; set; }
    public DateTime Timestamp { get; set; }
    public bool IsResolved { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public string? ResolvedBy { get; set; }
}

public class CreateLogDto
{
    public int? CompanyId { get; set; }
    public string Source { get; set; } = string.Empty;
    public AppLogLevel Level { get; set; } = AppLogLevel.Error;
    public string Message { get; set; } = string.Empty;
    public string? Details { get; set; }
    public string? MachineName { get; set; }
    public string? AppVersion { get; set; }
    public string? CorrelationId { get; set; }
    public string? EventType { get; set; }
}

public class ResolveLogDto
{
    public string ResolvedBy { get; set; } = string.Empty;
}

public class LogStatsDto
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
}
