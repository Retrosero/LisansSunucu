using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LisansSunucu.Api.Models;

public enum ApiKeyStatus
{
    Active = 0,
    Expired = 1,
    Revoked = 2
}

public class ApiKey
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(64)]
    public string Key { get; set; } = string.Empty; // API anahtarı (hash saklanır)

    [Required]
    public int CompanyId { get; set; }

    [ForeignKey(nameof(CompanyId))]
    public virtual Company? Company { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty; // "Üretim Sunucusu", "Test" vb.

    public ApiKeyStatus Status { get; set; } = ApiKeyStatus.Active;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? ExpiryDate { get; set; } // Süreli anahtar için

    public DateTime? LastUsedAt { get; set; }

    [MaxLength(45)]
    public string? LastUsedIp { get; set; }

    public int RequestCount { get; set; } = 0; // Toplam istek sayısı

    [MaxLength(500)]
    public string? Permissions { get; set; } // JSON: "sync:write,logs:read"
}
