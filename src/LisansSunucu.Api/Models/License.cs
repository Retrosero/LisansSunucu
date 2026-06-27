using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LisansSunucu.Api.Models;

public enum LicenseType
{
    Trial = 0,
    Standard = 1,
    Premium = 2,
    Enterprise = 3
}

public enum LicenseStatus
{
    Pending = 0,
    Active = 1,
    Expired = 2,
    Revoked = 3
}

public class License
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string LicenseKey { get; set; } = string.Empty; // RSA imzalı token

    [Required]
    public int CompanyId { get; set; }

    [ForeignKey(nameof(CompanyId))]
    public virtual Company? Company { get; set; }

    public LicenseType Type { get; set; } = LicenseType.Trial;

    public LicenseStatus Status { get; set; } = LicenseStatus.Pending;

    public DateTime StartDate { get; set; }

    public DateTime ExpiryDate { get; set; }

    [MaxLength(50)]
    public string? MachineFingerprint { get; set; } // Makine parmak izi

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? ActivatedAt { get; set; }

    [MaxLength(500)]
    public string? Notes { get; set; }

    // Lisans özellikleri (JSON olarak saklanabilir)
    public int MaxUsers { get; set; } = 1;
    public int MaxDevices { get; set; } = 1;
    public bool EnableOfflineMode { get; set; } = true;
    public bool EnableSync { get; set; } = true;
}
