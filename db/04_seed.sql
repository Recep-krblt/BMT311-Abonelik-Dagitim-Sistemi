-- ============================================================================
-- BMT-311 Veritabanı Yönetim Sistemleri Projesi
-- 04_seed.sql: Başlangıç Verileri (Gerçek BCrypt Hash'li Geliştirme Hesapları)
-- ============================================================================
-- Geliştirme Test Hesapları:
--   Yönetici: yonetici@dagitim.local  | Şifre: Yonetici123!
--   Abone 1 : ayse@ornek.com          | Şifre: Abone123!
--   Abone 2 : mehmet@ornek.com        | Şifre: Abone123!
--   Abone 3 : zeynep@ornek.com        | Şifre: Abone123!
-- ============================================================================

INSERT INTO roller (rol_adi, aciklama) VALUES
    ('YONETICI', 'Abonelik taleplerini onaylayan, bölge kapasitesini ve dağıtımları yöneten yetkili'),
    ('ABONE',    'Yayın ve kutu paketlerine abone olan son kullanıcı');

INSERT INTO kullanicilar (rol_id, ad, soyad, eposta, sifre_hash, telefon) VALUES
    (1, 'Ahmet',  'Yılmaz', 'yonetici@dagitim.local', '$2a$12$cCYFpTlrJiyFAZt6apux7uCoElZE5mplJZDWgW3k4ZmGFPJ1F8Rei', '05551112233'),
    (2, 'Ayşe',   'Demir',  'ayse@ornek.com',         '$2a$12$PYy7lshom98jm6MoNZ4wnO1e44zpTGhlh/0qA2oWJWzZPFswc.Gau', '05554445566'),
    (2, 'Mehmet', 'Kaya',   'mehmet@ornek.com',       '$2a$12$PYy7lshom98jm6MoNZ4wnO1e44zpTGhlh/0qA2oWJWzZPFswc.Gau', '05557778899'),
    (2, 'Zeynep', 'Aksoy',  'zeynep@ornek.com',       '$2a$12$PYy7lshom98jm6MoNZ4wnO1e44zpTGhlh/0qA2oWJWzZPFswc.Gau', '05553334455');

INSERT INTO bolgeler (bolge_adi, sehir, maks_kapasite) VALUES
    ('Çankaya Merkez', 'Ankara',   2),
    ('Kadıköy Moda',   'İstanbul', 5),
    ('Nilüfer Özlüce', 'Bursa',    3),
    ('Bornova Merkez', 'İzmir',    4);

INSERT INTO adresler (kullanici_id, bolge_id, adres_basligi, acik_adres, posta_kodu, varsayilan_mi) VALUES
    (2, 1, 'Ev',   'Atatürk Bulvarı No:45 D:8',        '06420', TRUE),
    (3, 1, 'İş',   'Tunalı Hilmi Cad. No:12 D:3',      '06680', TRUE),
    (4, 2, 'Ev',   'Moda Caddesi No:88 D:5',           '34710', TRUE),
    (2, 2, 'Yazlık','Bahariye Sok. No:14 D:2',         '34714', FALSE);

INSERT INTO yayin_paketleri (paket_adi, yayin_turu, dagitim_periyodu, abonelik_suresi_gun, ucret, aciklama) VALUES
    ('Sabah Kültür Gazetesi',   'GAZETE', 'GUNLUK',   30,  250.00, 'Her gün sabah kapıya teslim günlük ulusal gazete'),
    ('Bilim ve Teknoloji Kutu', 'KUTU',   'AYLIK',    90,  690.00, 'Aylık tematik kitap, dergi ve deney kutusu'),
    ('Haftalık Ekonomi Analiz', 'DERGI',  'HAFTALIK', 60,  340.00, 'Her Pazartesi dağıtılan ekonomi ve piyasa dergisi'),
    ('Edebiyat Seçkisi Dergi',  'DERGI',  'AYLIK',    180, 420.00, 'Aylık çağdaş edebiyat ve eleştiri dergisi');

-- Stored Procedure ile güvenli abonelik talepleri
CALL sp_abonelik_talep_olustur(2, 1, 1); -- abonelik_id = 1 (Çankaya)
CALL sp_abonelik_talep_olustur(3, 2, 2); -- abonelik_id = 2 (Çankaya)
CALL sp_abonelik_talep_olustur(4, 3, 3); -- abonelik_id = 3 (Kadıköy)
CALL sp_abonelik_talep_olustur(2, 4, 4); -- abonelik_id = 4 (Kadıköy, beklemede)

-- Yönetici (id=1) ile onay/red testleri
CALL sp_abonelik_onayla(1, 1, TRUE, NULL);
CALL sp_abonelik_onayla(3, 1, TRUE, NULL);

-- Aktif abonelikler için örnek dağıtım kayıtları
INSERT INTO dagitim_kayitlari (abonelik_id, dagitim_tarihi, teslim_durumu, notlar) VALUES
    (1, CURRENT_DATE - 1, 'TESLIM_EDILDI', 'Sabah 07:30 kapıya teslim edildi.'),
    (1, CURRENT_DATE,     'DAGITIMDA',     'Kurye çıkış yaptı.'),
    (3, CURRENT_DATE,     'HAZIRLANIYOR',  'Haftalık baskı paketleniyor.');
