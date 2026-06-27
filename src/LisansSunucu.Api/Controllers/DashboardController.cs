using Microsoft.AspNetCore.Mvc;
using LisansSunucu.Api.Services;

namespace LisansSunucu.Api.Controllers;

public class DashboardController : Controller
{
    private readonly ILogService _logService;
    private readonly ILicenseService _licenseService;
    private readonly IApiKeyService _apiKeyService;

    public DashboardController(
        ILogService logService, 
        ILicenseService licenseService,
        IApiKeyService apiKeyService)
    {
        _logService = logService;
        _licenseService = licenseService;
        _apiKeyService = apiKeyService;
    }

    public async Task<IActionResult> Index()
    {
        var stats = await _logService.GetDashboardStatsAsync();
        return View(stats);
    }

    public async Task<IActionResult> Logs(
        int page = 1, 
        int? companyId = null, 
        string? level = null,
        bool? unresolved = null,
        string? search = null)
    {
        var minLevel = level?.ToLower() switch
        {
            "debug" => Models.AppLogLevel.Debug,
            "info" => Models.AppLogLevel.Info,
            "warning" => Models.AppLogLevel.Warning,
            "error" => Models.AppLogLevel.Error,
            "critical" => Models.AppLogLevel.Critical,
            _ => (Models.AppLogLevel?)null
        };

        var logs = await _logService.GetLogsAsync(page, 50, companyId, minLevel, unresolved);
        var stats = await _logService.GetDashboardStatsAsync();

        ViewBag.Stats = stats;
        ViewBag.CurrentPage = page;
        ViewBag.CompanyId = companyId;
        ViewBag.Level = level;
        ViewBag.Unresolved = unresolved;
        ViewBag.Search = search;

        return View(logs);
    }

    public async Task<IActionResult> Companies()
    {
        var stats = await _logService.GetDashboardStatsAsync();
        ViewBag.Stats = stats;
        return View();
    }

    public async Task<IActionResult> Licenses()
    {
        var stats = await _logService.GetDashboardStatsAsync();
        var expiring = await _licenseService.GetExpiringLicensesAsync();
        ViewBag.Stats = stats;
        ViewBag.ExpiringLicenses = expiring;
        return View();
    }

    public async Task<IActionResult> ApiKeys()
    {
        var stats = await _logService.GetDashboardStatsAsync();
        var expiring = await _apiKeyService.GetExpiringApiKeysAsync();
        ViewBag.Stats = stats;
        ViewBag.ExpiringApiKeys = expiring;
        return View();
    }

    public async Task<IActionResult> LogDetail(int id)
    {
        var log = await _logService.GetLogByIdAsync(id);
        if (log == null)
            return NotFound();

        return View(log);
    }
}
