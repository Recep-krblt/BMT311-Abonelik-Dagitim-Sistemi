# Bölgesel Kapasite ve Onay Yönetimli Abonelik & Yayın/Kutu Dağıtım Sistemi

BMT-311 Veritabanı Yönetim Sistemleri dersi kapsamında **C# (.NET 9 ASP.NET Core MVC)** ve **PostgreSQL 17** kullanılarak geliştirilmiş 3NF uyumlu abonelik, bölgesel kapasite kilitleme, yönetici onay/red ve dağıtım takip otomasyonu.

## Özellikler
- **Kullanıcı Giriş Paneli & Rol Bazlı Yetkilendirme (RBAC):** `YONETICI` ve `ABONE` rolleri, `BCrypt` (`workFactor = 12`) şifre doğrulaması ve `HttpOnly` çerez oturumu.
- **Tam CRUD & Arama:** Bölgeler, Yayın/Kutu Paketleri, Kullanıcılar, Adresler (Yönetici ve Abone panellerinde), Abonelikler ve Dağıtım Kayıtları (tarih, teslim durumu ve not dahil) için ekleme, listeleme, güncelleme, silme ve parametreli arama/filtreleme.
- **Veritabanı Katmanı (`db/`):**
  - `01_schema.sql`: 3NF uyumlu 8 tablo, `CHECK` ve kısmi `UNIQUE` kısıtları, arama indeksleri.
  - `02_procedures_triggers.sql`:
    - `trg_abonelik_durum_ve_log`: Abonelik `INSERT`/`UPDATE`/`DELETE` işlemlerinde `bolgeler.aktif_abone_sayisi` sayacını günceller ve `abonelik_loglari` tablosuna değiştirilemez kayıt düşer.
    - `trg_adres_bolge_koruma`: Aktif aboneliği bulunan adresin bölgesi değiştirildiğinde kapasiteyi ve sayaçları deadlocksız (`ORDER BY bolge_id FOR UPDATE`) senkronize eder.
    - `trg_dagitim_abonelik_kontrol`: Yalnızca `AKTIF` aboneliklere dağıtım kaydı açılmasına izin verir.
    - Stored Procedure'ler: `sp_abonelik_talep_olustur`, `sp_abonelik_onayla` (`FOR UPDATE OF ab, a, b` eşzamanlı yarış korumalı), `sp_abonelik_iptal`, `sp_suresi_dolanlari_guncelle`.
  - `03_views.sql`: `vw_bolge_doluluk_raporu`, `vw_paket_bolge_dagilim_raporu`, `vw_abonelik_detay`.
  - `04_seed.sql`: Örnek roller, BCrypt hash'li test hesapları, bölgeler, paketler ve abonelikler.
  - `05_hardening_migration.sql`: Mevcut veritabanı için veri koruyucu şema sertleştirme ve indeks migrasyonu.

## Kurulum ve Çalıştırma

### 1. PostgreSQL Veritabanını Hazırlama
PostgreSQL 17 üzerinde `bmt311_abonelik` adlı veritabanını oluşturup `db/` klasöründeki dosyaları sırayla çalıştırın:
```bash
psql -U postgres -c "CREATE DATABASE bmt311_abonelik;"
psql -U postgres -d bmt311_abonelik -f db/01_schema.sql
psql -U postgres -d bmt311_abonelik -f db/02_procedures_triggers.sql
psql -U postgres -d bmt311_abonelik -f db/03_views.sql
psql -U postgres -d bmt311_abonelik -f db/04_seed.sql
```

### 2. Bağlantı Dizesini Ayarlama
`src/AbonelikSistemi.Web/appsettings.Development.json` dosyası oluşturarak (git'e dahil edilmez) veya `BMT311_DB_CONNECTION` ortam değişkeni ile bağlantı bilgisini verin:
```powershell
$env:BMT311_DB_CONNECTION="Host=localhost;Port=5432;Database=bmt311_abonelik;Username=postgres;Password=SIFRENIZ"
dotnet run --project src/AbonelikSistemi.Web
```

### 3. Geliştirme Test Hesapları (`04_seed.sql`)
- **Yönetici:** `yonetici@dagitim.local` / `Yonetici123!`
- **Abone:** `ayse@ornek.com` / `Abone123!`

### 4. Testleri Çalıştırma
```powershell
# Veritabanı gerektirmeyen birim testleri:
dotnet test --filter "Category!=Integration"
# Canlı PostgreSQL entegrasyon testleri dahil tüm testler:
$env:BMT311_TEST_DB="Host=localhost;Port=5432;Database=bmt311_abonelik;Username=postgres;Password=SIFRENIZ"
dotnet test
```
