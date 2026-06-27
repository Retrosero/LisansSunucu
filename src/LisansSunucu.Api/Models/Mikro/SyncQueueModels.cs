using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LisansSunucu.Api.Models.Mikro;

/// <summary>
/// Senkronizasyon Kuyruğu - Android uygulamadan gelen evraklar
/// Outbox pattern ile çalışır
/// </summary>
public class SyncQueueItem
{
    [Key]
    public long Id { get; set; }

    [Required]
    public int CompanyId { get; set; }

    [ForeignKey(nameof(CompanyId))]
    public virtual Company? Company { get; set; }

    /// <summary>
    /// Evrak tipi: sales_invoice, purchase_invoice, sales_return, purchase_return,
    /// collection, payment, sales_order, purchase_order, sales_dispatch, purchase_dispatch
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string DocumentType { get; set; } = string.Empty;

    /// <summary>
    /// Benzersiz external ID (Android app'ten gelen UUID)
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string ExternalId { get; set; } = string.Empty;

    /// <summary>
    /// Evrak numarası (oto veya manuel)
    /// </summary>
    [MaxLength(30)]
    public string? DocumentNumber { get; set; }

    /// <summary>
    /// Evrak tarihi
    /// </summary>
    public DateTime DocumentDate { get; set; }

    /// <summary>
    /// JSON payload - tüm evrak verisi
    /// </summary>
    [Required]
    public string Payload { get; set; } = "{}";

    /// <summary>
    /// Durum: Pending, Processing, Completed, Failed
    /// </summary>
    public QueueStatus Status { get; set; } = QueueStatus.Pending;

    /// <summary>
    /// Kaç kez denendi
    /// </summary>
    public int RetryCount { get; set; } = 0;

    /// <summary>
    /// Maksimum deneme sayısı
    /// </summary>
    public int MaxRetries { get; set; } = 3;

    /// <summary>
    /// Son hata mesajı
    /// </summary>
    [MaxLength(2000)]
    public string? LastError { get; set; }

    /// <summary>
    /// Mikro'da oluşturulan RECno
    /// </summary>
    public int? MikroRecno { get; set; }

    /// <summary>
    /// İşlem önceliği (1=yüksek, 10=düşük)
    /// </summary>
    public int Priority { get; set; } = 5;

    /// <summary>
    /// Kuyruğa girme zamanı
    /// </summary>
    public DateTime QueuedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// İşlenmeye başlama zamanı
    /// </summary>
    public DateTime? ProcessingStartedAt { get; set; }

    /// <summary>
    /// İşlem tamamlanma zamanı
    /// </summary>
    public DateTime? CompletedAt { get; set; }

    /// <summary>
    /// İpucu: Hangi cihazdan geldi
    /// </summary>
    [MaxLength(100)]
    public string? DeviceId { get; set; }

    /// <summary>
    /// Kullanıcı ID (Android'den)
    /// </summary>
    [MaxLength(100)]
    public string? UserId { get; set; }
}

public enum QueueStatus
{
    Pending = 0,
    Processing = 1,
    Completed = 2,
    Failed = 3,
    DeadLetter = 4  // Kalıcı hata - manuel müdahale gerekli
}

/// <summary>
/// İşlenmiş kuyruk öğeleri (geçmiş)
/// </summary>
public class ProcessedQueueItem
{
    [Key]
    public long Id { get; set; }

    public long OriginalQueueId { get; set; }

    public int CompanyId { get; set; }

    [MaxLength(50)]
    public string DocumentType { get; set; } = string.Empty;

    [MaxLength(100)]
    public string ExternalId { get; set; } = string.Empty;

    [MaxLength(30)]
    public string? DocumentNumber { get; set; }

    public DateTime DocumentDate { get; set; }

    /// <summary>
    /// Mikro'da oluşturulan kayıt ID'leri (JSON array)
    /// </summary>
    public string? MikroIds { get; set; }

    /// <summary>
    /// İşlem süresi (ms)
    /// </summary>
    public int ProcessingTimeMs { get; set; }

    public DateTime ProcessedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Orijinal payload (opsiyonel - büyük veri için null)
    /// </summary>
    public string? Payload { get; set; }
}

/// <summary>
/// Başarısız kuyruk öğeleri (dead letter queue)
/// </summary>
public class FailedQueueItem
{
    [Key]
    public long Id { get; set; }

    public long OriginalQueueId { get; set; }

    public int CompanyId { get; set; }

    [MaxLength(50)]
    public string DocumentType { get; set; } = string.Empty;

    [MaxLength(100)]
    public string ExternalId { get; set; } = string.Empty;

    [MaxLength(30)]
    public string? DocumentNumber { get; set; }

    public DateTime DocumentDate { get; set; }

    public string Payload { get; set; } = "{}";

    /// <summary>
    /// Son hata
    /// </summary>
    [MaxLength(2000)]
    public string? LastError { get; set; }

    /// <summary>
    /// Kaç kez denendi
    /// </summary>
    public int RetryCount { get; set; }

    /// <summary>
    /// Başarısız olduğu zaman
    /// </summary>
    public DateTime FailedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Manuel olarak çözüldü mü?
    /// </summary>
    public bool IsResolved { get; set; } = false;

    public DateTime? ResolvedAt { get; set; }

    [MaxLength(100)]
    public string? ResolvedBy { get; set; }
}

/// <summary>
/// Kuyruk özeti (dashboard için)
/// </summary>
public class QueueSummary
{
    public int CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;

    public int PendingCount { get; set; }
    public int ProcessingCount { get; set; }
    public int FailedCount { get; set; }
    public int DeadLetterCount { get; set; }
    public int CompletedTodayCount { get; set; }

    public DateTime? OldestPendingAt { get; set; }
    public int OldestPendingMinutes { get; set; }
}
