-- ============================================================================
-- BMT-311 Veritabanı Yönetim Sistemleri Projesi
-- 01_schema.sql: 3NF Tablolar, Kısıtlar (CHECK/UNIQUE/FK) ve İndeksler
-- DBMS: PostgreSQL 14+ (Hedef: PostgreSQL 17)
-- ============================================================================

DROP TABLE IF EXISTS abonelik_loglari, dagitim_kayitlari, abonelikler, yayin_paketleri, adresler, bolgeler, kullanicilar, roller CASCADE;

-- 1. Roller (En az 2 kullanıcı yetkisi: YONETICI, ABONE)
CREATE TABLE roller (
    rol_id   SERIAL PRIMARY KEY,
    rol_adi  VARCHAR(20) NOT NULL UNIQUE,
    aciklama VARCHAR(100),
    CONSTRAINT chk_roller_rol_adi CHECK (LENGTH(TRIM(rol_adi)) > 0)
);

-- 2. Kullanıcılar
CREATE TABLE kullanicilar (
    kullanici_id SERIAL PRIMARY KEY,
    rol_id       INT NOT NULL REFERENCES roller(rol_id) ON DELETE RESTRICT,
    ad           VARCHAR(50) NOT NULL,
    soyad        VARCHAR(50) NOT NULL,
    eposta       VARCHAR(100) NOT NULL UNIQUE,
    sifre_hash   VARCHAR(255) NOT NULL,
    telefon      VARCHAR(15),
    aktif_mi     BOOLEAN NOT NULL DEFAULT TRUE,
    kayit_tarihi TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT chk_kullanicilar_ad CHECK (LENGTH(TRIM(ad)) > 0),
    CONSTRAINT chk_kullanicilar_soyad CHECK (LENGTH(TRIM(soyad)) > 0),
    CONSTRAINT chk_kullanicilar_eposta CHECK (LENGTH(TRIM(eposta)) > 0)
);

CREATE UNIQUE INDEX uq_kullanicilar_eposta_lower
    ON kullanicilar (LOWER(eposta));

-- 3. Dağıtım Bölgeleri
-- Not: aktif_abone_sayisi kapasite kilidi ve performans için trigger ile tutulan kontrollü türetilmiş niteliktir.
CREATE TABLE bolgeler (
    bolge_id           SERIAL PRIMARY KEY,
    bolge_adi          VARCHAR(60) NOT NULL,
    sehir              VARCHAR(40) NOT NULL,
    maks_kapasite      INT NOT NULL CHECK (maks_kapasite > 0),
    aktif_abone_sayisi INT NOT NULL DEFAULT 0,
    CONSTRAINT chk_bolgeler_bolge_adi CHECK (LENGTH(TRIM(bolge_adi)) > 0),
    CONSTRAINT chk_bolgeler_sehir CHECK (LENGTH(TRIM(sehir)) > 0),
    CONSTRAINT chk_bolgeler_kapasite CHECK (aktif_abone_sayisi >= 0 AND aktif_abone_sayisi <= maks_kapasite),
    CONSTRAINT uq_bolge_sehir UNIQUE (sehir, bolge_adi)
);

-- 4. Adresler (Kullanıcıların bölgeye bağlı teslimat adresleri)
CREATE TABLE adresler (
    adres_id      SERIAL PRIMARY KEY,
    kullanici_id  INT NOT NULL REFERENCES kullanicilar(kullanici_id) ON DELETE CASCADE,
    bolge_id      INT NOT NULL REFERENCES bolgeler(bolge_id) ON DELETE RESTRICT,
    adres_basligi VARCHAR(40) NOT NULL,
    acik_adres    VARCHAR(250) NOT NULL,
    posta_kodu    VARCHAR(10),
    varsayilan_mi BOOLEAN NOT NULL DEFAULT FALSE,
    CONSTRAINT chk_adresler_baslik CHECK (LENGTH(TRIM(adres_basligi)) > 0),
    CONSTRAINT chk_adresler_acik_adres CHECK (LENGTH(TRIM(acik_adres)) > 0)
);

-- Her kullanıcının en fazla 1 adet varsayılan adresi olabilir
CREATE UNIQUE INDEX uq_adresler_varsayilan
    ON adresler (kullanici_id)
    WHERE varsayilan_mi = TRUE;

-- 5. Yayın / Kutu Paketleri
CREATE TABLE yayin_paketleri (
    paket_id            SERIAL PRIMARY KEY,
    paket_adi           VARCHAR(100) NOT NULL UNIQUE,
    yayin_turu          VARCHAR(20) NOT NULL CHECK (yayin_turu IN ('GAZETE', 'DERGI', 'KUTU')),
    dagitim_periyodu    VARCHAR(20) NOT NULL CHECK (dagitim_periyodu IN ('GUNLUK', 'HAFTALIK', 'AYLIK')),
    abonelik_suresi_gun INT NOT NULL CHECK (abonelik_suresi_gun > 0),
    ucret               NUMERIC(10, 2) NOT NULL CHECK (ucret >= 0),
    aciklama            TEXT,
    aktif_mi            BOOLEAN NOT NULL DEFAULT TRUE,
    CONSTRAINT chk_paketler_adi CHECK (LENGTH(TRIM(paket_adi)) > 0)
);

-- 6. Abonelikler (Bölge bilgisi 3NF gereği adres_id -> adresler.bolge_id üzerinden elde edilir)
CREATE TABLE abonelikler (
    abonelik_id      SERIAL PRIMARY KEY,
    adres_id         INT NOT NULL REFERENCES adresler(adres_id) ON DELETE RESTRICT,
    paket_id         INT NOT NULL REFERENCES yayin_paketleri(paket_id) ON DELETE RESTRICT,
    onaylayan_id     INT REFERENCES kullanicilar(kullanici_id) ON DELETE RESTRICT,
    durum            VARCHAR(20) NOT NULL DEFAULT 'BEKLEMEDE'
                     CHECK (durum IN ('BEKLEMEDE', 'AKTIF', 'REDDEDILDI', 'IPTAL', 'SURESI_DOLDU')),
    talep_tarihi     TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    baslangic_tarihi DATE,
    bitis_tarihi     DATE,
    red_nedeni       VARCHAR(200),
    CONSTRAINT chk_abonelik_tarih CHECK (
        bitis_tarihi IS NULL OR baslangic_tarihi IS NULL OR bitis_tarihi >= baslangic_tarihi
    ),
    CONSTRAINT chk_abonelik_aktif_alanlar CHECK (
        durum <> 'AKTIF' OR (onaylayan_id IS NOT NULL AND baslangic_tarihi IS NOT NULL AND bitis_tarihi IS NOT NULL)
    )
);

-- Aynı adres ve paket için aynı anda birden fazla BEKLEMEDE veya AKTIF abonelik açılmasını engelle
CREATE UNIQUE INDEX uq_abonelikler_aktif_bekleyen
    ON abonelikler (adres_id, paket_id)
    WHERE durum IN ('BEKLEMEDE', 'AKTIF');

-- 7. Dağıtım Kayıtları
CREATE TABLE dagitim_kayitlari (
    dagitim_id     SERIAL PRIMARY KEY,
    abonelik_id    INT NOT NULL REFERENCES abonelikler(abonelik_id) ON DELETE CASCADE,
    dagitim_tarihi DATE NOT NULL DEFAULT CURRENT_DATE,
    teslim_durumu  VARCHAR(20) NOT NULL DEFAULT 'HAZIRLANIYOR'
                   CHECK (teslim_durumu IN ('HAZIRLANIYOR', 'DAGITIMDA', 'TESLIM_EDILDI', 'IPTAL')),
    notlar         VARCHAR(200)
);

-- 8. Abonelik Durum Logları (DELETE logları korunacağı için abonelik_id üzerinde sert FK yoktur)
CREATE TABLE abonelik_loglari (
    log_id      SERIAL PRIMARY KEY,
    abonelik_id INT NOT NULL,
    islem_tipi  VARCHAR(10) NOT NULL CHECK (islem_tipi IN ('INSERT', 'UPDATE', 'DELETE')),
    eski_durum  VARCHAR(20),
    yeni_durum  VARCHAR(20),
    log_zamani  TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- Arama ve Foreign Key Performans İndeksleri
CREATE INDEX idx_kullanicilar_rol_id ON kullanicilar (rol_id);
CREATE INDEX idx_kullanicilar_ad_soyad ON kullanicilar (LOWER(ad || ' ' || soyad));
CREATE INDEX idx_bolgeler_sehir_adi ON bolgeler (LOWER(sehir), LOWER(bolge_adi));
CREATE INDEX idx_adresler_kullanici_id ON adresler (kullanici_id);
CREATE INDEX idx_adresler_bolge_id ON adresler (bolge_id);
CREATE INDEX idx_paketler_tur_periyot ON yayin_paketleri (yayin_turu, dagitim_periyodu);
CREATE INDEX idx_abonelikler_adres_id ON abonelikler (adres_id);
CREATE INDEX idx_abonelikler_paket_id ON abonelikler (paket_id);
CREATE INDEX idx_abonelikler_onaylayan_id ON abonelikler (onaylayan_id) WHERE onaylayan_id IS NOT NULL;
CREATE INDEX idx_abonelikler_durum_talep ON abonelikler (durum, talep_tarihi DESC);
CREATE INDEX idx_abonelikler_aktif_bitis ON abonelikler (bitis_tarihi) WHERE durum = 'AKTIF';
CREATE INDEX idx_dagitim_kayitlari_abonelik_id ON dagitim_kayitlari (abonelik_id, dagitim_tarihi DESC);
CREATE INDEX idx_dagitim_kayitlari_tarih ON dagitim_kayitlari (dagitim_tarihi DESC, dagitim_id DESC);
CREATE INDEX idx_abonelik_loglari_abonelik_id ON abonelik_loglari (abonelik_id, log_zamani DESC);
CREATE INDEX idx_abonelik_loglari_zaman ON abonelik_loglari (log_zamani DESC, log_id DESC);
