using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using LisansSunucu.Api.Data;
using LisansSunucu.Api.Models.Mikro;

namespace LisansSunucu.Api.Controllers;

/// <summary>
/// Android uygulamasından gelen evrakları kuyruğa ekler
/// Sync Adapter Windows Service bu kuyruktan işler
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class QueueController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ILogger<QueueController> _logger;

    public QueueController(AppDbContext context, ILogger<QueueController> logger)
    {
        _context = context;
        _logger = logger;
    }

    #region Evrak Kuyruğa Ekleme

    /// <summary>
    /// Satış Faturası - Kuyruğa ekle
    /// </summary>
    [HttpPost("sales-invoice")]
    public async Task<ActionResult<QueueResponse>> QueueSalesInvoice([FromBody] JsonDocument payload)
    {
        return await QueueDocument(payload, "sales_invoice");
    }

    /// <summary>
    /// Alış Faturası - Kuyruğa ekle
    /// </summary>
    [HttpPost("purchase-invoice")]
    public async Task<ActionResult<QueueResponse>> QueuePurchaseInvoice([FromBody] JsonDocument payload)
    {
        return await QueueDocument(payload, "purchase_invoice");
    }

    /// <summary>
    /// Satış İadesi - Kuyruğa ekle
    /// </summary>
    [HttpPost("sales-return")]
    public async Task<ActionResult<QueueResponse>> QueueSalesReturn([FromBody] JsonDocument payload)
    {
        return await QueueDocument(payload, "sales_return");
    }

    /// <summary>
    /// Alış İadesi - Kuyruğa ekle
    /// </summary>
    [HttpPost("purchase-return")]
    public async Task<ActionResult<QueueResponse>> QueuePurchaseReturn([FromBody] JsonDocument payload)
    {
        return await QueueDocument(payload, "purchase_return");
    }

    /// <summary>
    /// Tahsilat - Kuyruğa ekle (Nakit, Çek, Senet, Havale, KK)
    /// </summary>
    [HttpPost("collection")]
    public async Task<ActionResult<QueueResponse>> QueueCollection([FromBody] JsonDocument payload)
    {
        return await QueueDocument(payload, "collection");
    }

    /// <summary>
    /// Tediye (Ödeme) - Kuyruğa ekle
    /// </summary>
    [HttpPost("payment")]
    public async Task<ActionResult<QueueResponse>> QueuePayment([FromBody] JsonDocument payload)
    {
        return await QueueDocument(payload, "payment");
    }

    /// <summary>
    /// Satış Siparişi - Kuyruğa ekle
    /// </summary>
    [HttpPost("sales-order")]
    public async Task<ActionResult<QueueResponse>> QueueSalesOrder([FromBody] JsonDocument payload)
    {
        return await QueueDocument(payload, "sales_order");
    }

    /// <summary>
    /// Alış Siparişi - Kuyruğa ekle
    /// </summary>
    [HttpPost("purchase-order")]
    public async Task<ActionResult<QueueResponse>> QueuePurchaseOrder([FromBody] JsonDocument payload)
    {
        return await QueueDocument(payload, "purchase_order");
    }

    /// <summary>
    /// Satış İrsaliyesi - Kuyruğa ekle
    /// </summary>
    [HttpPost("sales-dispatch")]
    public async Task<ActionResult<QueueResponse>> QueueSalesDispatch([FromBody] JsonDocument payload)
    {
        return await QueueDocument(payload, "sales_dispatch");
    }

    /// <summary>
    /// Alış İrsaliyesi - Kuyruğa ekle
    /// </summary>
    [HttpPost("purchase-dispatch")]
    public async Task<ActionResult<QueueResponse>> QueuePurchaseDispatch([FromBody] JsonDocument payload)
    {
        return await QueueDocument(payload, "purchase_dispatch");
    }

    /// <summary>
    /// Toplu evrak ekleme (batch)
    /// </summary>
    [HttpPost("batch")]
    public async Task<ActionResult<BatchQueueResponse>> QueueBatch([FromBody] List<BatchQueueItem> items)
    {
        var response = new BatchQueueResponse();
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        foreach (var item in items)
        {
            try
            {
                var result = await QueueDocument(item.Payload, item.DocumentType, item.Priority, item.DeviceId, item.UserId);
                if (result.Result is OkObjectResult okResult && okResult.Value is QueueResponse queueResponse)
                {
                    response.SuccessCount++;
                    response.Items.Add(new BatchQueueResult
                    {
                        ExternalId = queueResponse.ExternalId,
                        QueueId = queueResponse.QueueId,
                        Status = "queued"
                    });
                }
            }
            catch (Exception ex)
            {
                response.FailedCount++;
                response.Items.Add(new BatchQueueResult
                {
                    ExternalId = item.Payload.RootElement.GetProperty("externalId").GetString() ?? "unknown",
                    Status = "failed",
                    Error = ex.Message
                });
            }
        }

        stopwatch.Stop();
        response.ProcessingTimeMs = (int)stopwatch.ElapsedMilliseconds;
        response.Success = response.FailedCount == 0;

        return Ok(response);
    }

    #endregion

    #region Kuyruk Durumu

    /// <summary>
    /// Tüm firmaların kuyruk durumunu getir
    /// </summary>
    [HttpGet("status")]
    public async Task<ActionResult<IEnumerable<QueueSummary>>> GetQueueStatus()
    {
        var summaries = await _context.Companies
            .Where(c => c.IsActive)
            .Select(c => new QueueSummary
            {
                CompanyId = c.Id,
                CompanyName = c.Name,
                PendingCount = _context.SyncQueue.Count(q => q.CompanyId == c.Id && q.Status == QueueStatus.Pending),
                ProcessingCount = _context.SyncQueue.Count(q => q.CompanyId == c.Id && q.Status == QueueStatus.Processing),
                FailedCount = _context.SyncQueue.Count(q => q.CompanyId == c.Id && q.Status == QueueStatus.Failed),
                DeadLetterCount = _context.SyncQueue.Count(q => q.CompanyId == c.Id && q.Status == QueueStatus.DeadLetter),
                CompletedTodayCount = _context.ProcessedQueue.Count(p => p.CompanyId == c.Id && p.ProcessedAt >= DateTime.UtcNow.Date),
                OldestPendingAt = _context.SyncQueue
                    .Where(q => q.CompanyId == c.Id && q.Status == QueueStatus.Pending)
                    .OrderBy(q => q.QueuedAt)
                    .Select(q => (DateTime?)q.QueuedAt)
                    .FirstOrDefault(),
                OldestPendingMinutes = (int)(DateTime.UtcNow - _context.SyncQueue
                    .Where(q => q.CompanyId == c.Id && q.Status == QueueStatus.Pending)
                    .OrderBy(q => q.QueuedAt)
                    .Select(q => q.QueuedAt)
                    .FirstOrDefault()).TotalMinutes
            })
            .ToListAsync();

        return Ok(summaries);
    }

    /// <summary>
    /// Belirli bir firmanın kuyruk öğelerini getir
    /// </summary>
    [HttpGet("items")]
    public async Task<ActionResult<IEnumerable<SyncQueueItem>>> GetQueueItems(
        [FromQuery] int companyId,
        [FromQuery] QueueStatus? status = null,
        [FromQuery] string? documentType = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        var query = _context.SyncQueue
            .Where(q => q.CompanyId == companyId)
            .AsQueryable();

        if (status.HasValue)
            query = query.Where(q => q.Status == status.Value);

        if (!string.IsNullOrEmpty(documentType))
            query = query.Where(q => q.DocumentType == documentType);

        return Ok(await query
            .OrderBy(q => q.Priority)
            .ThenBy(q => q.QueuedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync());
    }

    /// <summary>
    /// Kuyruk öğesi detayı
    /// </summary>
    [HttpGet("items/{id}")]
    public async Task<ActionResult<SyncQueueItem>> GetQueueItem(long id)
    {
        var item = await _context.SyncQueue.FindAsync(id);
        if (item == null)
            return NotFound();

        return Ok(item);
    }

    /// <summary>
    /// Kuyruk öğesini yeniden kuyruğa ekle (retry)
    /// </summary>
    [HttpPost("items/{id}/retry")]
    public async Task<IActionResult> RetryQueueItem(long id)
    {
        var item = await _context.SyncQueue.FindAsync(id);
        if (item == null)
            return NotFound();

        if (item.Status != QueueStatus.Failed && item.Status != QueueStatus.DeadLetter)
            return BadRequest(new { message = "Sadece başarısız öğeler yeniden denebilir" });

        item.Status = QueueStatus.Pending;
        item.RetryCount = 0;
        item.LastError = null;
        item.QueuedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return Ok(new { message = "Yeniden kuyruğa eklendi", queueId = item.Id });
    }

    /// <summary>
    /// Başarısız kuyruk öğelerini toplu yeniden dene
    /// </summary>
    [HttpPost("retry-all")]
    public async Task<ActionResult<int>> RetryAllFailed([FromQuery] int companyId)
    {
        var count = await _context.SyncQueue
            .Where(q => q.CompanyId == companyId && 
                       (q.Status == QueueStatus.Failed || q.Status == QueueStatus.DeadLetter))
            .ExecuteUpdateAsync(s => s
                .SetProperty(q => q.Status, QueueStatus.Pending)
                .SetProperty(q => q.RetryCount, 0)
                .SetProperty(q => q.LastError, (string?)null)
                .SetProperty(q => q.QueuedAt, DateTime.UtcNow));

        return Ok(new { retriedCount = count });
    }

    #endregion

    #region Dead Letter Queue

    /// <summary>
    /// Başarısız öğeleri (dead letter) getir
    /// </summary>
    [HttpGet("dead-letter")]
    public async Task<ActionResult<IEnumerable<FailedQueueItem>>> GetDeadLetterItems(
        [FromQuery] int companyId,
        [FromQuery] bool? unresolvedOnly = true,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        var query = _context.FailedQueue
            .Where(f => f.CompanyId == companyId)
            .AsQueryable();

        if (unresolvedOnly == true)
            query = query.Where(f => !f.IsResolved);

        return Ok(await query
            .OrderByDescending(f => f.FailedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync());
    }

    /// <summary>
    /// Başarısız öğeyi çözüldü olarak işaretle
    /// </summary>
    [HttpPost("dead-letter/{id}/resolve")]
    public async Task<IActionResult> ResolveDeadLetter(long id, [FromBody] ResolveDeadLetterDto dto)
    {
        var item = await _context.FailedQueue.FindAsync(id);
        if (item == null)
            return NotFound();

        item.IsResolved = true;
        item.ResolvedAt = DateTime.UtcNow;
        item.ResolvedBy = dto.ResolvedBy;

        await _context.SaveChangesAsync();

        return Ok(new { message = "Çözüldü olarak işaretlendi" });
    }

    #endregion

    #region Processed Queue

    /// <summary>
    /// İşlenmiş öğeleri getir
    /// </summary>
    [HttpGet("processed")]
    public async Task<ActionResult<IEnumerable<ProcessedQueueItem>>> GetProcessedItems(
        [FromQuery] int companyId,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        var query = _context.ProcessedQueue
            .Where(p => p.CompanyId == companyId)
            .AsQueryable();

        if (fromDate.HasValue)
            query = query.Where(p => p.ProcessedAt >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(p => p.ProcessedAt <= toDate.Value);

        return Ok(await query
            .OrderByDescending(p => p.ProcessedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync());
    }

    #endregion

    #region Yardımcı Metodlar

    private async Task<ActionResult<QueueResponse>> QueueDocument(
        JsonDocument payload,
        string documentType,
        int priority = 5,
        string? deviceId = null,
        string? userId = null)
    {
        // Payload'dan gerekli bilgileri çıkar
        var externalId = GetStringProperty(payload, "externalId") ?? Guid.NewGuid().ToString();
        var documentNumber = GetStringProperty(payload, "documentNumber");
        var documentDate = GetDateTimeProperty(payload, "documentDate") ?? DateTime.UtcNow;
        var companyId = GetIntProperty(payload, "companyId");

        if (companyId == null)
            return BadRequest(new { message = "companyId gerekli" });

        // Aynı externalId var mı kontrol et
        var existing = await _context.SyncQueue
            .FirstOrDefaultAsync(q => q.CompanyId == companyId.Value && q.ExternalId == externalId);

        if (existing != null)
        {
            // Güncelle (idempotent)
            existing.Payload = payload.RootElement.GetRawText();
            existing.DocumentDate = documentDate;
            existing.DocumentNumber = documentNumber;
            existing.Status = QueueStatus.Pending;
            existing.QueuedAt = DateTime.UtcNow;
            existing.RetryCount = 0;

            await _context.SaveChangesAsync();

            return Ok(new QueueResponse
            {
                Success = true,
                Message = "Mevcut kayıt güncellendi",
                QueueId = existing.Id,
                ExternalId = externalId,
                Status = existing.Status.ToString()
            });
        }

        // Yeni kuyruk öğesi oluştur
        var queueItem = new SyncQueueItem
        {
            CompanyId = companyId.Value,
            DocumentType = documentType,
            ExternalId = externalId,
            DocumentNumber = documentNumber,
            DocumentDate = documentDate,
            Payload = payload.RootElement.GetRawText(),
            Status = QueueStatus.Pending,
            Priority = priority,
            DeviceId = deviceId ?? GetStringProperty(payload, "deviceId"),
            UserId = userId ?? GetStringProperty(payload, "userId"),
            QueuedAt = DateTime.UtcNow
        };

        _context.SyncQueue.Add(queueItem);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Evrak kuyruğa eklendi: {DocumentType} - {ExternalId} - Company: {CompanyId}",
            documentType, externalId, companyId);

        return Ok(new QueueResponse
        {
            Success = true,
            Message = "Kuyruğa eklendi",
            QueueId = queueItem.Id,
            ExternalId = externalId,
            Status = queueItem.Status.ToString()
        });
    }

    private static string? GetStringProperty(JsonDocument doc, string propertyName)
    {
        if (doc.RootElement.TryGetProperty(propertyName, out var prop))
            return prop.GetString();
        return null;
    }

    private static int? GetIntProperty(JsonDocument doc, string propertyName)
    {
        if (doc.RootElement.TryGetProperty(propertyName, out var prop))
            return prop.GetInt32();
        return null;
    }

    private static DateTime? GetDateTimeProperty(JsonDocument doc, string propertyName)
    {
        if (doc.RootElement.TryGetProperty(propertyName, out var prop))
        {
            if (prop.ValueKind == JsonValueKind.String)
                return DateTime.Parse(prop.GetString()!);
            if (prop.ValueKind == JsonValueKind.Number)
                return DateTimeOffset.FromUnixTimeMilliseconds(prop.GetInt64()).DateTime;
        }
        return null;
    }

    #endregion
}

// DTOs
public class QueueResponse
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public long QueueId { get; set; }
    public string? ExternalId { get; set; }
    public string? Status { get; set; }
}

public class BatchQueueItem
{
    public string DocumentType { get; set; } = string.Empty;
    public JsonDocument Payload { get; set; } = null!;
    public int Priority { get; set; } = 5;
    public string? DeviceId { get; set; }
    public string? UserId { get; set; }
}

public class BatchQueueResponse
{
    public bool Success { get; set; }
    public int SuccessCount { get; set; }
    public int FailedCount { get; set; }
    public int ProcessingTimeMs { get; set; }
    public List<BatchQueueResult> Items { get; set; } = new();
}

public class BatchQueueResult
{
    public string ExternalId { get; set; } = string.Empty;
    public long QueueId { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Error { get; set; }
}

public class ResolveDeadLetterDto
{
    public string ResolvedBy { get; set; } = "Admin";
}
