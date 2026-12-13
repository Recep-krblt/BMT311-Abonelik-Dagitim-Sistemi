-- ============================================================================
-- BMT-311 Veritabanı Yönetim Sistemleri Projesi
-- 05_hardening_migration.sql: Mevcut bmt311_abonelik Veritabanı İçin İleriye Dönük
-- (Idempotent, Veri Koruyucu) Şema Sertleştirme ve İndeks Migrasyonu
-- ============================================================================

-- 1. Zorunlu metin alanları için boşluk/boş değer önleyici CHECK kısıtları
DO $$
DECLARE
    v_items CONSTANT TEXT[][] := ARRAY[
        ['roller',          'chk_roller_rol_adi',     'LENGTH(TRIM(rol_adi)) > 0'],
        ['kullanicilar',    'chk_kullanicilar_ad',      'LENGTH(TRIM(ad)) > 0'],
        ['kullanicilar',    'chk_kullanicilar_soyad',   'LENGTH(TRIM(soyad)) > 0'],
        ['kullanicilar',    'chk_kullanicilar_eposta',  'LENGTH(TRIM(eposta)) > 0'],
        ['bolgeler',        'chk_bolgeler_bolge_adi',   'LENGTH(TRIM(bolge_adi)) > 0'],
        ['bolgeler',        'chk_bolgeler_sehir',       'LENGTH(TRIM(sehir)) > 0'],
        ['adresler',        'chk_adresler_baslik',      'LENGTH(TRIM(adres_basligi)) > 0'],
        ['adresler',        'chk_adresler_acik_adres',  'LENGTH(TRIM(acik_adres)) > 0'],
        ['yayin_paketleri', 'chk_paketler_adi',         'LENGTH(TRIM(paket_adi)) > 0']
    ];
    v_idx INT;
BEGIN
    FOR v_idx IN 1 .. array_length(v_items, 1) LOOP
        IF NOT EXISTS (
            SELECT 1
            FROM pg_constraint
            WHERE conname = v_items[v_idx][2]
              AND conrelid = format('public.%I', v_items[v_idx][1])::regclass
        ) THEN
            EXECUTE format(
                'ALTER TABLE public.%I ADD CONSTRAINT %I CHECK (%s)',
                v_items[v_idx][1],
                v_items[v_idx][2],
                v_items[v_idx][3]
            );
        END IF;
    END LOOP;
END $$;

-- 2. Bölge kapasite kısıtını adlandırılmış chk_bolgeler_kapasite olarak garanti altına al
DO $$
DECLARE
    v_old_conname TEXT;
BEGIN
    IF NOT EXISTS (
        SELECT 1
        FROM pg_constraint
        WHERE conname = 'chk_bolgeler_kapasite'
          AND conrelid = 'public.bolgeler'::regclass
    ) THEN
        SELECT conname INTO v_old_conname
        FROM pg_constraint
        WHERE conrelid = 'public.bolgeler'::regclass
          AND contype = 'c'
          AND pg_get_constraintdef(oid) LIKE '%aktif_abone_sayisi%'
          AND pg_get_constraintdef(oid) LIKE '%maks_kapasite%'
        LIMIT 1;

        IF v_old_conname IS NOT NULL THEN
            EXECUTE format(
                'ALTER TABLE public.bolgeler RENAME CONSTRAINT %I TO chk_bolgeler_kapasite',
                v_old_conname
            );
        ELSE
            ALTER TABLE public.bolgeler
                ADD CONSTRAINT chk_bolgeler_kapasite
                CHECK (aktif_abone_sayisi >= 0 AND aktif_abone_sayisi <= maks_kapasite);
        END IF;
    END IF;
END $$;

-- 3. Büyük/küçük harf duyarsız e-posta tekilliği ve eksik performans indeksleri
CREATE UNIQUE INDEX IF NOT EXISTS uq_kullanicilar_eposta_lower
    ON public.kullanicilar (LOWER(eposta));

CREATE INDEX IF NOT EXISTS idx_abonelikler_onaylayan_id
    ON public.abonelikler (onaylayan_id)
    WHERE onaylayan_id IS NOT NULL;

CREATE INDEX IF NOT EXISTS idx_abonelikler_aktif_bitis
    ON public.abonelikler (bitis_tarihi)
    WHERE durum = 'AKTIF';

CREATE INDEX IF NOT EXISTS idx_dagitim_kayitlari_tarih
    ON public.dagitim_kayitlari (dagitim_tarihi DESC, dagitim_id DESC);

CREATE INDEX IF NOT EXISTS idx_abonelik_loglari_zaman
    ON public.abonelik_loglari (log_zamani DESC, log_id DESC);

-- 4. Log tablosu PUBLIC erişim sertleştirmesi
REVOKE ALL ON public.abonelik_loglari FROM PUBLIC;
