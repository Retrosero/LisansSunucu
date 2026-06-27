using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using LisansSunucu.Api.Data;
using LisansSunucu.Api.Models.Mikro;

namespace LisansSunucu.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MikroController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ILogger<MikroController> _logger;

    public MikroController(AppDbContext context, ILogger<MikroController> logger)
    {
        _context = context;
        _logger = logger;
    }

    #region Cari Hesaplar

    /// <summary>
    /// Tüm cari hesapları getir
    /// </summary>
    [HttpGet("cari")]
    public async Task<ActionResult<IEnumerable<CariHesap>>> GetCariHesaplar(
        [FromQuery] int? companyId = null,
        [FromQuery] string? cariKodu = null,
        [FromQuery] string? search = null)
    {
        var query = _context.CariHesaplar
            .Include(c => c.Adresler)
            .AsQueryable();

        if (companyId.HasValue)
            query = query.Where(c => c.CompanyId == companyId.Value);

        if (!string.IsNullOrEmpty(cariKodu))
            query = query.Where(c => c.CariKodu == cariKodu);

        if (!string.IsNullOrEmpty(search))
            query = query.Where(c => c.CariKodu.Contains(search) || 
                                    (c.CariAdi != null && c.CariAdi.Contains(search)));

        return Ok(await query.OrderBy(c => c.CariKodu).ToListAsync());
    }

    /// <summary>
    /// Cari hesap detayı getir
    /// </summary>
    [HttpGet("cari/{id}")]
    public async Task<ActionResult<CariHesap>> GetCariHesap(int id)
    {
        var cari = await _context.CariHesaplar
            .Include(c => c.Adresler)
            .Include(c => c.Hareketler.OrderByDescending(h => h.EvrakTarihi).Take(50))
            .FirstOrDefaultAsync(c => c.Id == id);

        if (cari == null)
            return NotFound();

        return Ok(cari);
    }

    /// <summary>
    /// Cari hesap oluştur veya güncelle (Upsert)
    /// </summary>
    [HttpPost("cari/upsert")]
    public async Task<ActionResult<CariHesap>> UpsertCariHesap([FromBody] CariHesapUpsertDto dto)
    {
        var cari = await _context.CariHesaplar
            .FirstOrDefaultAsync(c => c.CompanyId == dto.CompanyId && c.CariKodu == dto.CariKodu);

        if (cari == null)
        {
            // Yeni ekle
            cari = new CariHesap
            {
                CompanyId = dto.CompanyId,
                CariKodu = dto.CariKodu,
                CariAdi = dto.CariAdi,
                CariTipi = dto.CariTipi,
                CariGrupKodu = dto.CariGrupKodu,
                VergiDairesi = dto.VergiDairesi,
                VergiNumarasi = dto.VergiNumarasi,
                TcKimlikNo = dto.TcKimlikNo,
                YetkiKodu = dto.YetkiKodu,
                RiskLimiti = dto.RiskLimiti,
                Bakiye = dto.Bakiye,
                Durumu = dto.Durumu,
                SonHareketTarihi = dto.SonHareketTarihi,
                MikroRecno = dto.MikroRecno,
                LastSyncAt = DateTime.UtcNow
            };
            _context.CariHesaplar.Add(cari);
        }
        else
        {
            // Güncelle
            cari.CariAdi = dto.CariAdi ?? cari.CariAdi;
            cari.CariTipi = dto.CariTipi ?? cari.CariTipi;
            cari.CariGrupKodu = dto.CariGrupKodu ?? cari.CariGrupKodu;
            cari.VergiDairesi = dto.VergiDairesi ?? cari.VergiDairesi;
            cari.VergiNumarasi = dto.VergiNumarasi ?? cari.VergiNumarasi;
            cari.TcKimlikNo = dto.TcKimlikNo ?? cari.TcKimlikNo;
            cari.RiskLimiti = dto.RiskLimiti ?? cari.RiskLimiti;
            cari.Bakiye = dto.Bakiye ?? cari.Bakiye;
            cari.Durumu = dto.Durumu ?? cari.Durumu;
            cari.SonHareketTarihi = dto.SonHareketTarihi ?? cari.SonHareketTarihi;
            cari.LastSyncAt = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync();

        // Sync record ekle
        await AddSyncRecord(dto.CompanyId, "CariHesap", dto.CariKodu, cari.Id, "upsert");

        return Ok(cari);
    }

    /// <summary>
    /// Birden fazla cari hesap upsert
    /// </summary>
    [HttpPost("cari/bulk-upsert")]
    public async Task<ActionResult<SyncResponse>> BulkUpsertCariHesaplar([FromBody] List<CariHesapUpsertDto> items)
    {
        var response = new SyncResponse { Success = true };

        foreach (var dto in items)
        {
            try
            {
                await UpsertCariHesap(dto);
                response.ProcessedCount++;
            }
            catch (Exception ex)
            {
                response.FailedCount++;
                response.Errors.Add(new SyncError
                {
                    ExternalId = dto.CariKodu,
                    ErrorMessage = ex.Message
                });
            }
        }

        response.Success = response.FailedCount == 0;
        return Ok(response);
    }

    #endregion

    #region Stok Kartlar

    /// <summary>
    /// Tüm stok kartlarını getir
    /// </summary>
    [HttpGet("stok")]
    public async Task<ActionResult<IEnumerable<StokKart>>> GetStokKartlar(
        [FromQuery] int? companyId = null,
        [FromQuery] string? stokKodu = null,
        [FromQuery] string? search = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 100)
    {
        var query = _context.StokKartlar.AsQueryable();

        if (companyId.HasValue)
            query = query.Where(s => s.CompanyId == companyId.Value);

        if (!string.IsNullOrEmpty(stokKodu))
            query = query.Where(s => s.StokKodu == stokKodu);

        if (!string.IsNullOrEmpty(search))
            query = query.Where(s => s.StokKodu.Contains(search) || 
                                    (s.StokAdi != null && s.StokAdi.Contains(search)));

        return Ok(await query
            .OrderBy(s => s.StokKodu)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync());
    }

    /// <summary>
    /// Stok kartı detayı getir
    /// </summary>
    [HttpGet("stok/{id}")]
    public async Task<ActionResult<StokKart>> GetStokKart(int id)
    {
        var stok = await _context.StokKartlar.FindAsync(id);
        if (stok == null)
            return NotFound();

        return Ok(stok);
    }

    /// <summary>
    /// Stok kartı upsert
    /// </summary>
    [HttpPost("stok/upsert")]
    public async Task<ActionResult<StokKart>> UpsertStokKart([FromBody] StokKartUpsertDto dto)
    {
        var stok = await _context.StokKartlar
            .FirstOrDefaultAsync(s => s.CompanyId == dto.CompanyId && s.StokKodu == dto.StokKodu);

        if (stok == null)
        {
            stok = new StokKart
            {
                CompanyId = dto.CompanyId,
                StokKodu = dto.StokKodu,
                StokAdi = dto.StokAdi,
                Birim = dto.Birim,
                StokGrupKodu = dto.StokGrupKodu,
                StokAltGrupKodu = dto.StokAltGrupKodu,
                MarkaKodu = dto.MarkaKodu,
                ModelKodu = dto.ModelKodu,
                Barkod = dto.Barkod,
                AlisFiyati1 = dto.AlisFiyati1,
                AlisFiyati2 = dto.AlisFiyati2,
                AlisFiyati3 = dto.AlisFiyati3,
                SatisFiyati1 = dto.SatisFiyati1,
                SatisFiyati2 = dto.SatisFiyati2,
                SatisFiyati3 = dto.SatisFiyati3,
                StokMiktari = dto.StokMiktari,
                RezerveMiktari = dto.RezerveMiktari,
                SatilabilirMiktari = dto.SatilabilirMiktari,
                Durumu = dto.Durumu,
                KdvOrani = dto.KdvOrani,
                GtipKodu = dto.GtipKodu,
                Aciklama = dto.Aciklama,
                MikroRecno = dto.MikroRecno,
                LastSyncAt = DateTime.UtcNow
            };
            _context.StokKartlar.Add(stok);
        }
        else
        {
            stok.StokAdi = dto.StokAdi ?? stok.StokAdi;
            stok.Birim = dto.Birim ?? stok.Birim;
            stok.AlisFiyati1 = dto.AlisFiyati1 ?? stok.AlisFiyati1;
            stok.SatisFiyati1 = dto.SatisFiyati1 ?? stok.SatisFiyati1;
            stok.StokMiktari = dto.StokMiktari ?? stok.StokMiktari;
            stok.Durumu = dto.Durumu ?? stok.Durumu;
            stok.LastSyncAt = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync();
        await AddSyncRecord(dto.CompanyId, "StokKart", dto.StokKodu, stok.Id, "upsert");

        return Ok(stok);
    }

    #endregion

    #region Siparisler

    /// <summary>
    /// Tüm siparişleri getir
    /// </summary>
    [HttpGet("siparis")]
    public async Task<ActionResult<IEnumerable<Siparis>>> GetSiparisler(
        [FromQuery] int? companyId = null,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] int? durumu = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        var query = _context.Siparisler
            .Include(s => s.Kalemler)
            .AsQueryable();

        if (companyId.HasValue)
            query = query.Where(s => s.CompanyId == companyId.Value);

        if (fromDate.HasValue)
            query = query.Where(s => s.EvrakTarihi >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(s => s.EvrakTarihi <= toDate.Value);

        if (durumu.HasValue)
            query = query.Where(s => s.Durumu == durumu.Value);

        return Ok(await query
            .OrderByDescending(s => s.EvrakTarihi)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync());
    }

    /// <summary>
    /// Sipariş upsert
    /// </summary>
    [HttpPost("siparis/upsert")]
    public async Task<ActionResult<Siparis>> UpsertSiparis([FromBody] SiparisUpsertDto dto)
    {
        var siparis = await _context.Siparisler
            .Include(s => s.Kalemler)
            .FirstOrDefaultAsync(s => s.CompanyId == dto.CompanyId && s.EvrakNo == dto.EvrakNo);

        if (siparis == null)
        {
            siparis = new Siparis
            {
                CompanyId = dto.CompanyId,
                CariKodu = dto.CariKodu,
                SiparisTipi = dto.SiparisTipi,
                SiparisCinsi = dto.SiparisCinsi,
                EvrakNo = dto.EvrakNo,
                EvrakSeri = dto.EvrakSeri,
                EvrakSira = dto.EvrakSira,
                EvrakTarihi = dto.EvrakTarihi,
                AraToplam = dto.AraToplam,
                IskontoOrani = dto.IskontoOrani,
                IskontoTutari = dto.IskontoTutari,
                KdvTutari = dto.KdvTutari,
                GenelToplam = dto.GenelToplam,
                Durumu = dto.Durumu,
                Aciklama = dto.Aciklama,
                MikroRecno = dto.MikroRecno,
                LastSyncAt = DateTime.UtcNow
            };
            _context.Siparisler.Add(siparis);
        }
        else
        {
            siparis.CariKodu = dto.CariKodu;
            siparis.Durumu = dto.Durumu;
            siparis.GenelToplam = dto.GenelToplam;
            siparis.LastSyncAt = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync();
        await AddSyncRecord(dto.CompanyId, "Siparis", dto.EvrakNo ?? siparis.Id.ToString(), siparis.Id, "upsert");

        return Ok(siparis);
    }

    #endregion

    #region Cari Hareketler

    /// <summary>
    /// Cari hareketleri getir
    /// </summary>
    [HttpGet("hareket/cari")]
    public async Task<ActionResult<IEnumerable<CariHesapHareket>>> GetCariHareketler(
        [FromQuery] int? companyId = null,
        [FromQuery] int? cariHesapId = null,
        [FromQuery] int? evrakTipi = null,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null)
    {
        var query = _context.CariHesapHareketler
            .Include(h => h.CariHesap)
            .AsQueryable();

        if (companyId.HasValue)
            query = query.Where(h => h.CompanyId == companyId.Value);

        if (cariHesapId.HasValue)
            query = query.Where(h => h.CariHesapId == cariHesapId.Value);

        if (evrakTipi.HasValue)
            query = query.Where(h => h.EvrakTipi == evrakTipi.Value);

        if (fromDate.HasValue)
            query = query.Where(h => h.EvrakTarihi >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(h => h.EvrakTarihi <= toDate.Value);

        return Ok(await query
            .OrderByDescending(h => h.EvrakTarihi)
            .Take(500)
            .ToListAsync());
    }

    /// <summary>
    /// Cari hareket upsert
    /// </summary>
    [HttpPost("hareket/cari/upsert")]
    public async Task<ActionResult<CariHesapHareket>> UpsertCariHareket([FromBody] CariHareketUpsertDto dto)
    {
        var cari = await _context.CariHesaplar
            .FirstOrDefaultAsync(c => c.CompanyId == dto.CompanyId && c.CariKodu == dto.CariKodu);

        if (cari == null)
            return BadRequest(new { message = "Cari hesap bulunamadı", cariKodu = dto.CariKodu });

        var hareket = await _context.CariHesapHareketler
            .FirstOrDefaultAsync(h => h.CompanyId == dto.CompanyId && 
                                     h.EvrakNo == dto.EvrakNo && 
                                     h.EvrakTipi == dto.EvrakTipi);

        if (hareket == null)
        {
            hareket = new CariHesapHareket
            {
                CariHesapId = cari.Id,
                CompanyId = dto.CompanyId,
                EvrakTipi = dto.EvrakTipi,
                EvrakNo = dto.EvrakNo,
                EvrakSeri = dto.EvrakSeri,
                EvrakSira = dto.EvrakSira,
                EvrakTarihi = dto.EvrakTarihi,
                VadeTarihi = dto.VadeTarihi,
                Borc = dto.Borc,
                Alacak = dto.Alacak,
                Bakiye = dto.Bakiye,
                Aciklama = dto.Aciklama,
                IskontoOrani = dto.IskontoOrani,
                IskontoTutari = dto.IskontoTutari,
                KdvOrani = dto.KdvOrani,
                KdvTutari = dto.KdvTutari,
                GenelToplam = dto.GenelToplam,
                StokKodu = dto.StokKodu,
                StokAdi = dto.StokAdi,
                Miktar = dto.Miktar,
                BirimFiyat = dto.BirimFiyat,
                KasaKodu = dto.KasaKodu,
                BankaHesapNo = dto.BankaHesapNo,
                CekSenetNo = dto.CekSenetNo,
                MikroRecno = dto.MikroRecno,
                MikroEvrakRecno = dto.MikroEvrakRecno,
                LastSyncAt = DateTime.UtcNow
            };
            _context.CariHesapHareketler.Add(hareket);
        }
        else
        {
            hareket.Borc = dto.Borc;
            hareket.Alacak = dto.Alacak;
            hareket.Bakiye = dto.Bakiye ?? 0;
            hareket.LastSyncAt = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync();
        await AddSyncRecord(dto.CompanyId, "CariHareket", dto.EvrakNo ?? hareket.Id.ToString(), hareket.Id, "upsert");

        return Ok(hareket);
    }

    #endregion

    #region Stok Hareketler

    /// <summary>
    /// Stok hareketleri getir
    /// </summary>
    [HttpGet("hareket/stok")]
    public async Task<ActionResult<IEnumerable<StokHareket>>> GetStokHareketler(
        [FromQuery] int? companyId = null,
        [FromQuery] int? stokKartId = null,
        [FromQuery] int? evrakTipi = null,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null)
    {
        var query = _context.StokHareketler
            .Include(h => h.StokKart)
            .AsQueryable();

        if (companyId.HasValue)
            query = query.Where(h => h.CompanyId == companyId.Value);

        if (stokKartId.HasValue)
            query = query.Where(h => h.StokKartId == stokKartId.Value);

        if (evrakTipi.HasValue)
            query = query.Where(h => h.EvrakTipi == evrakTipi.Value);

        if (fromDate.HasValue)
            query = query.Where(h => h.EvrakTarihi >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(h => h.EvrakTarihi <= toDate.Value);

        return Ok(await query
            .OrderByDescending(h => h.EvrakTarihi)
            .Take(500)
            .ToListAsync());
    }

    /// <summary>
    /// Stok hareket upsert
    /// </summary>
    [HttpPost("hareket/stok/upsert")]
    public async Task<ActionResult<StokHareket>> UpsertStokHareket([FromBody] StokHareketUpsertDto dto)
    {
        var stok = await _context.StokKartlar
            .FirstOrDefaultAsync(s => s.CompanyId == dto.CompanyId && s.StokKodu == dto.StokKodu);

        if (stok == null)
            return BadRequest(new { message = "Stok kartı bulunamadı", stokKodu = dto.StokKodu });

        var hareket = await _context.StokHareketler
            .FirstOrDefaultAsync(h => h.CompanyId == dto.CompanyId && 
                                     h.EvrakNo == dto.EvrakNo && 
                                     h.EvrakTipi == dto.EvrakTipi &&
                                     h.StokKartId == stok.Id);

        if (hareket == null)
        {
            hareket = new StokHareket
            {
                StokKartId = stok.Id,
                CompanyId = dto.CompanyId,
                EvrakTipi = dto.EvrakTipi,
                EvrakNo = dto.EvrakNo,
                EvrakSeri = dto.EvrakSeri,
                EvrakSira = dto.EvrakSira,
                EvrakTarihi = dto.EvrakTarihi,
                GirisCikis = dto.GirisCikis,
                Miktar = dto.Miktar,
                Birim = dto.Birim,
                BirimFiyat = dto.BirimFiyat,
                Tutar = dto.Tutar,
                GirisDepoNo = dto.GirisDepoNo,
                CikisDepoNo = dto.CikisDepoNo,
                NakliyeDepoNo = dto.NakliyeDepoNo,
                CariKodu = dto.CariKodu,
                MikroRecno = dto.MikroRecno,
                LastSyncAt = DateTime.UtcNow
            };
            _context.StokHareketler.Add(hareket);
        }
        else
        {
            hareket.Miktar = dto.Miktar;
            hareket.Tutar = dto.Tutar;
            hareket.LastSyncAt = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync();
        await AddSyncRecord(dto.CompanyId, "StokHareket", dto.EvrakNo ?? hareket.Id.ToString(), hareket.Id, "upsert");

        return Ok(hareket);
    }

    #endregion

    #region Senkronizasyon Durumu

    /// <summary>
    /// Tüm firmaların senkronizasyon durumunu getir
    /// </summary>
    [HttpGet("sync/status")]
    public async Task<ActionResult<IEnumerable<SyncSummary>>> GetSyncStatus()
    {
        var summaries = await _context.Companies
            .Where(c => c.IsActive)
            .Select(c => new SyncSummary
            {
                CompanyId = c.Id,
                CompanyName = c.Name,
                TotalCariCount = _context.CariHesaplar.Count(ch => ch.CompanyId == c.Id),
                TotalStokCount = _context.StokKartlar.Count(s => s.CompanyId == c.Id),
                TotalSiparisCount = _context.Siparisler.Count(s => s.CompanyId == c.Id),
                TotalHareketCount = _context.CariHesapHareketler.Count(h => h.CompanyId == c.Id) +
                                    _context.StokHareketler.Count(h => h.CompanyId == c.Id),
                LastSyncAt = _context.SyncRecords
                    .Where(r => r.CompanyId == c.Id)
                    .Max(r => (DateTime?)r.SyncedAt),
                PendingCount = _context.SyncRecords.Count(r => r.CompanyId == c.Id && r.Status == SyncStatus.Pending),
                FailedCount = _context.SyncRecords.Count(r => r.CompanyId == c.Id && r.Status == SyncStatus.Failed)
            })
            .ToListAsync();

        return Ok(summaries);
    }

    /// <summary>
    /// Belirli bir firmanın son senkronizasyon kayıtlarını getir
    /// </summary>
    [HttpGet("sync/records")]
    public async Task<ActionResult<IEnumerable<SyncRecord>>> GetSyncRecords(
        [FromQuery] int companyId,
        [FromQuery] string? entityType = null,
        [FromQuery] SyncStatus? status = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        var query = _context.SyncRecords
            .Where(r => r.CompanyId == companyId)
            .AsQueryable();

        if (!string.IsNullOrEmpty(entityType))
            query = query.Where(r => r.EntityType == entityType);

        if (status.HasValue)
            query = query.Where(r => r.Status == status.Value);

        return Ok(await query
            .OrderByDescending(r => r.SyncedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync());
    }

    #endregion

    #region Yardımcı Metodlar

    private async Task AddSyncRecord(int companyId, string entityType, string externalId, int localId, string operation)
    {
        var record = await _context.SyncRecords
            .FirstOrDefaultAsync(r => r.CompanyId == companyId && 
                                     r.EntityType == entityType && 
                                     r.ExternalId == externalId);

        if (record == null)
        {
            record = new SyncRecord
            {
                CompanyId = companyId,
                EntityType = entityType,
                ExternalId = externalId,
                LocalId = localId,
                Status = SyncStatus.Synced,
                LastOperation = operation,
                SyncedAt = DateTime.UtcNow
            };
            _context.SyncRecords.Add(record);
        }
        else
        {
            record.LocalId = localId;
            record.Status = SyncStatus.Synced;
            record.LastOperation = operation;
            record.SyncedAt = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync();
    }

    #endregion
}

// DTOs
public class CariHesapUpsertDto
{
    public int CompanyId { get; set; }
    public string CariKodu { get; set; } = string.Empty;
    public string? CariAdi { get; set; }
    public string? CariTipi { get; set; }
    public string? CariGrupKodu { get; set; }
    public string? VergiDairesi { get; set; }
    public string? VergiNumarasi { get; set; }
    public string? TcKimlikNo { get; set; }
    public string? YetkiKodu { get; set; }
    public decimal? RiskLimiti { get; set; }
    public decimal? Bakiye { get; set; }
    public string? Durumu { get; set; }
    public DateTime? SonHareketTarihi { get; set; }
    public string? MikroRecno { get; set; }
}

public class StokKartUpsertDto
{
    public int CompanyId { get; set; }
    public string StokKodu { get; set; } = string.Empty;
    public string? StokAdi { get; set; }
    public string? Birim { get; set; }
    public string? StokGrupKodu { get; set; }
    public string? StokAltGrupKodu { get; set; }
    public string? MarkaKodu { get; set; }
    public string? ModelKodu { get; set; }
    public string? Barkod { get; set; }
    public decimal? AlisFiyati1 { get; set; }
    public decimal? AlisFiyati2 { get; set; }
    public decimal? AlisFiyati3 { get; set; }
    public decimal? SatisFiyati1 { get; set; }
    public decimal? SatisFiyati2 { get; set; }
    public decimal? SatisFiyati3 { get; set; }
    public decimal? StokMiktari { get; set; }
    public decimal? RezerveMiktari { get; set; }
    public decimal? SatilabilirMiktari { get; set; }
    public string? Durumu { get; set; }
    public decimal? KdvOrani { get; set; }
    public string? GtipKodu { get; set; }
    public string? Aciklama { get; set; }
    public string? MikroRecno { get; set; }
}

public class SiparisUpsertDto
{
    public int CompanyId { get; set; }
    public string CariKodu { get; set; } = string.Empty;
    public int SiparisTipi { get; set; }
    public int SiparisCinsi { get; set; }
    public string? EvrakNo { get; set; }
    public string? EvrakSeri { get; set; }
    public int? EvrakSira { get; set; }
    public DateTime? EvrakTarihi { get; set; }
    public decimal? AraToplam { get; set; }
    public decimal? IskontoOrani { get; set; }
    public decimal? IskontoTutari { get; set; }
    public decimal? KdvTutari { get; set; }
    public decimal? GenelToplam { get; set; }
    public int Durumu { get; set; }
    public string? Aciklama { get; set; }
    public string? MikroRecno { get; set; }
}

public class CariHareketUpsertDto
{
    public int CompanyId { get; set; }
    public string CariKodu { get; set; } = string.Empty;
    public int EvrakTipi { get; set; }
    public string? EvrakNo { get; set; }
    public string? EvrakSeri { get; set; }
    public int? EvrakSira { get; set; }
    public DateTime? EvrakTarihi { get; set; }
    public DateTime? VadeTarihi { get; set; }
    public decimal Borc { get; set; }
    public decimal Alacak { get; set; }
    public decimal? Bakiye { get; set; }
    public string? Aciklama { get; set; }
    public decimal? IskontoOrani { get; set; }
    public decimal? IskontoTutari { get; set; }
    public decimal? KdvOrani { get; set; }
    public decimal? KdvTutari { get; set; }
    public decimal? GenelToplam { get; set; }
    public string? StokKodu { get; set; }
    public string? StokAdi { get; set; }
    public decimal? Miktar { get; set; }
    public decimal? BirimFiyat { get; set; }
    public string? KasaKodu { get; set; }
    public string? BankaHesapNo { get; set; }
    public string? CekSenetNo { get; set; }
    public string? MikroRecno { get; set; }
    public string? MikroEvrakRecno { get; set; }
}

public class StokHareketUpsertDto
{
    public int CompanyId { get; set; }
    public string StokKodu { get; set; } = string.Empty;
    public int EvrakTipi { get; set; }
    public string? EvrakNo { get; set; }
    public string? EvrakSeri { get; set; }
    public int? EvrakSira { get; set; }
    public DateTime? EvrakTarihi { get; set; }
    public int GirisCikis { get; set; }
    public decimal Miktar { get; set; }
    public string? Birim { get; set; }
    public decimal? BirimFiyat { get; set; }
    public decimal? Tutar { get; set; }
    public string? GirisDepoNo { get; set; }
    public string? CikisDepoNo { get; set; }
    public string? NakliyeDepoNo { get; set; }
    public string? CariKodu { get; set; }
    public string? MikroRecno { get; set; }
}
