# Lisans Sunucusu

SyncAdapter için merkezi lisans kontrolü, API key yönetimi ve hata loglama sunucusu.

## Özellikler

- **Lisans Yönetimi**: RSA imzalı token tabanlı lisans doğrulama
- **API Key Yönetimi**: Süreli/süresiz API anahtarları
- **Hata Logları**: Tüm istemcilerden merkezi log toplama
- **Senkronizasyon Kuyruğu**: Android uygulamadan gelen evrakların kuyruklanması
- **Mikro ERP Entegrasyonu**: Cari, Stok, Sipariş, Hareket senkronizasyonu

## Teknolojiler

- ASP.NET Core 8 Web API
- SQLite Veritabanı
- Bootstrap 5 Dashboard
- Swagger/OpenAPI

## Kurulum

```bash
# Projeyi klonla
git clone https://github.com/serhan/LisansSunucu.git
cd LisansSunucu

# Build
dotnet build

# Çalıştır
dotnet run --project src/LisansSunucu.Api
```

## API Endpoint'leri

### Dashboard
- `GET /Dashboard` - Ana dashboard

### Lisans
- `POST /api/Licenses/validate` - Lisans doğrulama
- `POST /api/Licenses` - Lisans oluşturma
- `GET /api/Licenses` - Lisans listesi

### API Keys
- `POST /api/ApiKeys/validate` - API key doğrulama
- `POST /api/ApiKeys` - API key oluşturma

### Kuyruk
- `POST /api/Queue/sales-invoice` - Satış faturası ekle
- `POST /api/Queue/collection` - Tahsilat ekle
- `POST /api/Queue/payment` - Tediye ekle
- `GET /api/Queue/status` - Kuyruk durumu

### Mikro
- `GET /api/Mikro/cari` - Cari hesaplar
- `GET /api/Mikro/stok` - Stok kartları
- `GET /api/Mikro/siparis` - Siparişler
- `GET /api/Mikro/sync/status` - Senkronizasyon durumu

## Coolify Deploy

### Environment Variables
```
ASPNETCORE_ENVIRONMENT=Production
PORT=5000
```

### Dockerfile
```dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY src/LisansSunucu.Api/bin/Release/net8.0/publish/ .
EXPOSE 5000
ENTRYPOINT ["dotnet", "LisansSunucu.Api.dll"]
```

### Build Command
```bash
dotnet publish src/LisansSunucu.Api/LisansSunucu.Api.csproj -c Release -o src/LisansSunucu.Api/bin/Release/net8.0/publish
```

## Lisans

MIT License
