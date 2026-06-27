using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LisansSunucu.Api.Models.Mikro;

/// <summary>
/// Cari hesaplar (müşteriler/tedarikçiler)
/// Mikro: CARI_HESAPLAR
/// </summary>
public class CariHesap
{
    [Key]
    public int Id { get; set; }

    [Required]
    public int CompanyId { get; set; } // Lisans sunucusu şirket ID

    [ForeignKey(nameof(CompanyId))]
    public virtual Company? Company { get; set; }

    // Mikro referans
    [Required]
    [MaxLength(20)]
    public string CariKodu { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? CariAdi { get; set; }

    [MaxLength(20)]
    public string? CariTipi { get; set; } // SAHIS, SIRKET

    [MaxLength(20)]
    public string? CariGrupKodu { get; set; }

    [MaxLength(20)]
    public string? VergiDairesi { get; set; }

    [MaxLength(20)]
    public string? VergiNumarasi { get; set; }

    [MaxLength(20)]
    public string? TcKimlikNo { get; set; }

    [MaxLength(20)]
    public string? YetkiKodu { get; set; }

    public decimal? RiskLimiti { get; set; }

    public decimal? Bakiye { get; set; }

    [MaxLength(1)]
    public string? Durumu { get; set; } // A, P (Aktif, Pasif)

    public DateTime? SonHareketTarihi { get; set; }

    public DateTime? OlusturmaTarihi { get; set; }

    public DateTime? GuncellemeTarihi { get; set; }

    // Senkronizasyon bilgileri
    public DateTime LastSyncAt { get; set; } = DateTime.UtcNow;
    public string? MikroRecno { get; set; } // Mikro'daki orijinal RECno

    // Navigation
    public virtual ICollection<CariHesapAdres> Adresler { get; set; } = new List<CariHesapAdres>();
    public virtual ICollection<CariHesapHareket> Hareketler { get; set; } = new List<CariHesapHareket>();
}

/// <summary>
/// Cari hesap adresleri
/// Mikro: CARI_HESAP_ADRESLERI
/// </summary>
public class CariHesapAdres
{
    [Key]
    public int Id { get; set; }

    [Required]
    public int CariHesapId { get; set; }

    [ForeignKey(nameof(CariHesapId))]
    public virtual CariHesap? CariHesap { get; set; }

    [Required]
    public int CompanyId { get; set; }

    [MaxLength(10)]
    public string? AdresTipi { get; set; } // ADRES, TESLIMAT, FATURA

    [MaxLength(200)]
    public string? AdresSatiri1 { get; set; }

    [MaxLength(200)]
    public string? AdresSatiri2 { get; set; }

    [MaxLength(50)]
    public string? Ilce { get; set; }

    [MaxLength(50)]
    public string? Il { get; set; }

    [MaxLength(20)]
    public string? PostaKodu { get; set; }

    [MaxLength(50)]
    public string? Ulke { get; set; }

    [MaxLength(20)]
    public string? Telefon1 { get; set; }

    [MaxLength(20)]
    public string? Telefon2 { get; set; }

    [MaxLength(20)]
    public string? Faks { get; set; }

    [MaxLength(100)]
    public string? Eposta { get; set; }

    [MaxLength(100)]
    public string? WebAdresi { get; set; }

    public DateTime LastSyncAt { get; set; } = DateTime.UtcNow;
    public string? MikroRecno { get; set; }
}

/// <summary>
/// Cari hesap hareketleri (faturalar, tahsilatlar, tediyeler)
/// Mikro: CARI_HESAP_HAREKETLERI
/// </summary>
public class CariHesapHareket
{
    [Key]
    public int Id { get; set; }

    [Required]
    public int CariHesapId { get; set; }

    [ForeignKey(nameof(CariHesapId))]
    public virtual CariHesap? CariHesap { get; set; }

    [Required]
    public int CompanyId { get; set; }

    // Evrak bilgileri
    [Required]
    public int EvrakTipi { get; set; } // 0=AlisFatura, 1=Tahsilat, 68=SatisFatura, 69=Tediye

    [MaxLength(30)]
    public string? EvrakNo { get; set; }

    [MaxLength(5)]
    public string? EvrakSeri { get; set; }

    public int? EvrakSira { get; set; }

    public DateTime? EvrakTarihi { get; set; }

    public DateTime? VadeTarihi { get; set; }

    // Tutar bilgileri
    public decimal Borc { get; set; }
    public decimal Alacak { get; set; }
    public decimal? Bakiye { get; set; }

    // Ek bilgiler
    [MaxLength(100)]
    public string? Aciklama { get; set; }

    public decimal? IskontoOrani { get; set; }
    public decimal? IskontoTutari { get; set; }

    public decimal? KdvOrani { get; set; }
    public decimal? KdvTutari { get; set; }
    public decimal? GenelToplam { get; set; }

    [MaxLength(20)]
    public string? StokKodu { get; set; } // Fatura kalemi

    [MaxLength(100)]
    public string? StokAdi { get; set; }

    public decimal? Miktar { get; set; }
    public decimal? BirimFiyat { get; set; }

    // Kasa/Banka bilgileri (tahsilat/tediye için)
    [MaxLength(20)]
    public string? KasaKodu { get; set; }

    [MaxLength(20)]
    public string? BankaHesapNo { get; set; }

    [MaxLength(20)]
    public string? CekSenetNo { get; set; }

    // Senkronizasyon
    public DateTime LastSyncAt { get; set; } = DateTime.UtcNow;
    public string? MikroRecno { get; set; }
    public string? MikroEvrakRecno { get; set; }
}

/// <summary>
/// Stok kartları (ürünler)
/// Mikro: STOK_KARTLARI
/// </summary>
public class StokKart
{
    [Key]
    public int Id { get; set; }

    [Required]
    public int CompanyId { get; set; }

    [ForeignKey(nameof(CompanyId))]
    public virtual Company? Company { get; set; }

    [Required]
    [MaxLength(20)]
    public string StokKodu { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? StokAdi { get; set; }

    [MaxLength(50)]
    public string? Birim { get; set; }

    [MaxLength(20)]
    public string? StokGrupKodu { get; set; }

    [MaxLength(20)]
    public string? StokAltGrupKodu { get; set; }

    [MaxLength(20)]
    public string? MarkaKodu { get; set; }

    [MaxLength(20)]
    public string? ModelKodu { get; set; }

    [MaxLength(20)]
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

    [MaxLength(1)]
    public string? Durumu { get; set; } // A, P

    public decimal? KdvOrani { get; set; }

    [MaxLength(20)]
    public string? GtipKodu { get; set; } // GTIP

    [MaxLength(100)]
    public string? Aciklama { get; set; }

    // Senkronizasyon
    public DateTime LastSyncAt { get; set; } = DateTime.UtcNow;
    public string? MikroRecno { get; set; }
}

/// <summary>
/// Stok hareketleri (irsaliyeler, faturalar)
/// Mikro: STOK_HAREKETLERI
/// </summary>
public class StokHareket
{
    [Key]
    public int Id { get; set; }

    [Required]
    public int StokKartId { get; set; }

    [ForeignKey(nameof(StokKartId))]
    public virtual StokKart? StokKart { get; set; }

    [Required]
    public int CompanyId { get; set; }

    // Evrak bilgileri
    public int EvrakTipi { get; set; } // 1=CikisIrsaliyesi, 3=SatisFaturasi, 6=AlisFaturasi, 17=GirisIrsaliyesi

    [MaxLength(30)]
    public string? EvrakNo { get; set; }

    [MaxLength(5)]
    public string? EvrakSeri { get; set; }

    public int? EvrakSira { get; set; }

    public DateTime? EvrakTarihi { get; set; }

    // Hareket bilgileri
    public int GirisCikis { get; set; } // 0=Giris, 1=Cikis, 2=Transfer

    public decimal Miktar { get; set; }

    [MaxLength(20)]
    public string? Birim { get; set; }

    public decimal? BirimFiyat { get; set; }
    public decimal? Tutar { get; set; }

    // Depo bilgileri
    [MaxLength(20)]
    public string? GirisDepoNo { get; set; }

    [MaxLength(20)]
    public string? CikisDepoNo { get; set; }

    [MaxLength(20)]
    public string? NakliyeDepoNo { get; set; }

    // Cari bilgileri (opsiyonel)
    [MaxLength(20)]
    public string? CariKodu { get; set; }

    // Senkronizasyon
    public DateTime LastSyncAt { get; set; } = DateTime.UtcNow;
    public string? MikroRecno { get; set; }
}

/// <summary>
/// Siparişler
/// Mikro: SIPARISLER
/// </summary>
public class Siparis
{
    [Key]
    public int Id { get; set; }

    [Required]
    public int CompanyId { get; set; }

    [ForeignKey(nameof(CompanyId))]
    public virtual Company? Company { get; set; }

    // Cari bilgileri
    [Required]
    [MaxLength(20)]
    public string CariKodu { get; set; } = string.Empty;

    // Evrak bilgileri
    public int SiparisTipi { get; set; } // 0=Satis, 1=Alis
    public int SiparisCinsi { get; set; } // 0=Toptan, 1=Perakende, 2=Proforma

    [MaxLength(30)]
    public string? EvrakNo { get; set; }

    [MaxLength(5)]
    public string? EvrakSeri { get; set; }

    public int? EvrakSira { get; set; }

    public DateTime? EvrakTarihi { get; set; }

    // Tutarlar
    public decimal? AraToplam { get; set; }
    public decimal? IskontoOrani { get; set; }
    public decimal? IskontoTutari { get; set; }
    public decimal? KdvTutari { get; set; }
    public decimal? GenelToplam { get; set; }

    // Durum
    public int Durumu { get; set; } // 0=Bekliyor, 1=KismenTeslim, 2=Tamamlandi, 3=Iptal

    [MaxLength(100)]
    public string? Aciklama { get; set; }

    // Senkronizasyon
    public DateTime LastSyncAt { get; set; } = DateTime.UtcNow;
    public string? MikroRecno { get; set; }

    public virtual ICollection<SiparisKalem> Kalemler { get; set; } = new List<SiparisKalem>();
}

/// <summary>
/// Sipariş kalemleri
/// Mikro: SIPARIS_KALEMLERI
/// </summary>
public class SiparisKalem
{
    [Key]
    public int Id { get; set; }

    [Required]
    public int SiparisId { get; set; }

    [ForeignKey(nameof(SiparisId))]
    public virtual Siparis? Siparis { get; set; }

    [Required]
    public int CompanyId { get; set; }

    [Required]
    [MaxLength(20)]
    public string StokKodu { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? StokAdi { get; set; }

    public decimal Miktar { get; set; }
    public decimal? TeslimMiktar { get; set; }

    [MaxLength(20)]
    public string? Birim { get; set; }

    public decimal BirimFiyat { get; set; }
    public decimal Tutar { get; set; }

    public decimal? KdvOrani { get; set; }
    public decimal? IskontoOrani { get; set; }

    public DateTime? TeslimTarihi { get; set; }

    // Senkronizasyon
    public DateTime LastSyncAt { get; set; } = DateTime.UtcNow;
    public string? MikroRecno { get; set; }
}
