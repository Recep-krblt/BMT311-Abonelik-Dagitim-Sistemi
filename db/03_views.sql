-- ============================================================================
-- BMT-311 Veritabanı Yönetim Sistemleri Projesi
-- 03_views.sql: Raporlama ve Detay Listeleme Görünümleri (VIEW)
-- ============================================================================

-- Rapor 1: Bölgelere göre aktif abone sayısı, kalan kapasite ve doluluk yüzdesi
CREATE OR REPLACE VIEW vw_bolge_doluluk_raporu AS
SELECT
    b.bolge_id,
    b.sehir,
    b.bolge_adi,
    b.aktif_abone_sayisi,
    b.maks_kapasite,
    (b.maks_kapasite - b.aktif_abone_sayisi) AS kalan_kapasite,
    ROUND((b.aktif_abone_sayisi::NUMERIC / b.maks_kapasite) * 100, 1) AS doluluk_yuzdesi
FROM bolgeler b;

-- Rapor 2: Yayın/Kutu paketlerinin bölgelere göre aktif abonelik dağılımı
CREATE OR REPLACE VIEW vw_paket_bolge_dagilim_raporu AS
SELECT
    b.bolge_id,
    b.sehir,
    b.bolge_adi,
    yp.paket_id,
    yp.paket_adi,
    yp.yayin_turu,
    yp.dagitim_periyodu,
    COUNT(ab.abonelik_id) AS aktif_adet,
    COALESCE(SUM(yp.ucret), 0) AS toplam_paket_tutari
FROM abonelikler ab
JOIN adresler a ON a.adres_id = ab.adres_id
JOIN bolgeler b ON b.bolge_id = a.bolge_id
JOIN yayin_paketleri yp ON yp.paket_id = ab.paket_id
WHERE ab.durum = 'AKTIF'
GROUP BY b.bolge_id, b.sehir, b.bolge_adi, yp.paket_id, yp.paket_adi, yp.yayin_turu, yp.dagitim_periyodu;

-- Detay Görünümü: Arayüz listeleme ve arama ekranları için birleştirilmiş abonelik detayı
CREATE OR REPLACE VIEW vw_abonelik_detay AS
SELECT
    ab.abonelik_id,
    k.kullanici_id AS abone_id,
    k.ad || ' ' || k.soyad AS abone_ad_soyad,
    k.eposta AS abone_eposta,
    a.adres_id,
    a.adres_basligi,
    a.acik_adres,
    b.bolge_id,
    b.sehir,
    b.bolge_adi,
    b.aktif_abone_sayisi,
    b.maks_kapasite,
    yp.paket_id,
    yp.paket_adi,
    yp.yayin_turu,
    yp.dagitim_periyodu,
    yp.ucret,
    ab.durum,
    ab.talep_tarihi,
    ab.baslangic_tarihi,
    ab.bitis_tarihi,
    ab.red_nedeni,
    ab.onaylayan_id,
    COALESCE(yon.ad || ' ' || yon.soyad, '-') AS onaylayan_ad_soyad
FROM abonelikler ab
JOIN adresler a ON a.adres_id = ab.adres_id
JOIN kullanicilar k ON k.kullanici_id = a.kullanici_id
JOIN bolgeler b ON b.bolge_id = a.bolge_id
JOIN yayin_paketleri yp ON yp.paket_id = ab.paket_id
LEFT JOIN kullanicilar yon ON yon.kullanici_id = ab.onaylayan_id;
