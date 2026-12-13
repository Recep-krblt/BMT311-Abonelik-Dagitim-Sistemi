-- ============================================================================
-- BMT-311 Veritabanı Yönetim Sistemleri Projesi
-- 02_procedures_triggers.sql: Trigger'lar ve Stored Procedure'ler
-- ============================================================================

-- 1. TRIGGER FONKSİYONU: Abonelik durum değişiminde bölge aktif abone sayısını günceller ve loglar
CREATE OR REPLACE FUNCTION fn_abonelik_durum_ve_log()
RETURNS TRIGGER
LANGUAGE plpgsql
SECURITY DEFINER
SET search_path = public
AS $$
DECLARE
    v_eski_bolge_id INT;
    v_yeni_bolge_id INT;
BEGIN
    IF TG_OP = 'INSERT' THEN
        IF NEW.durum = 'AKTIF' THEN
            SELECT bolge_id INTO v_yeni_bolge_id
            FROM adresler
            WHERE adres_id = NEW.adres_id;

            UPDATE bolgeler
            SET aktif_abone_sayisi = aktif_abone_sayisi + 1
            WHERE bolge_id = v_yeni_bolge_id;
        END IF;

        INSERT INTO abonelik_loglari (abonelik_id, islem_tipi, eski_durum, yeni_durum)
        VALUES (NEW.abonelik_id, 'INSERT', NULL, NEW.durum);

        RETURN NEW;

    ELSIF TG_OP = 'UPDATE' THEN
        IF (OLD.durum IS DISTINCT FROM NEW.durum) OR (OLD.adres_id IS DISTINCT FROM NEW.adres_id) THEN
            v_eski_bolge_id := NULL;
            v_yeni_bolge_id := NULL;

            IF OLD.durum = 'AKTIF' THEN
                SELECT bolge_id INTO v_eski_bolge_id
                FROM adresler
                WHERE adres_id = OLD.adres_id;
            END IF;

            IF NEW.durum = 'AKTIF' THEN
                SELECT bolge_id INTO v_yeni_bolge_id
                FROM adresler
                WHERE adres_id = NEW.adres_id;
            END IF;

            IF NOT (OLD.durum = 'AKTIF' AND NEW.durum = 'AKTIF' AND v_eski_bolge_id = v_yeni_bolge_id) THEN
                IF v_eski_bolge_id IS NOT NULL AND v_yeni_bolge_id IS NOT NULL AND v_eski_bolge_id <> v_yeni_bolge_id THEN
                    -- Deadlock önlemek için iki bölge satırını artan ID sırasıyla kilitle
                    PERFORM 1
                    FROM bolgeler
                    WHERE bolge_id IN (v_eski_bolge_id, v_yeni_bolge_id)
                    ORDER BY bolge_id
                    FOR UPDATE;
                END IF;

                IF v_eski_bolge_id IS NOT NULL THEN
                    UPDATE bolgeler
                    SET aktif_abone_sayisi = aktif_abone_sayisi - 1
                    WHERE bolge_id = v_eski_bolge_id;
                END IF;

                IF v_yeni_bolge_id IS NOT NULL THEN
                    UPDATE bolgeler
                    SET aktif_abone_sayisi = aktif_abone_sayisi + 1
                    WHERE bolge_id = v_yeni_bolge_id;
                END IF;
            END IF;
        END IF;

        IF OLD.durum IS DISTINCT FROM NEW.durum THEN
            INSERT INTO abonelik_loglari (abonelik_id, islem_tipi, eski_durum, yeni_durum)
            VALUES (NEW.abonelik_id, 'UPDATE', OLD.durum, NEW.durum);
        END IF;

        RETURN NEW;

    ELSIF TG_OP = 'DELETE' THEN
        IF OLD.durum = 'AKTIF' THEN
            SELECT bolge_id INTO v_eski_bolge_id
            FROM adresler
            WHERE adres_id = OLD.adres_id;

            UPDATE bolgeler
            SET aktif_abone_sayisi = aktif_abone_sayisi - 1
            WHERE bolge_id = v_eski_bolge_id;
        END IF;

        INSERT INTO abonelik_loglari (abonelik_id, islem_tipi, eski_durum, yeni_durum)
        VALUES (OLD.abonelik_id, 'DELETE', OLD.durum, NULL);

        RETURN OLD;
    END IF;

    RETURN NULL;
END;
$$;

DROP TRIGGER IF EXISTS trg_abonelik_durum_ve_log ON abonelikler;
CREATE TRIGGER trg_abonelik_durum_ve_log
AFTER INSERT OR UPDATE OR DELETE ON abonelikler
FOR EACH ROW
EXECUTE FUNCTION fn_abonelik_durum_ve_log();

-- 2. TRIGGER FONKSİYONU: Adresin bölgesi değişirse aktif abonelik sayaçlarını ve kapasiteyi senkronize eder
CREATE OR REPLACE FUNCTION fn_adres_bolge_koruma()
RETURNS TRIGGER
LANGUAGE plpgsql
SECURITY DEFINER
SET search_path = public
AS $$
DECLARE
    v_aktif_sayisi INT;
    v_yeni_aktif   INT;
    v_yeni_maks    INT;
    v_yeni_ad      VARCHAR(60);
BEGIN
    IF OLD.bolge_id IS DISTINCT FROM NEW.bolge_id THEN
        SELECT COUNT(*) INTO v_aktif_sayisi
        FROM abonelikler
        WHERE adres_id = NEW.adres_id AND durum = 'AKTIF';

        IF v_aktif_sayisi > 0 THEN
            -- Deadlock önlemek için iki bölge satırını artan ID sırasıyla kilitle
            PERFORM 1
            FROM bolgeler
            WHERE bolge_id IN (OLD.bolge_id, NEW.bolge_id)
            ORDER BY bolge_id
            FOR UPDATE;

            SELECT bolge_adi, aktif_abone_sayisi, maks_kapasite
            INTO v_yeni_ad, v_yeni_aktif, v_yeni_maks
            FROM bolgeler
            WHERE bolge_id = NEW.bolge_id;

            IF (v_yeni_aktif + v_aktif_sayisi) > v_yeni_maks THEN
                RAISE EXCEPTION '% bölgesinde yeterli kapasite yok (% + % > %). Adres bölgesi değiştirilemez.',
                    v_yeni_ad, v_yeni_aktif, v_aktif_sayisi, v_yeni_maks;
            END IF;

            UPDATE bolgeler
            SET aktif_abone_sayisi = aktif_abone_sayisi - v_aktif_sayisi
            WHERE bolge_id = OLD.bolge_id;

            UPDATE bolgeler
            SET aktif_abone_sayisi = aktif_abone_sayisi + v_aktif_sayisi
            WHERE bolge_id = NEW.bolge_id;
        END IF;
    END IF;

    RETURN NEW;
END;
$$;

DROP TRIGGER IF EXISTS trg_adres_bolge_koruma ON adresler;
CREATE TRIGGER trg_adres_bolge_koruma
BEFORE UPDATE OF bolge_id ON adresler
FOR EACH ROW
EXECUTE FUNCTION fn_adres_bolge_koruma();

-- 3. TRIGGER FONKSİYONU: Yalnızca AKTIF aboneliklere dağıtım kaydı açılmasına izin ver
CREATE OR REPLACE FUNCTION fn_dagitim_abonelik_kontrol()
RETURNS TRIGGER
LANGUAGE plpgsql
SET search_path = public
AS $$
DECLARE
    v_durum VARCHAR(20);
BEGIN
    SELECT durum INTO v_durum
    FROM abonelikler
    WHERE abonelik_id = NEW.abonelik_id;

    IF NOT FOUND OR v_durum <> 'AKTIF' THEN
        RAISE EXCEPTION 'Yalnızca AKTIF durumundaki abonelikler için dağıtım kaydı oluşturulabilir (mevcut durum=%).',
            COALESCE(v_durum, 'YOK');
    END IF;

    RETURN NEW;
END;
$$;

DROP TRIGGER IF EXISTS trg_dagitim_abonelik_kontrol ON dagitim_kayitlari;
CREATE TRIGGER trg_dagitim_abonelik_kontrol
BEFORE INSERT ON dagitim_kayitlari
FOR EACH ROW
EXECUTE FUNCTION fn_dagitim_abonelik_kontrol();

-- 4. STORED PROCEDURE: Güvenli Abonelik Talebi Oluşturma (IDOR / Sahiplik + Aktif Paket Kontrolü)
CREATE OR REPLACE PROCEDURE sp_abonelik_talep_olustur(
    p_kullanici_id INT,
    p_adres_id     INT,
    p_paket_id     INT
)
LANGUAGE plpgsql
SET search_path = public
AS $$
DECLARE
    v_kullanici_aktif BOOLEAN;
    v_adres_sahibi_id INT;
    v_paket_aktif     BOOLEAN;
BEGIN
    SELECT aktif_mi INTO v_kullanici_aktif
    FROM kullanicilar
    WHERE kullanici_id = p_kullanici_id;

    IF NOT FOUND OR v_kullanici_aktif IS NOT TRUE THEN
        RAISE EXCEPTION 'Kullanıcı bulunamadı veya hesabı pasif durumda.';
    END IF;

    SELECT kullanici_id INTO v_adres_sahibi_id
    FROM adresler
    WHERE adres_id = p_adres_id;

    IF NOT FOUND OR v_adres_sahibi_id <> p_kullanici_id THEN
        RAISE EXCEPTION 'Seçilen adres bu kullanıcıya ait değil.';
    END IF;

    SELECT aktif_mi INTO v_paket_aktif
    FROM yayin_paketleri
    WHERE paket_id = p_paket_id;

    IF NOT FOUND OR v_paket_aktif IS NOT TRUE THEN
        RAISE EXCEPTION 'Seçilen yayın/kutu paketi aktif değil veya bulunamadı.';
    END IF;

    INSERT INTO abonelikler (adres_id, paket_id, durum)
    VALUES (p_adres_id, p_paket_id, 'BEKLEMEDE');
END;
$$;

-- 5. STORED PROCEDURE: Kapasite Kontrollü Abonelik Onay / Red Süreci
CREATE OR REPLACE PROCEDURE sp_abonelik_onayla(
    p_abonelik_id INT,
    p_yonetici_id INT,
    p_onayla      BOOLEAN,
    p_red_nedeni  VARCHAR DEFAULT NULL
)
LANGUAGE plpgsql
SET search_path = public
AS $$
DECLARE
    v_rol_adi        VARCHAR(20);
    v_yonetici_aktif BOOLEAN;
    v_durum          VARCHAR(20);
    v_sure_gun       INT;
    v_bolge_adi      VARCHAR(60);
    v_aktif_abone    INT;
    v_maks_kapasite  INT;
BEGIN
    SELECT r.rol_adi, k.aktif_mi
    INTO v_rol_adi, v_yonetici_aktif
    FROM kullanicilar k
    JOIN roller r ON r.rol_id = k.rol_id
    WHERE k.kullanici_id = p_yonetici_id;

    IF NOT FOUND OR v_yonetici_aktif IS NOT TRUE OR v_rol_adi <> 'YONETICI' THEN
        RAISE EXCEPTION 'Yetkisiz işlem: % ID numaralı kullanıcı aktif bir yönetici değil.', p_yonetici_id;
    END IF;

    SELECT ab.durum, yp.abonelik_suresi_gun, b.bolge_adi, b.aktif_abone_sayisi, b.maks_kapasite
    INTO v_durum, v_sure_gun, v_bolge_adi, v_aktif_abone, v_maks_kapasite
    FROM abonelikler ab
    JOIN yayin_paketleri yp ON yp.paket_id = ab.paket_id
    JOIN adresler a ON a.adres_id = ab.adres_id
    JOIN bolgeler b ON b.bolge_id = a.bolge_id
    WHERE ab.abonelik_id = p_abonelik_id
    FOR UPDATE OF ab, a, b;

    IF NOT FOUND THEN
        RAISE EXCEPTION 'Abonelik kaydı bulunamadı (abonelik_id=%).', p_abonelik_id;
    END IF;

    IF v_durum <> 'BEKLEMEDE' THEN
        RAISE EXCEPTION 'Yalnızca BEKLEMEDE durumundaki talepler işlenebilir (mevcut durum=%).', v_durum;
    END IF;

    IF p_onayla THEN
        IF v_aktif_abone >= v_maks_kapasite THEN
            RAISE EXCEPTION '% bölgesi dağıtım kapasitesi dolu (% / %). Onay verilemez.',
                v_bolge_adi, v_aktif_abone, v_maks_kapasite;
        END IF;

        UPDATE abonelikler
        SET durum            = 'AKTIF',
            onaylayan_id     = p_yonetici_id,
            baslangic_tarihi = CURRENT_DATE,
            bitis_tarihi     = CURRENT_DATE + v_sure_gun,
            red_nedeni       = NULL
        WHERE abonelik_id = p_abonelik_id;
    ELSE
        UPDATE abonelikler
        SET durum        = 'REDDEDILDI',
            onaylayan_id = p_yonetici_id,
            red_nedeni   = COALESCE(NULLIF(TRIM(p_red_nedeni), ''), 'Yönetici tarafından reddedildi')
        WHERE abonelik_id = p_abonelik_id;
    END IF;
END;
$$;

-- 6. STORED PROCEDURE: Abonelik İptal Etme (Sahibi veya Yönetici)
CREATE OR REPLACE PROCEDURE sp_abonelik_iptal(
    p_abonelik_id INT,
    p_isteyen_id  INT
)
LANGUAGE plpgsql
SET search_path = public
AS $$
DECLARE
    v_rol_adi   VARCHAR(20);
    v_sahip_id  INT;
    v_durum     VARCHAR(20);
BEGIN
    SELECT r.rol_adi INTO v_rol_adi
    FROM kullanicilar k
    JOIN roller r ON r.rol_id = k.rol_id
    WHERE k.kullanici_id = p_isteyen_id AND k.aktif_mi = TRUE;

    IF NOT FOUND THEN
        RAISE EXCEPTION 'Yetkisiz veya pasif kullanıcı.';
    END IF;

    SELECT a.kullanici_id, ab.durum
    INTO v_sahip_id, v_durum
    FROM abonelikler ab
    JOIN adresler a ON a.adres_id = ab.adres_id
    WHERE ab.abonelik_id = p_abonelik_id
    FOR UPDATE OF ab;

    IF NOT FOUND THEN
        RAISE EXCEPTION 'Abonelik kaydı bulunamadı (abonelik_id=%).', p_abonelik_id;
    END IF;

    IF v_rol_adi <> 'YONETICI' AND v_sahip_id <> p_isteyen_id THEN
        RAISE EXCEPTION 'Bu aboneliği iptal etme yetkiniz yok.';
    END IF;

    IF v_durum NOT IN ('BEKLEMEDE', 'AKTIF') THEN
        RAISE EXCEPTION 'Yalnızca BEKLEMEDE veya AKTIF abonelikler iptal edilebilir (mevcut durum=%).', v_durum;
    END IF;

    UPDATE abonelikler
    SET durum = 'IPTAL'
    WHERE abonelik_id = p_abonelik_id;
END;
$$;

-- 7. STORED PROCEDURE: Süresi Dolan Aktif Abonelikleri Kapatma
CREATE OR REPLACE PROCEDURE sp_suresi_dolanlari_guncelle()
LANGUAGE plpgsql
SET search_path = public
AS $$
DECLARE
    v_ids INT[];
    v_id  INT;
BEGIN
    -- Tüm hedeflenen abonelik satırlarını (SPI 50-satır cursor sınırı olmadan) bolgeler kilitlerinden önce kilitle
    SELECT COALESCE(array_agg(t.abonelik_id), '{}')
    INTO v_ids
    FROM (
        SELECT ab.abonelik_id
        FROM abonelikler ab
        JOIN adresler a ON a.adres_id = ab.adres_id
        WHERE ab.durum = 'AKTIF'
          AND ab.bitis_tarihi < CURRENT_DATE
        ORDER BY a.bolge_id, ab.abonelik_id
        FOR UPDATE OF ab
    ) t;

    FOREACH v_id IN ARRAY v_ids
    LOOP
        UPDATE abonelikler
        SET durum = 'SURESI_DOLDU'
        WHERE abonelik_id = v_id;
    END LOOP;
END;
$$;

-- Log tablosuna doğrudan erişim yetkilerini kapat (yalnızca Trigger yazar)
REVOKE ALL ON abonelik_loglari FROM PUBLIC;
