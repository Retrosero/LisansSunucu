using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LisansSunucu.Api.Models.Mikro;

/// <summary>
/// Senkronizasyon kayıtları - hangi verilerin senkronize edildiğini takip eder
/// </summary>
public class SyncRecord
{
    [Key]
    public int Id { get; set; }

    [Required]
    public int CompanyId { get; set; }

    [ForeignKey(nameof(CompanyId))]
    public virtual Company? Company { get; set; }

    [Required]
    [MaxLength(50)]
    public string EntityType { get; set; } = string.Empty; // CariHesap, StokKart, Siparis, vb.

    [Required]
    [MaxLength(50)]
    public string ExternalId { get; set; } = string.Empty; // Mikro'daki benzersiz ID

    public int? LocalId { get; set; } // Yerel veritabanındaki ID

    public DateTime SyncedAt { get; set; } = DateTime.UtcNow;

    public SyncStatus Status { get; set; } = SyncStatus.Synced;

    [MaxLength(500)]
    public string? ErrorMessage { get; set; }

    [MaxLength(20)]
    public string? LastOperation { get; set; } // Insert, Update, Delete

    public DateTime? LastAttemptAt { get; set; }

    public int RetryCount { get; set; } = 0;
}

public enum SyncStatus
{
    Pending = 0,
    Synced = 1,
    Failed = 2,
    RetryPending = 3
}

/// <summary>
/// Senkronizasyon durumu özeti
/// </summary>
public class SyncSummary
{
    public int CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;

    public int TotalCariCount { get; set; }
    public int TotalStokCount { get; set; }
    public int TotalSiparisCount { get; set; }
    public int TotalHareketCount { get; set; }

    public DateTime? LastSyncAt { get; set; }
    public int PendingCount { get; set; }
    public int FailedCount { get; set; }
}

/// <summary>
/// Gelen senkronizasyon verisi (webhook için)
/// </summary>
public class SyncRequest
{
    public int CompanyId { get; set; }
    public string EntityType { get; set; } = string.Empty;
    public List<SyncDataItem> Items { get; set; } = new();
}

public class SyncDataItem
{
    public string ExternalId { get; set; } = string.Empty;
    public string Action { get; set; } = "upsert"; // upsert, delete
    public Dictionary<string, object?> Data { get; set; } = new();
}

/// <summary>
/// Senkronizasyon yanıtı
/// </summary>
public class SyncResponse
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public int ProcessedCount { get; set; }
    public int FailedCount { get; set; }
    public List<SyncError> Errors { get; set; } = new();
}

public class SyncError
{
    public string ExternalId { get; set; } = string.Empty;
    public string? ErrorMessage { get; set; }
}
