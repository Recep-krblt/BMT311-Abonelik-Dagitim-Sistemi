-- ============================================================================
-- BMT-311 Veritabanı Yönetim Sistemleri Projesi
-- 04_seed.sql: Başlangıç Verileri (Her Ana Varlıktan En Az 10 Kayıt + BCrypt)
-- ============================================================================
-- Geliştirme Test Hesapları:
--   Yönetici 1: yonetici@dagitim.local  | Şifre: Yonetici123!
--   Yönetici 2: selin.yonetici@dagitim.local | Şifre: Yonetici123!
--   Abone 1..10 (ayse@ornek.com vb.)    | Şifre: Abone123!
-- ============================================================================

-- 1. Roller (2 yetki tipi)
INSERT INTO roller (rol_adi, aciklama) VALUES
    ('YONETICI', 'Abonelik taleplerini onaylayan, bölge kapasitesini ve dağıtımları yöneten yetkili'),
    ('ABONE',    'Yayın ve kutu paketlerine abone olan son kullanıcı');

-- 2. Kullanıcılar (12 kayıt: 2 Yönetici + 10 Abone)
INSERT INTO kullanicilar (rol_id, ad, soyad, eposta, sifre_hash, telefon) VALUES
    (1, 'Ahmet',   'Yılmaz',    'yonetici@dagitim.local',       '$2a$12$cCYFpTlrJiyFAZt6apux7uCoElZE5mplJZDWgW3k4ZmGFPJ1F8Rei', '05551112233'),
    (2, 'Ayşe',    'Demir',     'ayse@ornek.com',               '$2a$12$PYy7lshom98jm6MoNZ4wnO1e44zpTGhlh/0qA2oWJWzZPFswc.Gau', '05554445566'),
    (2, 'Mehmet',  'Kaya',      'mehmet@ornek.com',             '$2a$12$PYy7lshom98jm6MoNZ4wnO1e44zpTGhlh/0qA2oWJWzZPFswc.Gau', '05557778899'),
    (2, 'Zeynep',  'Aksoy',     'zeynep@ornek.com',             '$2a$12$PYy7lshom98jm6MoNZ4wnO1e44zpTGhlh/0qA2oWJWzZPFswc.Gau', '05553334455'),
    (1, 'Selin',   'Arslan',    'selin.yonetici@dagitim.local', '$2a$12$cCYFpTlrJiyFAZt6apux7uCoElZE5mplJZDWgW3k4ZmGFPJ1F8Rei', '05552223344'),
    (2, 'Burak',   'Çelik',     'burak@ornek.com',              '$2a$12$PYy7lshom98jm6MoNZ4wnO1e44zpTGhlh/0qA2oWJWzZPFswc.Gau', '05556667788'),
    (2, 'Elif',    'Şahin',     'elif@ornek.com',               '$2a$12$PYy7lshom98jm6MoNZ4wnO1e44zpTGhlh/0qA2oWJWzZPFswc.Gau', '05558889900'),
    (2, 'Emre',    'Yıldız',    'emre@ornek.com',               '$2a$12$PYy7lshom98jm6MoNZ4wnO1e44zpTGhlh/0qA2oWJWzZPFswc.Gau', '05559990011'),
    (2, 'Merve',   'Aydın',     'merve@ornek.com',              '$2a$12$PYy7lshom98jm6MoNZ4wnO1e44zpTGhlh/0qA2oWJWzZPFswc.Gau', '05551234567'),
    (2, 'Can',     'Öztürk',    'can@ornek.com',                '$2a$12$PYy7lshom98jm6MoNZ4wnO1e44zpTGhlh/0qA2oWJWzZPFswc.Gau', '05552345678'),
    (2, 'Deniz',   'Koç',       'deniz@ornek.com',              '$2a$12$PYy7lshom98jm6MoNZ4wnO1e44zpTGhlh/0qA2oWJWzZPFswc.Gau', '05553456789'),
    (2, 'Hakan',   'Polat',     'hakan@ornek.com',              '$2a$12$PYy7lshom98jm6MoNZ4wnO1e44zpTGhlh/0qA2oWJWzZPFswc.Gau', '05554567890');

-- 3. Dağıtım Bölgeleri (10 kayıt)
INSERT INTO bolgeler (bolge_adi, sehir, maks_kapasite) VALUES
    ('Çankaya Merkez',   'Ankara',    2),
    ('Kadıköy Moda',     'İstanbul',  5),
    ('Nilüfer Özlüce',   'Bursa',     3),
    ('Bornova Merkez',   'İzmir',     4),
    ('Yenimahalle Batı', 'Ankara',    4),
    ('Beşiktaş Etiler',  'İstanbul',  3),
    ('Muratpaşa Lara',   'Antalya',   4),
    ('Odunpazarı',       'Eskişehir', 3),
    ('Selçuklu Bosna',   'Konya',     5),
    ('Şehitkamil',       'Gaziantep', 4);

-- 4. Adresler (12 kayıt)
INSERT INTO adresler (kullanici_id, bolge_id, adres_basligi, acik_adres, posta_kodu, varsayilan_mi) VALUES
    (2,  1,  'Ev',     'Atatürk Bulvarı No:45 D:8',           '06420', TRUE),
    (3,  1,  'İş',     'Tunalı Hilmi Cad. No:12 D:3',         '06680', TRUE),
    (4,  2,  'Ev',     'Moda Caddesi No:88 D:5',              '34710', TRUE),
    (2,  2,  'Yazlık', 'Bahariye Sok. No:14 D:2',             '34714', FALSE),
    (6,  3,  'Ev',     'Özlüce Bulvarı No:22 D:4',            '16120', TRUE),
    (7,  4,  'Ev',     'Kazım Dirik Mah. 185. Sok. No:9',     '35100', TRUE),
    (8,  5,  'Ev',     'Batıkent Meydan Cad. No:31 D:11',     '06370', TRUE),
    (9,  6,  'Ofis',   'Nispetiye Cad. No:54 K:3',            '34337', TRUE),
    (10, 7,  'Ev',     'Fener Mah. Tekelioğlu Cad. No:19',    '07160', TRUE),
    (11, 8,  'Ev',     'Vişnelik Mah. Atatürk Cad. No:77',    '26020', TRUE),
    (12, 9,  'Ev',     'Bosna Hersek Mah. Mesaj Cad. No:6',   '42250', TRUE),
    (6,  10, 'Şube',   'İbrahimli Mah. Gazi Muhtar Blv. No:8', '27090', FALSE);

-- 5. Yayın / Kutu Paketleri (10 kayıt)
INSERT INTO yayin_paketleri (paket_adi, yayin_turu, dagitim_periyodu, abonelik_suresi_gun, ucret, aciklama) VALUES
    ('Sabah Kültür Gazetesi',     'GAZETE', 'GUNLUK',   30,  250.00, 'Her gün sabah kapıya teslim günlük ulusal gazete'),
    ('Bilim ve Teknoloji Kutu',   'KUTU',   'AYLIK',    90,  690.00, 'Aylık tematik kitap, dergi ve deney kutusu'),
    ('Haftalık Ekonomi Analiz',   'DERGI',  'HAFTALIK', 60,  340.00, 'Her Pazartesi dağıtılan ekonomi ve piyasa dergisi'),
    ('Edebiyat Seçkisi Dergi',    'DERGI',  'AYLIK',    180, 420.00, 'Aylık çağdaş edebiyat ve eleştiri dergisi'),
    ('Akşam Spor Bülteni',        'GAZETE', 'GUNLUK',   30,  210.00, 'Günlük spor haberleri ve istatistik eki'),
    ('Tarih ve Coğrafya Atlası',  'DERGI',  'AYLIK',    365, 580.00, 'Aylık özel harita ve tarih araştırma dergisi'),
    ('Çocuk Bilim Atölyesi Kutu', 'KUTU',   'AYLIK',    90,  750.00, '7-12 yaş STEM etkinlik ve okuma kutusu'),
    ('Hafta Sonu Kültür Eki',     'GAZETE', 'HAFTALIK', 90,  195.00, 'Cumartesi ve Pazar kültür-sanat gazetesi'),
    ('Gastronomi ve Gurme Kutu',  'KUTU',   'AYLIK',    60,  890.00, 'Yöresel lezzetler ve tarif kitapçığı kutusu'),
    ('Yazılım Mühendisliği Dergi','DERGI',  'HAFTALIK', 120, 460.00, 'Haftalık sistem mimarisi ve veri bilimi yayını');

-- 6. Abonelik Talepleri (14 kayıt - sp_abonelik_talep_olustur ile)
CALL sp_abonelik_talep_olustur(2,  1,  1);  -- #1  Çankaya (onaylanacak -> AKTIF)
CALL sp_abonelik_talep_olustur(3,  2,  2);  -- #2  Çankaya (BEKLEMEDE bırakılır - entegrasyon testi uyumu)
CALL sp_abonelik_talep_olustur(4,  3,  3);  -- #3  Kadıköy (onaylanacak -> AKTIF)
CALL sp_abonelik_talep_olustur(2,  4,  4);  -- #4  Kadıköy (BEKLEMEDE bırakılır)
CALL sp_abonelik_talep_olustur(6,  5,  5);  -- #5  Nilüfer (onaylanacak -> AKTIF)
CALL sp_abonelik_talep_olustur(7,  6,  6);  -- #6  Bornova (onaylanacak -> AKTIF)
CALL sp_abonelik_talep_olustur(8,  7,  7);  -- #7  Yenimahalle (onaylanacak -> AKTIF)
CALL sp_abonelik_talep_olustur(9,  8,  8);  -- #8  Beşiktaş (onaylanacak -> AKTIF)
CALL sp_abonelik_talep_olustur(10, 9,  9);  -- #9  Muratpaşa (onaylanacak -> AKTIF)
CALL sp_abonelik_talep_olustur(11, 10, 10); -- #10 Odunpazarı (BEKLEMEDE bırakılır)
CALL sp_abonelik_talep_olustur(12, 11, 1);  -- #11 Selçuklu (onaylanıp sonra IPTAL edilecek)
CALL sp_abonelik_talep_olustur(6,  12, 2);  -- #12 Şehitkamil (REDDEDILDI olacak)
CALL sp_abonelik_talep_olustur(2,  4,  7);  -- #13 Kadıköy (onaylanacak -> AKTIF)
CALL sp_abonelik_talep_olustur(8,  7,  10); -- #14 Yenimahalle (REDDEDILDI olacak)

-- Yönetici (id=1 ve id=5) onay / red / iptal işlemleri
CALL sp_abonelik_onayla(1,  1, TRUE,  NULL);
CALL sp_abonelik_onayla(3,  1, TRUE,  NULL);
CALL sp_abonelik_onayla(5,  1, TRUE,  NULL);
CALL sp_abonelik_onayla(6,  5, TRUE,  NULL);
CALL sp_abonelik_onayla(7,  5, TRUE,  NULL);
CALL sp_abonelik_onayla(8,  1, TRUE,  NULL);
CALL sp_abonelik_onayla(9,  5, TRUE,  NULL);
CALL sp_abonelik_onayla(11, 1, TRUE,  NULL);
CALL sp_abonelik_onayla(13, 5, TRUE,  NULL);

CALL sp_abonelik_onayla(12, 1, FALSE, 'Şehitkamil şubesi teslimat saatleri dışında kaldı.');
CALL sp_abonelik_onayla(14, 5, FALSE, 'Haftalık dergi stoğu geçici olarak tükendi.');
CALL sp_abonelik_iptal(11, 12);

-- 7. Dağıtım Kayıtları (12 kayıt - yalnızca AKTIF abonelikler için)
INSERT INTO dagitim_kayitlari (abonelik_id, dagitim_tarihi, teslim_durumu, notlar) VALUES
    (1,  CURRENT_DATE - 3, 'TESLIM_EDILDI', 'Sabah 07:15 güvenlik görevlisine teslim edildi.'),
    (1,  CURRENT_DATE - 2, 'TESLIM_EDILDI', 'Kapı posta kutusuna bırakıldı.'),
    (1,  CURRENT_DATE - 1, 'TESLIM_EDILDI', 'Aboneye elden teslim edildi.'),
    (1,  CURRENT_DATE,     'DAGITIMDA',     'Kurye Çankaya rotasında dağıtıma çıktı.'),
    (3,  CURRENT_DATE - 1, 'TESLIM_EDILDI', 'Moda şubesi kuryesi teslim etti.'),
    (3,  CURRENT_DATE,     'HAZIRLANIYOR',  'Yeni hafta sayısı paketleniyor.'),
    (5,  CURRENT_DATE - 1, 'TESLIM_EDILDI', 'Özlüce site danışmasına bırakıldı.'),
    (6,  CURRENT_DATE,     'DAGITIMDA',     'Bornova dağıtım aracıyla yolda.'),
    (7,  CURRENT_DATE,     'HAZIRLANIYOR',  'STEM etkinlik kutusu barkodlandı.'),
    (8,  CURRENT_DATE - 2, 'IPTAL',         'Ofis hafta sonu kapalı olduğu için ertelendi.'),
    (9,  CURRENT_DATE,     'DAGITIMDA',     'Lara bölgesinde kurye zimmetinde.'),
    (13, CURRENT_DATE,     'HAZIRLANIYOR',  'İlk ay kutu gönderisi hazırlanıyor.');
