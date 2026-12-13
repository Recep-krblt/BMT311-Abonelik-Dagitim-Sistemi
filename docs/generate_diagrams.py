import os
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

OUT_DIR = Path(__file__).resolve().parent / "diagrams"
OUT_DIR.mkdir(parents=True, exist_ok=True)


def load_font(size: int, bold: bool = False, italic: bool = False) -> ImageFont.FreeTypeFont:
    candidates = []
    if bold:
        candidates += [r"C:\Windows\Fonts\segoeuib.ttf", r"C:\Windows\Fonts\arialbd.ttf"]
    elif italic:
        candidates += [r"C:\Windows\Fonts\segoeuii.ttf", r"C:\Windows\Fonts\ariali.ttf"]
    else:
        candidates += [r"C:\Windows\Fonts\segoeui.ttf", r"C:\Windows\Fonts\arial.ttf"]
    for p in candidates:
        if os.path.exists(p):
            return ImageFont.truetype(p, size)
    return ImageFont.load_default()


F_TITLE = load_font(30, bold=True)
F_SUB = load_font(18)
F_HDR = load_font(19, bold=True)
F_BODY = load_font(16)
F_BODY_B = load_font(16, bold=True)
F_SMALL = load_font(14, bold=True)
F_SMALL_I = load_font(14, italic=True)


def draw_grid(draw: ImageDraw.ImageDraw, w: int, h: int, step: int = 40):
    for x in range(0, w, step):
        draw.line([(x, 0), (x, h)], fill="#F1F5F9", width=1)
    for y in range(0, h, step):
        draw.line([(0, y), (w, y)], fill="#F1F5F9", width=1)


def draw_label_pill(draw: ImageDraw.ImageDraw, cx: int, cy: int, text: str, bg="#FFFFFF", fg="#0F172A"):
    bbox = draw.textbbox((0, 0), text, font=F_SMALL)
    tw, th = bbox[2] - bbox[0], bbox[3] - bbox[1]
    pad_x, pad_y = 8, 4
    draw.rounded_rectangle(
        [cx - tw // 2 - pad_x, cy - th // 2 - pad_y, cx + tw // 2 + pad_x, cy + th // 2 + pad_y],
        radius=6,
        fill=bg,
        outline="#CBD5E1",
        width=1,
    )
    draw.text((cx - tw // 2, cy - th // 2 - 2), text, fill=fg, font=F_SMALL)


def draw_diamond(draw: ImageDraw.ImageDraw, cx: int, cy: int, rx: int, ry: int, label: str, fill="#CCFBF1", outline="#0F766E"):
    pts = [(cx, cy - ry), (cx + rx, cy), (cx, cy + ry), (cx - rx, cy)]
    draw.polygon(pts, fill=fill, outline=outline, width=2)
    bbox = draw.textbbox((0, 0), label, font=F_SMALL)
    tw, th = bbox[2] - bbox[0], bbox[3] - bbox[1]
    draw.text((cx - tw // 2, cy - th // 2 - 2), label, fill="#0F172A", font=F_SMALL)


def draw_er_entity(draw: ImageDraw.ImageDraw, x: int, y: int, w: int, h: int, title: str, attrs: list[tuple[str, str]], weak: bool = False):
    # Outer rectangle
    draw.rounded_rectangle([x, y, x + w, y + h], radius=8, fill="#FFFFFF", outline="#13233A", width=3)
    if weak:
        draw.rounded_rectangle([x + 5, y + 5, x + w - 5, y + h - 5], radius=6, fill=None, outline="#13233A", width=2)
    # Header bar
    hdr_h = 40
    draw.rectangle([x + 2, y + 2, x + w - 2, y + hdr_h], fill="#13233A")
    tb = draw.textbbox((0, 0), title, font=F_HDR)
    draw.text((x + (w - (tb[2] - tb[0])) // 2, y + 9), title, fill="#FFFFFF", font=F_HDR)

    cy = y + hdr_h + 10
    for name, kind in attrs:
        prefix = ""
        color = "#0F172A"
        font = F_BODY
        if kind == "PK":
            prefix = "PK  "
            color = "#0F766E"
            font = F_BODY_B
        elif kind == "FK":
            prefix = "FK  "
            color = "#1D4ED8"
        elif kind == "DER":
            prefix = "/   "
            color = "#B45309"
        draw.text((x + 14, cy), f"{prefix}{name}", fill=color, font=font)
        cy += 24


def generate_conceptual_er():
    W, H = 2400, 1480
    img = Image.new("RGB", (W, H), "#FFFFFF")
    d = ImageDraw.Draw(img)
    draw_grid(d, W, H)

    d.text((60, 32), "Kavramsal ER Diyagramı — Bölgesel Kapasite ve Onay Yönetimli Abonelik & Dağıtım Sistemi", fill="#0F172A", font=F_TITLE)
    d.text((60, 72), "Güçlü Varlıklar (Tek Çerçeve), Zayıf / Bağımlı Varlıklar (Çift Çerçeve), İlişkiler ve Kardinaliteler (1:N, 0..1:N)", fill="#475569", font=F_SUB)

    # Entities positions
    # Top row: ROLLER (70,150), KULLANICILAR (760,130), BOLGELER (1680,140)
    # Middle row: YAYIN_PAKETLERI (70,660), ABONELIKLER (760,640), ADRESLER (1680,620)
    # Bottom row: DAGITIM_KAYITLARI (440,1140), ABONELIK_LOGLARI (1140,1140)

    # Connections first (under boxes/diamonds)
    # ROLLER (390, 240) -- belirler -- (760, 240) KULLANICILAR
    d.line([(390, 240), (760, 240)], fill="#334155", width=3)
    draw_diamond(d, 575, 240, 82, 36, "belirler")
    draw_label_pill(d, 435, 210, "1..1")
    draw_label_pill(d, 715, 210, "0..N")

    # KULLANICILAR (1140, 240) -- (1400, 240) -- (1400, 740) -- (1680, 740) ADRESLER
    d.line([(1140, 240), (1410, 240), (1410, 730), (1680, 730)], fill="#334155", width=3)
    draw_diamond(d, 1410, 480, 86, 36, "tanımlar")
    draw_label_pill(d, 1185, 210, "1..1")
    draw_label_pill(d, 1630, 700, "0..N")

    # BOLGELER (1870, 380) -- kapsar -- (1870, 620) ADRESLER
    d.line([(1870, 380), (1870, 620)], fill="#334155", width=3)
    draw_diamond(d, 1870, 500, 82, 36, "kapsar")
    draw_label_pill(d, 1920, 410, "1..1")
    draw_label_pill(d, 1920, 590, "0..N")

    # KULLANICILAR (950, 405) -- onaylar -- (950, 640) ABONELIKLER
    d.line([(950, 405), (950, 640)], fill="#334155", width=3)
    draw_diamond(d, 950, 522, 82, 36, "onaylar")
    draw_label_pill(d, 1005, 432, "0..1 (Yönetici)")
    draw_label_pill(d, 1005, 610, "0..N")

    # YAYIN_PAKETLERI (420, 790) -- seçer -- (760, 790) ABONELIKLER
    d.line([(420, 790), (760, 790)], fill="#334155", width=3)
    draw_diamond(d, 590, 790, 82, 36, "kapsanır")
    draw_label_pill(d, 465, 760, "1..1")
    draw_label_pill(d, 715, 760, "0..N")

    # ABONELIKLER (1140, 790) -- kullanır -- (1680, 790) ADRESLER
    d.line([(1140, 790), (1680, 790)], fill="#334155", width=3)
    draw_diamond(d, 1410, 790, 86, 36, "teslim edilir")
    draw_label_pill(d, 1190, 760, "0..N")
    draw_label_pill(d, 1630, 760, "1..1")

    # ABONELIKLER (860, 960) -- üretir -- (630, 1140) DAGITIM_KAYITLARI
    d.line([(860, 960), (860, 1045), (630, 1045), (630, 1140)], fill="#334155", width=3)
    draw_diamond(d, 745, 1045, 78, 34, "üretir")
    draw_label_pill(d, 860, 990, "1..1")
    draw_label_pill(d, 630, 1110, "0..N")

    # ABONELIKLER (1040, 960) -- loglar (Trigger) -- (1340, 1140) ABONELIK_LOGLARI
    d.line([(1040, 960), (1040, 1045), (1340, 1045), (1340, 1140)], fill="#64748B", width=3)
    draw_diamond(d, 1190, 1045, 92, 34, "loglar (Trigger)", fill="#FEF3C7", outline="#B45309")
    draw_label_pill(d, 1040, 990, "1..1")
    draw_label_pill(d, 1340, 1110, "0..N")

    # Draw Entities
    draw_er_entity(d, 70, 140, 320, 175, "ROLLER (Güçlü)", [
        ("rol_id", "PK"),
        ("rol_adi (YONETICI / ABONE)", "ATTR"),
        ("aciklama", "ATTR"),
    ])

    draw_er_entity(d, 760, 120, 380, 285, "KULLANICILAR (Güçlü)", [
        ("kullanici_id", "PK"),
        ("rol_id", "FK"),
        ("ad, soyad", "ATTR"),
        ("eposta (UNIQUE)", "ATTR"),
        ("sifre_hash (BCrypt)", "ATTR"),
        ("telefon, aktif_mi, kayit_tarihi", "ATTR"),
    ])

    draw_er_entity(d, 1660, 130, 420, 250, "BOLGELER (Güçlü)", [
        ("bolge_id", "PK"),
        ("sehir, bolge_adi (UQ)", "ATTR"),
        ("maks_kapasite (> 0)", "ATTR"),
        ("aktif_abone_sayisi (Türetilmiş)", "DER"),
    ])

    draw_er_entity(d, 70, 640, 350, 285, "YAYIN_PAKETLERI (Güçlü)", [
        ("paket_id", "PK"),
        ("paket_adi (UNIQUE)", "ATTR"),
        ("yayin_turu (GAZETE/DERGI/KUTU)", "ATTR"),
        ("dagitim_periyodu (GUN/HAF/AY)", "ATTR"),
        ("abonelik_suresi_gun, ucret", "ATTR"),
        ("aciklama, aktif_mi", "ATTR"),
    ])

    draw_er_entity(d, 760, 640, 380, 320, "ABONELIKLER (İlişki / Bağımlı)", [
        ("abonelik_id", "PK"),
        ("adres_id, paket_id", "FK"),
        ("onaylayan_id (NULLABLE)", "FK"),
        ("durum (BEKLEMEDE/AKTIF/...)", "ATTR"),
        ("talep_tarihi", "ATTR"),
        ("baslangic_tarihi, bitis_tarihi", "ATTR"),
        ("red_nedeni", "ATTR"),
    ], weak=False)

    draw_er_entity(d, 1660, 620, 420, 275, "ADRESLER (Zayıf / Bağımlı)", [
        ("adres_id", "PK"),
        ("kullanici_id (CASCADE)", "FK"),
        ("bolge_id (RESTRICT)", "FK"),
        ("adres_basligi, acik_adres", "ATTR"),
        ("posta_kodu, varsayilan_mi", "ATTR"),
    ], weak=True)

    draw_er_entity(d, 430, 1140, 400, 240, "DAGITIM_KAYITLARI (Zayıf)", [
        ("dagitim_id", "PK"),
        ("abonelik_id (CASCADE)", "FK"),
        ("dagitim_tarihi", "ATTR"),
        ("teslim_durumu", "ATTR"),
        ("notlar", "ATTR"),
    ], weak=True)

    draw_er_entity(d, 1140, 1140, 420, 260, "ABONELIK_LOGLARI (Denetim / Zayıf)", [
        ("log_id", "PK"),
        ("abonelik_id (Trigger İzleme)", "ATTR"),
        ("islem_tipi (INSERT/UPDATE/DELETE)", "ATTR"),
        ("eski_durum, yeni_durum", "ATTR"),
        ("log_zamani", "ATTR"),
    ], weak=True)

    # Legend
    d.rounded_rectangle([1660, 1140, 2280, 1390], radius=10, fill="#F8FAFC", outline="#CBD5E1", width=2)
    d.text((1685, 1160), "Gösterim Notasyonu", fill="#0F172A", font=F_HDR)
    d.text((1685, 1200), "• Tek Çerçeve: Güçlü varlık (bağımsız PK)", fill="#0F172A", font=F_BODY)
    d.text((1685, 1232), "• Çift Çerçeve: Zayıf / varoluş bağımlı varlık", fill="#0F172A", font=F_BODY)
    d.text((1685, 1264), "• PK: Birincil Anahtar   FK: Yabancı Anahtar", fill="#0F766E", font=F_BODY_B)
    d.text((1685, 1296), "• / Alan: Trigger ile korunan türetilmiş nitelik", fill="#B45309", font=F_BODY)
    d.text((1685, 1328), "• ABONELIK_LOGLARI: DELETE koruması için FK'sız izleme", fill="#475569", font=F_BODY)

    out = OUT_DIR / "kavramsal_er_diyagrami.png"
    img.save(out)
    print(f"Saved: {out}")


def draw_uml_table(draw: ImageDraw.ImageDraw, x: int, y: int, w: int, title: str, cols: list[tuple[str, str, str]], methods: list[str] | None = None) -> tuple[int, int, int, int]:
    hdr_h = 40
    row_h = 26
    m_h = (len(methods) * 24 + 14) if methods else 0
    h = hdr_h + len(cols) * row_h + 12 + m_h

    draw.rounded_rectangle([x, y, x + w, y + h], radius=6, fill="#FFFFFF", outline="#475569", width=2)
    draw.rectangle([x + 1, y + 1, x + w - 1, y + hdr_h], fill="#1E3557")
    draw.text((x + 14, y + 9), title, fill="#FFFFFF", font=F_HDR)

    cy = y + hdr_h + 6
    for i, (tag, name, dtype) in enumerate(cols):
        if i > 0:
            draw.line([(x + 8, cy - 3), (x + w - 8, cy - 3)], fill="#E2E8F0", width=1)
        tag_color = "#0F766E" if "PK" in tag else ("#1D4ED8" if "FK" in tag else "#64748B")
        draw.text((x + 12, cy), f"[{tag}]" if tag else "   ", fill=tag_color, font=F_SMALL)
        draw.text((x + 68, cy), name, fill="#0F172A", font=F_BODY_B if "PK" in tag else F_BODY)
        db = draw.textbbox((0, 0), dtype, font=F_SMALL)
        draw.text((x + w - (db[2] - db[0]) - 12, cy + 1), dtype, fill="#64748B", font=F_SMALL)
        cy += row_h

    if methods:
        draw.line([(x + 1, cy + 2), (x + w - 1, cy + 2)], fill="#94A3B8", width=2)
        cy += 8
        for m in methods:
            draw.text((x + 12, cy), m, fill="#0F766E", font=F_SMALL)
            cy += 24

    return (x, y, x + w, y + h)


def generate_uml_diagram():
    W, H = 2500, 1520
    img = Image.new("RGB", (W, H), "#FFFFFF")
    d = ImageDraw.Draw(img)
    draw_grid(d, W, H)

    d.text((60, 32), "Güncel Veritabanı Şeması ve UML Sınıf / İlişki Diyagramı (PostgreSQL 17)", fill="#0F172A", font=F_TITLE)
    d.text((60, 72), "8 Tablo, Kısıtlar (PK/FK/UQ/CHECK), Kardinaliteler, Trigger ve Stored Procedure Metodları", fill="#475569", font=F_SUB)

    # Draw connectors first
    # roller (440, 210) -> kullanicilar (740, 210)
    d.line([(440, 210), (740, 210)], fill="#1E293B", width=3)
    draw_label_pill(d, 590, 210, "belirler ->")
    draw_label_pill(d, 480, 178, "1..1")
    draw_label_pill(d, 700, 178, "0..*")

    # kullanicilar (1230, 260) -> (1500, 260) -> (1500, 740) -> adresler (1760, 740)
    d.line([(1230, 260), (1500, 260), (1500, 740), (1760, 740)], fill="#1E293B", width=3)
    draw_label_pill(d, 1500, 490, "tanımlar")
    draw_label_pill(d, 1280, 228, "1..1")
    draw_label_pill(d, 1705, 708, "0..*")

    # bolgeler (2020, 360) -> adresler (2020, 620)
    d.line([(2020, 360), (2020, 620)], fill="#1E293B", width=3)
    draw_label_pill(d, 2020, 490, "kapsar")
    draw_label_pill(d, 2070, 395, "1..1")
    draw_label_pill(d, 2070, 585, "0..*")

    # kullanicilar (985, 455) -> abonelikler (985, 620)
    d.line([(985, 455), (985, 620)], fill="#1E293B", width=3)
    draw_label_pill(d, 985, 537, "onaylar")
    draw_label_pill(d, 1035, 485, "0..1")
    draw_label_pill(d, 1035, 590, "0..*")

    # yayin_paketleri (490, 780) -> abonelikler (740, 780)
    d.line([(490, 780), (740, 780)], fill="#1E293B", width=3)
    draw_label_pill(d, 615, 780, "<- seçer")
    draw_label_pill(d, 535, 748, "1..1")
    draw_label_pill(d, 695, 748, "0..*")

    # abonelikler (1230, 780) -> adresler (1760, 780)
    d.line([(1230, 780), (1760, 780)], fill="#1E293B", width=3)
    draw_label_pill(d, 1495, 780, "kullanır ->")
    draw_label_pill(d, 1280, 748, "0..*")
    draw_label_pill(d, 1710, 748, "1..1")

    # abonelikler (880, 1015) -> dagitim_kayitlari (640, 1180)
    d.line([(880, 1015), (880, 1095), (640, 1095), (640, 1180)], fill="#1E293B", width=3)
    draw_label_pill(d, 760, 1095, "üretir")
    draw_label_pill(d, 925, 1045, "1..1")
    draw_label_pill(d, 685, 1145, "0..*")

    # abonelikler (1100, 1015) -> abonelik_loglari (1390, 1180) dashed
    for y_step in range(1015, 1095, 14):
        d.line([(1100, y_step), (1100, min(y_step + 8, 1095))], fill="#B45309", width=3)
    for x_step in range(1100, 1390, 14):
        d.line([(x_step, 1095), (min(x_step + 8, 1390), 1095)], fill="#B45309", width=3)
    for y_step in range(1095, 1180, 14):
        d.line([(1390, y_step), (1390, min(y_step + 8, 1180))], fill="#B45309", width=3)
    draw_label_pill(d, 1245, 1095, "loglar (Trigger / FK'sız)", bg="#FEF3C7", fg="#B45309")
    draw_label_pill(d, 1145, 1045, "1..1")
    draw_label_pill(d, 1435, 1145, "0..*")

    # Tables
    draw_uml_table(d, 60, 140, 380, "public.roller", [
        ("PK", "rol_id", "SERIAL"),
        ("UQ", "rol_adi", "VARCHAR(20)"),
        ("", "aciklama", "VARCHAR(100)"),
    ])

    draw_uml_table(d, 740, 120, 490, "public.kullanicilar", [
        ("PK", "kullanici_id", "SERIAL"),
        ("FK", "rol_id", "INT -> roller"),
        ("", "ad, soyad", "VARCHAR(50)"),
        ("UQ", "eposta", "VARCHAR(100)"),
        ("", "sifre_hash", "VARCHAR(255) BCrypt"),
        ("", "telefon", "VARCHAR(15)"),
        ("", "aktif_mi", "BOOLEAN"),
        ("", "kayit_tarihi", "TIMESTAMP"),
    ])

    draw_uml_table(d, 1760, 130, 520, "public.bolgeler", [
        ("PK", "bolge_id", "SERIAL"),
        ("UQ", "bolge_adi, sehir", "VARCHAR(60/40)"),
        ("CK", "maks_kapasite", "INT (> 0)"),
        ("CK", "aktif_abone_sayisi", "INT (0..maks)"),
    ], methods=["+ trg_abonelik_durum_ve_log ile güncellenir"])

    draw_uml_table(d, 60, 620, 430, "public.yayin_paketleri", [
        ("PK", "paket_id", "SERIAL"),
        ("UQ", "paket_adi", "VARCHAR(100)"),
        ("CK", "yayin_turu", "GAZETE | DERGI | KUTU"),
        ("CK", "dagitim_periyodu", "GUNLUK | HAFTALIK | AYLIK"),
        ("CK", "abonelik_suresi_gun", "INT (> 0)"),
        ("CK", "ucret", "NUMERIC(10,2)"),
        ("", "aciklama", "TEXT"),
        ("", "aktif_mi", "BOOLEAN"),
    ])

    draw_uml_table(d, 740, 620, 490, "public.abonelikler", [
        ("PK", "abonelik_id", "SERIAL"),
        ("FK", "adres_id", "INT -> adresler"),
        ("FK", "paket_id", "INT -> yayin_paketleri"),
        ("FK", "onaylayan_id", "INT -> kullanicilar"),
        ("CK", "durum", "BEKLEMEDE | AKTIF | ..."),
        ("", "talep_tarihi", "TIMESTAMP"),
        ("CK", "baslangic_tarihi, bitis_tarihi", "DATE"),
        ("", "red_nedeni", "VARCHAR(200)"),
    ], methods=[
        "+ CALL sp_abonelik_talep_olustur(uid, aid, pid)",
        "+ CALL sp_abonelik_onayla(abid, yid, ok, neden)",
        "+ CALL sp_abonelik_iptal(abid, uid)",
        "+ CALL sp_suresi_dolanlari_guncelle()",
    ])

    draw_uml_table(d, 1760, 620, 520, "public.adresler", [
        ("PK", "adres_id", "SERIAL"),
        ("FK", "kullanici_id", "INT -> kullanicilar (CASCADE)"),
        ("FK", "bolge_id", "INT -> bolgeler (RESTRICT)"),
        ("", "adres_basligi", "VARCHAR(40)"),
        ("", "acik_adres", "VARCHAR(250)"),
        ("", "posta_kodu", "VARCHAR(10)"),
        ("UQ", "varsayilan_mi", "BOOLEAN (Partial UQ)"),
    ], methods=["+ trg_adres_bolge_koruma()"])

    draw_uml_table(d, 410, 1180, 460, "public.dagitim_kayitlari", [
        ("PK", "dagitim_id", "SERIAL"),
        ("FK", "abonelik_id", "INT -> abonelikler (CASCADE)"),
        ("", "dagitim_tarihi", "DATE"),
        ("CK", "teslim_durumu", "HAZIRLANIYOR | ..."),
        ("", "notlar", "VARCHAR(200)"),
    ], methods=["+ trg_dagitim_abonelik_kontrol()"])

    draw_uml_table(d, 1160, 1180, 470, "public.abonelik_loglari", [
        ("PK", "log_id", "SERIAL"),
        ("", "abonelik_id", "INT (FK yok / DELETE korunur)"),
        ("CK", "islem_tipi", "INSERT | UPDATE | DELETE"),
        ("", "eski_durum, yeni_durum", "VARCHAR(20)"),
        ("", "log_zamani", "TIMESTAMP"),
    ], methods=["+ REVOKE INSERT, UPDATE, DELETE FROM PUBLIC"])

    # Views summary card
    d.rounded_rectangle([1760, 1180, 2280, 1420], radius=8, fill="#F8FAFC", outline="#CBD5E1", width=2)
    d.text((1785, 1200), "SQL Rapor Görünümleri (VIEW)", fill="#0F172A", font=F_HDR)
    d.text((1785, 1242), "• vw_bolge_doluluk_raporu", fill="#0F766E", font=F_BODY_B)
    d.text((1805, 1268), "Bölge doluluk yüzdesi ve kalan kapasite", fill="#475569", font=F_SMALL)
    d.text((1785, 1304), "• vw_paket_bolge_dagilim_raporu", fill="#0F766E", font=F_BODY_B)
    d.text((1805, 1330), "Yayın paketlerinin bölgelere dağılımı", fill="#475569", font=F_SMALL)
    d.text((1785, 1366), "• vw_abonelik_detay", fill="#0F766E", font=F_BODY_B)
    d.text((1805, 1392), "Arayüz arama/listeleme birleşik görünümü", fill="#475569", font=F_SMALL)

    out = OUT_DIR / "guncel_uml_veritabani_diyagrami.png"
    img.save(out)
    print(f"Saved: {out}")


if __name__ == "__main__":
    generate_conceptual_er()
    generate_uml_diagram()
