using Microsoft.EntityFrameworkCore;
using LisansSunucu.Api.Models;
using LisansSunucu.Api.Models.Mikro;

namespace LisansSunucu.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    // Lisans sunucusu tablolari
    public DbSet<Company> Companies => Set<Company>();
    public DbSet<License> Licenses => Set<License>();
    public DbSet<ApiKey> ApiKeys => Set<ApiKey>();
    public DbSet<ErrorLog> ErrorLogs => Set<ErrorLog>();

    // Mikro senkronizasyon tablolari
    public DbSet<CariHesap> CariHesaplar => Set<CariHesap>();
    public DbSet<CariHesapAdres> CariHesapAdresler => Set<CariHesapAdres>();
    public DbSet<CariHesapHareket> CariHesapHareketler => Set<CariHesapHareket>();
    public DbSet<StokKart> StokKartlar => Set<StokKart>();
    public DbSet<StokHareket> StokHareketler => Set<StokHareket>();
    public DbSet<Siparis> Siparisler => Set<Siparis>();
    public DbSet<SiparisKalem> SiparisKalemleri => Set<SiparisKalem>();
    public DbSet<SyncRecord> SyncRecords => Set<SyncRecord>();

    // Sync Kuyruk tablolari
    public DbSet<SyncQueueItem> SyncQueue => Set<SyncQueueItem>();
    public DbSet<ProcessedQueueItem> ProcessedQueue => Set<ProcessedQueueItem>();
    public DbSet<FailedQueueItem> FailedQueue => Set<FailedQueueItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // ==================== LISANS SUNUCUSU ====================

        // Company
        modelBuilder.Entity<Company>(entity =>
        {
            entity.HasIndex(e => e.Code).IsUnique();
            entity.HasIndex(e => e.Email);
        });

        // License
        modelBuilder.Entity<License>(entity =>
        {
            entity.HasIndex(e => e.LicenseKey).IsUnique();
            entity.HasIndex(e => new { e.CompanyId, e.Status });
            entity.HasOne(l => l.Company)
                  .WithMany(c => c.Licenses)
                  .HasForeignKey(l => l.CompanyId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // ApiKey
        modelBuilder.Entity<ApiKey>(entity =>
        {
            entity.HasIndex(e => e.Key).IsUnique();
            entity.HasIndex(e => new { e.CompanyId, e.Status });
            entity.HasOne(a => a.Company)
                  .WithMany(c => c.ApiKeys)
                  .HasForeignKey(a => a.CompanyId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // ErrorLog
        modelBuilder.Entity<ErrorLog>(entity =>
        {
            entity.HasIndex(e => e.Timestamp);
            entity.HasIndex(e => e.Level);
            entity.HasIndex(e => e.CompanyId);
            entity.HasIndex(e => e.CorrelationId);
            entity.HasIndex(e => new { e.IsResolved, e.Timestamp });
            entity.HasOne(l => l.Company)
                  .WithMany(c => c.ErrorLogs)
                  .HasForeignKey(l => l.CompanyId)
                  .OnDelete(DeleteBehavior.SetNull);
        });

        // ==================== MIKRO SENKRONIZASYON ====================

        // CariHesap
        modelBuilder.Entity<CariHesap>(entity =>
        {
            entity.HasIndex(e => new { e.CompanyId, e.CariKodu }).IsUnique();
            entity.HasIndex(e => e.CariKodu);
            entity.HasOne(c => c.Company)
                  .WithMany()
                  .HasForeignKey(c => c.CompanyId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // CariHesapAdres
        modelBuilder.Entity<CariHesapAdres>(entity =>
        {
            entity.HasIndex(e => new { e.CariHesapId, e.AdresTipi });
            entity.HasOne(a => a.CariHesap)
                  .WithMany(c => c.Adresler)
                  .HasForeignKey(a => a.CariHesapId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // CariHesapHareket
        modelBuilder.Entity<CariHesapHareket>(entity =>
        {
            entity.HasIndex(e => new { e.CompanyId, e.EvrakTipi, e.EvrakNo });
            entity.HasIndex(e => e.EvrakTarihi);
            entity.HasIndex(e => e.CariHesapId);
            entity.HasOne(h => h.CariHesap)
                  .WithMany(c => c.Hareketler)
                  .HasForeignKey(h => h.CariHesapId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // StokKart
        modelBuilder.Entity<StokKart>(entity =>
        {
            entity.HasIndex(e => new { e.CompanyId, e.StokKodu }).IsUnique();
            entity.HasIndex(e => e.StokKodu);
            entity.HasIndex(e => e.Barkod);
            entity.HasOne(s => s.Company)
                  .WithMany()
                  .HasForeignKey(s => s.CompanyId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // StokHareket
        modelBuilder.Entity<StokHareket>(entity =>
        {
            entity.HasIndex(e => new { e.CompanyId, e.EvrakTipi, e.EvrakNo });
            entity.HasIndex(e => e.EvrakTarihi);
            entity.HasIndex(e => e.StokKartId);
            entity.HasOne(h => h.StokKart)
                  .WithMany()
                  .HasForeignKey(h => h.StokKartId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // Siparis
        modelBuilder.Entity<Siparis>(entity =>
        {
            entity.HasIndex(e => new { e.CompanyId, e.EvrakNo });
            entity.HasIndex(e => e.EvrakTarihi);
            entity.HasOne(s => s.Company)
                  .WithMany()
                  .HasForeignKey(s => s.CompanyId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // SiparisKalem
        modelBuilder.Entity<SiparisKalem>(entity =>
        {
            entity.HasIndex(e => e.SiparisId);
            entity.HasOne(k => k.Siparis)
                  .WithMany(s => s.Kalemler)
                  .HasForeignKey(k => k.SiparisId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // SyncRecord
        modelBuilder.Entity<SyncRecord>(entity =>
        {
            entity.HasIndex(e => new { e.CompanyId, e.EntityType, e.ExternalId }).IsUnique();
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.SyncedAt);
            entity.HasOne(r => r.Company)
                  .WithMany()
                  .HasForeignKey(r => r.CompanyId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // ==================== SYNC KUYRUK ====================

        // SyncQueueItem
        modelBuilder.Entity<SyncQueueItem>(entity =>
        {
            entity.HasIndex(e => new { e.CompanyId, e.ExternalId }).IsUnique();
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => new { e.Status, e.Priority, e.QueuedAt }); // Queue processing index
            entity.HasIndex(e => e.DocumentType);
            entity.HasOne(q => q.Company)
                  .WithMany()
                  .HasForeignKey(q => q.CompanyId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // ProcessedQueueItem
        modelBuilder.Entity<ProcessedQueueItem>(entity =>
        {
            entity.HasIndex(e => new { e.CompanyId, e.ProcessedAt });
            entity.HasIndex(e => e.ExternalId);
        });

        // FailedQueueItem
        modelBuilder.Entity<FailedQueueItem>(entity =>
        {
            entity.HasIndex(e => new { e.CompanyId, e.IsResolved });
            entity.HasIndex(e => e.ExternalId);
        });
    }
}
