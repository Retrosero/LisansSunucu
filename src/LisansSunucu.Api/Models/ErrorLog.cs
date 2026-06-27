using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LisansSunucu.Api.Models;

public enum AppLogLevel
{
    Debug = 0,
    Info = 1,
    Warning = 2,
    Error = 3,
    Critical = 4
}

public class ErrorLog
{
    [Key]
    public int Id { get; set; }

    public int? CompanyId { get; set; }

    [ForeignKey(nameof(CompanyId))]
    public virtual Company? Company { get; set; }

    [Required]
    [MaxLength(50)]
    public string Source { get; set; } = string.Empty; // "SyncAdapter", "Worker", "Api"

    public AppLogLevel Level { get; set; } = AppLogLevel.Error;

    [Required]
    [MaxLength(500)]
    public string Message { get; set; } = string.Empty;

    [MaxLength(4000)]
    public string? Details { get; set; } // Stack trace, full error vb.

    [MaxLength(100)]
    public string? MachineName { get; set; }

    [MaxLength(100)]
    public string? AppVersion { get; set; }

    [MaxLength(100)]
    public string? CorrelationId { get; set; } // Log gruplama için

    [MaxLength(50)]
    public string? EventType { get; set; } // "SyncFailed", "AuthError", "DbError" vb.

    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    public bool IsResolved { get; set; } = false;

    public DateTime? ResolvedAt { get; set; }

    [MaxLength(100)]
    public string? ResolvedBy { get; set; }
}
