# Coolify Deploy Rehberi

## Gereksinimler

- Coolify sunucusu kurulu olmalı
- GitHub hesabı bağlı olmalı
- Domain/subdomain hazır olmalı (opsiyonel)

---

## Adım 1: Coolify'a GitHub Bağlantısı

1. Coolify paneline gir
2. **Settings** → **Sources** → **Add Source** → **GitHub**
3. GitHub'a authorize et
4. Repositories erişimi ver

---

## Adım 2: Yeni Uygulama Oluştur

### 2.1 Yeni Proje
1. **New Project** → **Create Project**
2. İsim: `LisansSunucu`
3. **Add Resource** → **Application**

### 2.2 GitHub Repo'sunu Seç
1. **Repository**: `Retrosero/LisansSunucu`
2. **Branch**: `main`
3. **Build Pack**: Docker (Dockerfile otomatik algılanır)

### 2.3 Build Ayarları

```
Build Command (boş bırak - Dockerfile kullanılacak)
```

### 2.4 Runtime Ayarları

```
Port: 5000
Health Check: / (root endpoint)
Startup Command: (boş bırak)
```

### 2.5 Environment Variables

```env
ASPNETCORE_ENVIRONMENT=Production
ASPNETCORE_URLS=http://+:5000
PORT=5000
```

---

## Adım 3: Deployment

### 3.1 Manuel Deploy
1. **Deploy** butonuna tıkla
2. Build log'larını takip et
3. Başarılı olursa uygulama başlar

### 3.2 Otomatik Deploy (Webhook)
1. **Settings** → **Webhooks**
2. GitHub webhook'unu kopyala
3. GitHub'da repo → **Settings** → **Webhooks** → **Add webhook**
4. Payload URL: Coolify webhook URL
5. Events: Push, Pull request

---

## Adım 4: Domain Bağlama (Opsiyonel)

1. **Manage** → **Domains**
2. **Add Domain**:
   - `lisans.sunucum.com` veya
   - `api.firmam.com`
3. SSL otomatik Let's Encrypt ile

---

## Adım 5: Veritabanı Kalıcılığı

### SQLite Dosyası İçin

1. **Persistent Storage** ekle:
   - Path: `/app/data`
   - Volume: `lisans_sunucu_data`

2. Veya host volume kullan:
   ```
   /opt/coolify/persistent/lisans-sunucu:/app/data
   ```

### PostgreSQL Kullanmak İstersen

1. **Add Resource** → **Database** → **PostgreSQL**
2. Connection string'i environment variable olarak ekle:
   ```env
   ConnectionStrings__DefaultConnection=Host=postgres;Database=lisans_sunucu;Username=xxx;Password=xxx
   ```

---

## Adım 6: Environment Variables (Örnek)

```env
# Uygulama
ASPNETCORE_ENVIRONMENT=Production
ASPNETCORE_URLS=http://+:5000
PORT=5000

# Veritabanı (SQLite için - opsiyonel)
# DB_PATH=/app/data/lisans_sunucu.db
```

---

## Troubleshooting

### Uygulama Başlamıyor
```bash
# Container log'larını kontrol et
docker logs <container_name>

# Coolify Dashboard → Logs sekmesi
```

### Port Hatası
- Coolify 80/443'ü reverse proxy için kullanır
- Uygulama 5000'de çalışmalı
- Environment'da `PORT=5000` ayarla

### SQLite Permission Hatası
- Volume mount kontrol et
- `/app/data` dizinine yazma izni olmalı

---

## Docker Compose (Manuel Deploy)

```yaml
version: '3.8'

services:
  lisans-sunucu:
    build: .
    container_name: lisans-sunucu
    restart: unless-stopped
    ports:
      - "5000:5000"
    environment:
      - ASPNETCORE_ENVIRONMENT=Production
      - ASPNETCORE_URLS=http://+:5000
    volumes:
      - ./data:/app/data
```

---

## Önemli Notlar

1. **Güvenlik**: Üretimde `ASPNETCORE_ENVIRONMENT=Production` kullan
2. **Yedekleme**: SQLite veritabanını düzenli yedekle
3. **SSL**: Coolify otomatik HTTPS sağlar
4. **Loglar**: Container log'larını Coolify Dashboard'tan takip et

---

## API Erişimi

Deploy sonrası:
- **http://sunucu-ip:5000/Dashboard** → Dashboard
- **http://sunucu-ip:5000/swagger** → API Dokümantasyonu

Domain ile:
- **https://lisans.firmam.com/Dashboard**
- **https://lisans.firmam.com/swagger**
