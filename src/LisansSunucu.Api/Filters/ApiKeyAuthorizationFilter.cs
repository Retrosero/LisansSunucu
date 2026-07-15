using LisansSunucu.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace LisansSunucu.Api.Filters;

/// <summary>
/// Validates an API key supplied by a mobile client and exposes only the
/// company associated with that key to the endpoint action.
/// </summary>
public sealed class ApiKeyAuthorizationFilter : IAsyncActionFilter
{
    public const string CompanyIdItemKey = "AuthorizedCompanyId";

    private readonly IApiKeyService _apiKeyService;

    public ApiKeyAuthorizationFilter(IApiKeyService apiKeyService) => _apiKeyService = apiKeyService;

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var apiKey = context.HttpContext.Request.Headers["X-API-Key"].ToString();
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            context.Result = new UnauthorizedObjectResult(new { message = "X-API-Key header is required." });
            return;
        }

        var (isValid, key) = await _apiKeyService.ValidateApiKeyAsync(apiKey);
        if (!isValid || key is null)
        {
            context.Result = new UnauthorizedObjectResult(new { message = "API key is invalid or expired." });
            return;
        }

        var permissions = key.Permissions ?? string.Empty;
        if (!permissions.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Contains("sync:read", StringComparer.OrdinalIgnoreCase))
        {
            context.Result = new ObjectResult(new { message = "API key does not have sync:read permission." })
            {
                StatusCode = StatusCodes.Status403Forbidden
            };
            return;
        }

        context.HttpContext.Items[CompanyIdItemKey] = key.CompanyId;
        await _apiKeyService.IncrementUsageAsync(apiKey);
        await next();
    }
}
