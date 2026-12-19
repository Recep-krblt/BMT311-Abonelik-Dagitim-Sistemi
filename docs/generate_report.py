import sys
from datetime import datetime, timezone
from pathlib import Path
from docx import Document
from docx.enum.table import WD_TABLE_ALIGNMENT, WD_ALIGN_VERTICAL
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.oxml import OxmlElement, parse_xml
from docx.oxml.ns import nsdecls, qn
from docx.shared import Cm, Inches, Pt, RGBColor

sys.stdout.reconfigure(encoding="utf-8", errors="replace")

ROOT = Path(__file__).resolve().parent
DIAGRAMS_DIR = ROOT / "diagrams"
SCREENSHOTS_DIR = ROOT / "screenshots"
OUT_DOCX = ROOT / "BMT311_Proje_Raporu.docx"

NAVY = RGBColor(19, 35, 58)
DARK = RGBColor(15, 23, 42)
MUTED = RGBColor(71, 85, 105)
BLACK = RGBColor(0, 0, 0)


def set_cell_shading(cell, fill_hex: str):
    shading = parse_xml(f'<w:shd {nsdecls("w")} w:fill="{fill_hex}"/>')
    cell._tc.get_or_add_tcPr().append(shading)


def set_table_borders(table, color="CBD5E1"):
    tblPr = table._tbl.tblPr
    borders = parse_xml(
        f'<w:tblBorders {nsdecls("w")}>'
        f'<w:top w:val="single" w:sz="6" w:space="0" w:color="{color}"/>'
        f'<w:bottom w:val="single" w:sz="6" w:space="0" w:color="{color}"/>'
        f'<w:insideH w:val="single" w:sz="4" w:space="0" w:color="{color}"/>'
        f'<w:left w:val="none"/><w:right w:val="none"/><w:insideV w:val="none"/>'
        f'</w:tblBorders>'
    )
    tblPr.append(borders)


def protect_table_rows(table):
    for idx, row in enumerate(table.rows):
        trPr = row._tr.get_or_add_trPr()
        for tag in ("cantSplit", "tblHeader"):
            for existing in trPr.findall(qn(f"w:{tag}")):
                trPr.remove(existing)
        trPr.append(OxmlElement("w:cantSplit"))
        if idx == 0:
            trPr.append(OxmlElement("w:tblHeader"))


def add_table_caption(doc: Document, caption: str):
    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.LEFT
    p.paragraph_format.keep_with_next = True
    p.paragraph_format.space_before = Pt(8)
    p.paragraph_format.space_after = Pt(3)
    r = p.add_run(caption)
    r.bold = True
    r.font.name = "Calibri"
    r.font.size = Pt(9.5)
    r.font.color.rgb = NAVY
    return p


def add_styled_table(doc: Document, headers: list[str], rows: list[list[str]], col_widths_cm: list[float] | None = None, caption: str | None = None):
    if caption:
        add_table_caption(doc, caption)
    table = doc.add_table(rows=1 + len(rows), cols=len(headers))
    table.alignment = WD_TABLE_ALIGNMENT.CENTER
    set_table_borders(table)

    for c_idx, h_text in enumerate(headers):
        cell = table.rows[0].cells[c_idx]
        set_cell_shading(cell, "13233A")
        cell.vertical_alignment = WD_ALIGN_VERTICAL.CENTER
        p = cell.paragraphs[0]
        p.alignment = WD_ALIGN_PARAGRAPH.LEFT
        p.paragraph_format.keep_with_next = True
        p.paragraph_format.space_before = Pt(3)
        p.paragraph_format.space_after = Pt(3)
        r = p.add_run(h_text)
        r.bold = True
        r.font.name = "Calibri"
        r.font.size = Pt(9.5)
        r.font.color.rgb = RGBColor(255, 255, 255)

    for r_idx, row_vals in enumerate(rows):
        bg = "F8FAFC" if r_idx % 2 == 1 else "FFFFFF"
        for c_idx, val in enumerate(row_vals):
            cell = table.rows[r_idx + 1].cells[c_idx]
            set_cell_shading(cell, bg)
            cell.vertical_alignment = WD_ALIGN_VERTICAL.CENTER
            p = cell.paragraphs[0]
            p.alignment = WD_ALIGN_PARAGRAPH.LEFT
            p.paragraph_format.space_before = Pt(2)
            p.paragraph_format.space_after = Pt(2)
            r = p.add_run(val)
            r.font.name = "Calibri"
            r.font.size = Pt(9)
            r.font.color.rgb = DARK

    if col_widths_cm:
        for row in table.rows:
            for c_idx, w in enumerate(col_widths_cm):
                row.cells[c_idx].width = Cm(w)

    protect_table_rows(table)
    sp = doc.add_paragraph()
    sp.paragraph_format.space_before = Pt(0)
    sp.paragraph_format.space_after = Pt(4)
    return table


def add_heading(doc: Document, text: str, level: int = 1):
    p = doc.add_paragraph(style=f"Heading {level}")
    p.paragraph_format.keep_with_next = True
    p.paragraph_format.space_before = Pt(14 if level == 1 else 10)
    p.paragraph_format.space_after = Pt(4)
    r = p.add_run(text)
    r.font.name = "Calibri"
    r.font.bold = True
    r.font.size = Pt(14 if level == 1 else (12 if level == 2 else 11))
    r.font.color.rgb = NAVY if level <= 2 else DARK
    return p


def add_body(doc: Document, text: str, bold_prefix: str | None = None):
    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.JUSTIFY
    p.paragraph_format.line_spacing = 1.15
    p.paragraph_format.space_after = Pt(6)
    if bold_prefix:
        rb = p.add_run(bold_prefix)
        rb.bold = True
        rb.font.name = "Calibri"
        rb.font.size = Pt(10.5)
        rb.font.color.rgb = DARK
    r = p.add_run(text)
    r.font.name = "Calibri"
    r.font.size = Pt(10.5)
    r.font.color.rgb = DARK
    return p


def add_bullet(doc: Document, bold_prefix: str, text: str):
    p = doc.add_paragraph(style="List Bullet")
    p.alignment = WD_ALIGN_PARAGRAPH.LEFT
    p.paragraph_format.line_spacing = 1.15
    p.paragraph_format.space_after = Pt(3)
    if bold_prefix:
        rb = p.add_run(bold_prefix)
        rb.bold = True
        rb.font.name = "Calibri"
        rb.font.size = Pt(10.5)
        rb.font.color.rgb = DARK
    r = p.add_run(text)
    r.font.name = "Calibri"
    r.font.size = Pt(10.5)
    r.font.color.rgb = DARK
    return p


def add_code_block(doc: Document, code: str):
    tbl = doc.add_table(rows=1, cols=1)
    tbl.alignment = WD_TABLE_ALIGNMENT.CENTER
    cell = tbl.rows[0].cells[0]
    set_cell_shading(cell, "F1F5F9")
    set_table_borders(tbl, "CBD5E1")
    for idx, line in enumerate(code.strip("\n").splitlines()):
        p = cell.paragraphs[0] if idx == 0 else cell.add_paragraph()
        p.alignment = WD_ALIGN_PARAGRAPH.LEFT
        p.paragraph_format.space_before = Pt(0)
        p.paragraph_format.space_after = Pt(0)
        p.paragraph_format.line_spacing = 1.05
        r = p.add_run(line)
        r.font.name = "Consolas"
        r.font.size = Pt(8.5)
        r.font.color.rgb = DARK
    protect_table_rows(tbl)
    sp = doc.add_paragraph()
    sp.paragraph_format.space_after = Pt(4)


def add_figure(doc: Document, img_path: Path, caption: str, width_cm: float = 16.0):
    if not img_path.exists():
        return
    p_img = doc.add_paragraph()
    p_img.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p_img.paragraph_format.keep_with_next = True
    p_img.paragraph_format.space_before = Pt(6)
    p_img.paragraph_format.space_after = Pt(3)
    p_img.add_run().add_picture(str(img_path), width=Cm(width_cm))

    p_cap = doc.add_paragraph()
    p_cap.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p_cap.paragraph_format.space_after = Pt(8)
    rc = p_cap.add_run(caption)
    rc.italic = True
    rc.font.name = "Calibri"
    rc.font.size = Pt(9.5)
    rc.font.color.rgb = MUTED


def add_page_number_footer(section):
    section.different_first_page_header_footer = True
    footer = section.footer
    p = footer.paragraphs[0]
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    r1 = p.add_run("Sayfa ")
    r1.font.name = "Calibri"
    r1.font.size = Pt(9)
    r1.font.color.rgb = MUTED

    fld = OxmlElement("w:fldSimple")
    fld.set(qn("w:instr"), "PAGE")
    p._p.append(fld)


def add_toc_field(doc: Document):
    add_heading(doc, "İÇİNDEKİLER", level=1)
    p = doc.add_paragraph()
    run = p.add_run()
    fldChar1 = parse_xml(r'<w:fldChar %s w:fldCharType="begin"/>' % nsdecls("w"))
    instrText = parse_xml(r'<w:instrText %s xml:space="preserve"> TOC \o "1-3" \h \z \u </w:instrText>' % nsdecls("w"))
    fldChar2 = parse_xml(r'<w:fldChar %s w:fldCharType="separate"/>' % nsdecls("w"))
    fldChar3 = parse_xml(r'<w:fldChar %s w:fldCharType="end"/>' % nsdecls("w"))
    run._r.append(fldChar1)
    run._r.append(instrText)
    run._r.append(fldChar2)
    run._r.append(fldChar3)
    p.paragraph_format.space_after = Pt(6)
    doc.add_page_break()


def build_report():
    doc = Document()
    sec = doc.sections[0]
    sec.page_width = Cm(21.0)
    sec.page_height = Cm(29.7)
    sec.top_margin = Cm(2.2)
    sec.bottom_margin = Cm(2.2)
    sec.left_margin = Cm(2.2)
    sec.right_margin = Cm(2.2)
    add_page_number_footer(sec)

    # Metadata hygiene
    now_utc = datetime.now(timezone.utc)
    doc.core_properties.title = "BMT-311 Proje Raporu - Bölgesel Kapasite ve Onay Yönetimli Abonelik & Dağıtım Sistemi"
    doc.core_properties.author = "Recep Karabulut, Nurmammet Nazarov"
    doc.core_properties.created = now_utc
    doc.core_properties.modified = now_utc

    # --- KAPAK ---
    logo_path = DIAGRAMS_DIR / "gazi_logo.png"
    if logo_path.exists():
        p_logo = doc.add_paragraph()
        p_logo.alignment = WD_ALIGN_PARAGRAPH.CENTER
        p_logo.paragraph_format.space_before = Pt(18)
        p_logo.paragraph_format.space_after = Pt(16)
        p_logo.add_run().add_picture(str(logo_path), width=Cm(5.0))

    cover_lines = [
        ("GAZİ ÜNİVERSİTESİ", 14, True, 4),
        ("TEKNOLOJİ FAKÜLTESİ", 14, True, 4),
        ("BİLGİSAYAR MÜHENDİSLİĞİ BÖLÜMÜ", 14, True, 28),
        ("BMT-311 VERİ TABANI YÖNETİM SİSTEMLERİ", 13, True, 6),
        ("2026-2027 GÜZ DÖNEMİ", 12, True, 6),
        ("PROJE RAPORU", 13, True, 24),
        ("Bölgesel Kapasite ve Onay Yönetimli Abonelik & Yayın/Kutu Dağıtım Sistemi", 13, True, 32),
        ("GRUP ÜYELERİ:", 11.5, True, 6),
        ("24181616068 – Recep Karabulut", 11.5, False, 4),
        ("23181616402 – Nurmammet Nazarov", 11.5, False, 4),
    ]
    for txt, sz, is_b, sa in cover_lines:
        p = doc.add_paragraph()
        p.alignment = WD_ALIGN_PARAGRAPH.CENTER
        p.paragraph_format.space_after = Pt(sa)
        r = p.add_run(txt)
        r.font.name = "Calibri"
        r.font.size = Pt(sz)
        r.bold = is_b
        r.font.color.rgb = BLACK

    doc.add_page_break()

    # --- İÇİNDEKİLER ---
    add_toc_field(doc)

    # --- 1. GİRİŞ ---
    add_heading(doc, "1. GİRİŞ", level=1)
    add_body(
        doc,
        "Basılı yayın ve periyodik kutu dağıtımı yapan işletmelerde abone taleplerinin kontrolsüz biçimde kabul edilmesi, "
        "dağıtım bölgelerinde kurye kapasitesinin aşılmasına ve teslimat aksamalarına yol açmaktadır. Geliştirilen Bölgesel "
        "Kapasite ve Onay Yönetimli Abonelik & Yayın/Kutu Dağıtım Sistemi, abone taleplerini bölge bazlı kota denetimiyle "
        "yönetici onayına bağlayarak dağıtım operasyonlarını tutarlı bir veritabanı mimarisi üzerinde takip eder [1]."
    )
    add_body(
        doc,
        "Projenin temel amacı, veritabanı bütünlüğünü uygulama koduna bırakmadan doğrudan PostgreSQL üzerinde kısıtlar, "
        "tetikleyiciler ve saklı yordamlar aracılığıyla garanti altına almaktır. Sistemin hedef kitlesini gazete, dergi ve "
        "tematik kutu dağıtımı yapan bölgesel dağıtım firmaları ile bu yayınlara düzenli abone olmak isteyen son kullanıcılar oluşturur."
    )
    add_body(
        doc,
        "https://github.com/Recep-krblt/BMT311-Abonelik-Dagitim-Sistemi",
        bold_prefix="GitHub Public Repo Adresi: "
    )

    add_heading(doc, "1.1. Projenin Özgün Değeri ve Farkımız", level=2)
    add_body(
        doc,
        "Sıradan abonelik veya gazete-dergi otomasyon projelerinde stok ve kapasite denetimi genellikle yalnızca arayüz "
        "katmanındaki koşullu ifadelere bırakılır; bu durum eşzamanlı işlemlerde kontenjan aşımına, adres değişiminde sayaç "
        "bozulmasına ve silinen kayıtlarda tarihçe kaybına yol açar. Bu projeyi benzer sistemlerden ayıran özgün değer "
        "aşağıdaki dört veritabanı güvencesidir:"
    )
    add_bullet(
        doc,
        "Satır Kilidiyle Yarış Korumalı Kapasite Yönetimi: ",
        "sp_abonelik_onayla yordamı abonelikler, adresler ve bolgeler satırlarını FOR UPDATE OF ab, a, b ile kilitleyerek aynı "
        "anda iki yöneticinin son kontenjanı aşmasını veya eşzamanlı adres taşınmasını veritabanı düzeyinde engeller."
    )
    add_bullet(
        doc,
        "Çift Yönlü ve Deadlocksuz Bölge Sayacı Senkronizasyonu: ",
        "trg_abonelik_durum_ve_log abonelik yaşam döngüsünü izlerken, trg_adres_bolge_koruma aktif aboneliği olan bir "
        "adres başka bölgeye taşındığında her iki bölgeyi artan bolge_id sırasıyla kilitleyip kapasiteyi aktarır."
    )
    add_bullet(
        doc,
        "Kurcalanamaz ve Silmeye Dayanıklı Denetim İzi: ",
        "abonelik_loglari tablosuna PUBLIC yazma yetkisi REVOKE ile kapatılmış, abonelik_id üzerinde sert FK tutulmayarak "
        "abonelik silinse dahi DELETE loglarının korunması sağlanmıştır."
    )
    add_bullet(
        doc,
        "Şema Düzeyinde IDOR ve Mükerrer Talep Engeli: ",
        "sp_abonelik_talep_olustur ve sp_abonelik_iptal adres/abonelik sahipliğini doğrular; kısmi UNIQUE indeksler ise "
        "aynı adrese aynı paket için çift aktif veya bekleyen talep açılmasını önler."
    )

    # --- 2. PROJE İÇERİĞİ ---
    add_heading(doc, "2. PROJE İÇERİĞİ", level=1)

    add_heading(doc, "2.1. PROJE TANITIMI", level=2)
    add_body(
        doc,
        "Sistemde Yönetici ve Abone olmak üzere iki yetki seviyesi bulunur. Abone rolündeki kullanıcılar kendi teslimat "
        "adreslerini tanımlayıp günlük, haftalık veya aylık yayın paketleri arasından arama yaparak abonelik talebi oluşturur. "
        "Oluşturulan talepler doğrudan aktifleşmez; bekleme kuyruğuna alınır ve yalnızca yetkili bir yönetici tarafından onaylandığında "
        "bölge kapasitesi uygunsa aktifleşir. Kapasitesi dolmuş bir bölge için gelen onay isteği veritabanı saklı yordamı tarafından "
        "satır kilidi altında reddedilir [1]."
    )
    add_body(
        doc,
        "Yönetim paneli üzerinden bölgeler, yayın paketleri, kullanıcılar, adresler, abonelikler ve dağıtım kayıtları "
        "(tarih, teslim durumu ve not dahil) için ekleme, listeleme, güncelleme, silme ve parametreli arama işlemleri "
        "gerçekleştirilir. Abonelik durumu her değiştiğinde tetikleyici mekanizması ilgili bölgenin aktif abone sayacını "
        "günceller ve değiştirilemeyen denetim günlüğüne kayıt düşer."
    )

    add_heading(doc, "2.2. PROJE TASARIM VE GELİŞTİRME AŞAMALARI", level=2)
    add_body(
        doc,
        "Geliştirme süreci veritabanı merkezli katmanlı mimari yaklaşımıyla yürütüldü. İlk aşamada varlık-ilişki sınırları "
        "belirlenerek 3NF şeması kuruldu; ikinci aşamada Npgsql sürücüsü üzerinden parametreli SQL sorguları ve saklı yordam "
        "çağrıları yazıldı; üçüncü aşamada ise rol bazlı ASP.NET Core MVC arayüzleri ve entegrasyon testleri tamamlandı [2, 3]."
    )
    add_body(
        doc,
        "Geliştirme sırasında karşılaşılan başlıca teknik problemler ve uygulanan çözümler aşağıda özetlenmiştir:"
    )
    add_bullet(
        doc,
        "Eşzamanlı Onay Yarışı (Race Condition): ",
        "İki yöneticinin aynı bölgedeki son boş kontenjanı aynı anda onaylaması veya adres bölgesinin taşınması riskini önlemek için "
        "sp_abonelik_onayla yordamında abonelikler, adresler ve bolgeler satırları FOR UPDATE OF ab, a, b ile kilitlendi [1]."
    )
    add_bullet(
        doc,
        "Adres Bölgesi Değişiminde Sayaç Kayması: ",
        "Aktif aboneliği bulunan bir adresin başka bir bölgeye taşınması durumunda yalnızca abonelikler tablosunu izleyen "
        "tetikleyicinin yetersiz kaldığı tespit edildi; adresler tablosuna eklenen trg_adres_bolge_koruma tetikleyicisi ile iki "
        "bölge artan bolge_id sırasıyla kilitlenerek deadlocksız kapasite aktarımı sağlandı."
    )
    add_bullet(
        doc,
        "Silme İşleminde Denetim İzi Kaybı: ",
        "Silinen aboneliklere ait durum geçmişinin kaybolmaması için abonelik_loglari tablosunda abonelik_id üzerinde sert "
        "yabancı anahtar kısıtı tutulmadı ve doğrudan yazma yetkisi PUBLIC rolünden REVOKE ile kaldırıldı."
    )

    add_body(
        doc,
        "Kapasite kontrolü ile onay ve durum loglama mekanizmasının çekirdek SQL yordamından (db/02_procedures_triggers.sql) "
        "alınan özet kesit aşağıda sunulmuştur; tam sürümde rol doğrulaması, boşluk kontrolleri ve satır kilidi sorgusunun "
        "tamamı yer almaktadır:"
    )
    add_code_block(
        doc,
        """-- Özet kesit: Tam sürüm db/02_procedures_triggers.sql dosyasındadır.
CREATE OR REPLACE PROCEDURE sp_abonelik_onayla(
    p_abonelik_id INT, p_yonetici_id INT, p_onayla BOOLEAN, p_red_nedeni VARCHAR DEFAULT NULL
) LANGUAGE plpgsql AS $$
BEGIN
    -- Yönetici yetkisi kontrolü + FOR UPDATE OF ab, a, b satır kilidi (özetlendi)
    IF p_onayla THEN
        IF v_aktif_abone >= v_maks_kapasite THEN
            RAISE EXCEPTION '% bölgesi dağıtım kapasitesi dolu (% / %).', v_bolge_adi, v_aktif_abone, v_maks_kapasite;
        END IF;
        UPDATE abonelikler SET durum = 'AKTIF', onaylayan_id = p_yonetici_id,
            baslangic_tarihi = CURRENT_DATE, bitis_tarihi = CURRENT_DATE + v_sure_gun
        WHERE abonelik_id = p_abonelik_id;
    ELSE
        UPDATE abonelikler SET durum = 'REDDEDILDI', onaylayan_id = p_yonetici_id,
            red_nedeni = COALESCE(NULLIF(TRIM(p_red_nedeni), ''), 'Yönetici tarafından reddedildi')
        WHERE abonelik_id = p_abonelik_id;
    END IF;
END; $$;"""
    )

    # En fazla 5 adet ekran görüntüsü
    shot_captions = {
        "01_giris_ekrani": "Giriş Ekranı",
        "02_yonetici_onay_paneli": "Yönetici Özeti ve Onay Kuyruğu",
        "03_bolgeler_crud": "Bölgeler Yönetimi (CRUD ve Arama)",
        "04_raporlar_ve_loglar": "Raporlar ve Trigger Denetim Logları",
        "05_abone_paket_katalogu": "Abone Yayın & Kutu Paket Kataloğu",
    }
    screenshots = sorted(SCREENSHOTS_DIR.glob("*.png"))[:5] if SCREENSHOTS_DIR.exists() else []
    if screenshots:
        for idx, shot in enumerate(screenshots, start=1):
            label = shot_captions.get(shot.stem, shot.stem.replace("_", " ").title())
            add_figure(doc, shot, f"Şekil {idx}: Uygulama Ekran Görüntüsü — {label}", width_cm=15.5)
    else:
        add_body(
            doc,
            "Not: Uygulama ekran görüntüleri canlı veritabanı doğrulaması sonrasında en fazla 5 adet olarak bu bölüme eklenecektir."
        )

    add_heading(doc, "2.3. KULLANILAN TEKNOLOJİLER", level=2)
    add_bullet(
        doc,
        "PostgreSQL 17: ",
        "Oracle DB ve PostgreSQL seçenekleri arasından açık kaynaklı olması, plpgsql saklı yordam ve tetikleyici desteği, "
        "kısmi benzersiz indeksler ve yüksek eşzamanlılık kilitleme özellikleri nedeniyle tercih edildi [1]."
    )
    add_bullet(
        doc,
        "C# ve .NET 9 ASP.NET Core MVC: ",
        "Zorunlu tutulan C#/Java dilleri arasından .NET 9 ekosistemi seçildi; MVC mimarisi hem Windows hem Linux/macOS "
        "ortamlarında ek kurulum gerektirmeden tarayıcı üzerinden erişilebilir rol panelleri sağladı [2]."
    )
    add_bullet(
        doc,
        "Npgsql 9.0.3 & Parametreli SQL: ",
        "ORM soyutlaması yerine doğrudan Npgsql kullanılarak tüm JOIN sorguları, görünümler ve CALL saklı yordam çağrıları "
        "parametreli biçimde çalıştırıldı ve SQL enjeksiyonu riski sıfırlandı [3, 4]."
    )
    add_bullet(
        doc,
        "BCrypt.Net-Next 4.2.0 & Çerez Kimlik Doğrulama: ",
        "Kullanıcı parolaları düz metin yerine workFactor=12 BCrypt özetiyle saklandı ve HttpOnly oturum çerezleriyle "
        "YONETICI/ABONE yetki ayrımı zorunlu kılındı [4, 5]."
    )

    # --- 3. VERİ TABANI TASARIM AŞAMALARI ---
    add_heading(doc, "3. VERİ TABANI TASARIM AŞAMALARI", level=1)

    # 3.1 Kavramsal Tasarım
    add_heading(doc, "3.1. Kavramsal Tasarım (Adım 1–4)", level=2)
    add_body(
        doc,
        "Kavramsal veritabanı tasarımı Connolly ve Begg tarafından tanımlanan Adım 1–4 metodolojisine göre yürütüldü [6]:"
    )
    add_bullet(
        doc,
        "Adım 1 — Varlık Tiplerinin Belirlenmesi: ",
        "Sistem gereksinimlerinden Roller, Kullanıcılar, Bölgeler, Adresler, Yayın Paketleri, Abonelikler, Dağıtım Kayıtları "
        "ve Abonelik Logları olmak üzere sekiz varlık belirlendi."
    )
    add_bullet(
        doc,
        "Adım 2 — İlişki Tiplerinin Belirlenmesi: ",
        "Roller kullanıcıları belirler; kullanıcılar teslimat adreslerini tanımlar; bölgeler adresleri kapsar; yayın paketleri "
        "aboneliklerde seçilir; yöneticiler abonelikleri onaylar; aktif abonelikler dağıtım kayıtları üretir ve durum "
        "değişimleri abonelik loglarına işlenir."
    )
    add_bullet(
        doc,
        "Adım 3 — İlişki ve Kardinalitelerin Bağlanması: ",
        "Roller–Kullanıcılar (1:N), Kullanıcılar–Adresler (1:N), Bölgeler–Adresler (1:N), Adresler–Abonelikler (1:N), "
        "Paketler–Abonelikler (1:N), Yönetici–Abonelikler (0..1:N) ve Abonelikler–Dağıtım Kayıtları (1:N) kardinaliteleri belirlendi."
    )
    add_bullet(
        doc,
        "Adım 4 — Öznitelikler ve Anahtarların Belirlenmesi: ",
        "Her varlık için yapay birincil anahtarlar ve eposta, rol_adi, paket_adi ile sehir+bolge_adi üzerinde aday benzersiz "
        "anahtarlar tanımlandı."
    )

    add_figure(
        doc,
        DIAGRAMS_DIR / "kavramsal_er_diyagrami.png",
        "Şekil 6: Kavramsal ER Diyagramı — Varlıklar, İlişkiler ve Kardinaliteler",
        width_cm=16.5
    )

    add_styled_table(
        doc,
        ["Tablo", "Alan Adı", "Veri Tipi", "Kısıtlar", "Açıklama"],
        [
            ["roller", "rol_id", "SERIAL", "PK", "Rol tekil kimliği"],
            ["roller", "rol_adi", "VARCHAR(20)", "NOT NULL, UNIQUE, TRIM>0", "YONETICI veya ABONE"],
            ["roller", "aciklama", "VARCHAR(100)", "NULL", "Rolün yetki açıklaması"],
            ["kullanicilar", "kullanici_id", "SERIAL", "PK", "Kullanıcı tekil kimliği"],
            ["kullanicilar", "rol_id", "INT", "NOT NULL, FK -> roller (RESTRICT)", "Atanan kullanıcı yetkisi"],
            ["kullanicilar", "ad", "VARCHAR(50)", "NOT NULL, TRIM>0", "Kullanıcı adı"],
            ["kullanicilar", "soyad", "VARCHAR(50)", "NOT NULL, TRIM>0", "Kullanıcı soyadı"],
            ["kullanicilar", "eposta", "VARCHAR(100)", "NOT NULL, UQ, LOWER(eposta) UQ, TRIM>0", "Büyük/küçük harf duyarsız giriş e-postası"],
            ["kullanicilar", "sifre_hash", "VARCHAR(255)", "NOT NULL", "BCrypt (workFactor=12) parola özeti"],
            ["kullanicilar", "telefon", "VARCHAR(15)", "NULL", "İletişim telefon numarası"],
            ["kullanicilar", "aktif_mi", "BOOLEAN", "NOT NULL, DEFAULT TRUE", "Hesap aktiflik durumu"],
            ["kullanicilar", "kayit_tarihi", "TIMESTAMP", "NOT NULL, DEFAULT NOW", "Kayıt oluşturulma zamanı"],
            ["bolgeler", "bolge_id", "SERIAL", "PK", "Dağıtım bölgesi kimliği"],
            ["bolgeler", "bolge_adi", "VARCHAR(60)", "NOT NULL, UQ(sehir, bolge_adi), TRIM>0", "Bölge / mahalle adı"],
            ["bolgeler", "sehir", "VARCHAR(40)", "NOT NULL, UQ(sehir, bolge_adi), TRIM>0", "Bölgenin bulunduğu il"],
            ["bolgeler", "maks_kapasite", "INT", "NOT NULL, CHECK (> 0)", "Bölge abone üst sınırı"],
            ["bolgeler", "aktif_abone_sayisi", "INT", "NOT NULL, DEFAULT 0, chk_bolgeler_kapasite", "Trigger ile tutulan aktif sayaç (0..maks)"],
            ["adresler", "adres_id", "SERIAL", "PK", "Teslimat adresi kimliği"],
            ["adresler", "kullanici_id", "INT", "NOT NULL, FK -> kullanicilar (CASCADE)", "Adresin sahibi olan kullanıcı"],
            ["adresler", "bolge_id", "INT", "NOT NULL, FK -> bolgeler (RESTRICT)", "Bağlı olunan dağıtım bölgesi"],
            ["adresler", "adres_basligi", "VARCHAR(40)", "NOT NULL, TRIM>0", "Kısa etiket (Ev, İş, Şube)"],
            ["adresler", "acik_adres", "VARCHAR(250)", "NOT NULL, TRIM>0", "Açık teslimat adresi"],
            ["adresler", "posta_kodu", "VARCHAR(10)", "NULL", "Teslimat posta kodu"],
            ["adresler", "varsayilan_mi", "BOOLEAN", "NOT NULL, DEFAULT FALSE, Partial UQ", "Kullanıcı başına en fazla tek varsayılan adres"],
            ["yayin_paketleri", "paket_id", "SERIAL", "PK", "Yayın veya kutu paketi kimliği"],
            ["yayin_paketleri", "paket_adi", "VARCHAR(100)", "NOT NULL, UNIQUE, TRIM>0", "Paket adı"],
            ["yayin_paketleri", "yayin_turu", "VARCHAR(20)", "NOT NULL, CHECK (GAZETE/DERGI/KUTU)", "Yayın kategorisi"],
            ["yayin_paketleri", "dagitim_periyodu", "VARCHAR(20)", "NOT NULL, CHECK (GUNLUK/HAFTALIK/AYLIK)", "Dağıtım sıklığı"],
            ["yayin_paketleri", "abonelik_suresi_gun", "INT", "NOT NULL, CHECK (> 0)", "Abonelik süresi (gün)"],
            ["yayin_paketleri", "ucret", "NUMERIC(10,2)", "NOT NULL, CHECK (>= 0)", "Paket bedeli (TL)"],
            ["yayin_paketleri", "aciklama", "TEXT", "NULL", "Paket içerik açıklaması"],
            ["yayin_paketleri", "aktif_mi", "BOOLEAN", "NOT NULL, DEFAULT TRUE", "Satışta / aktiflik durumu"],
            ["abonelikler", "abonelik_id", "SERIAL", "PK", "Abonelik talebi / sözleşme kimliği"],
            ["abonelikler", "adres_id", "INT", "NOT NULL, FK -> adresler (RESTRICT), Partial UQ", "Teslimat adresi"],
            ["abonelikler", "paket_id", "INT", "NOT NULL, FK -> yayin_paketleri (RESTRICT), Partial UQ", "Seçilen yayın/kutu paketi"],
            ["abonelikler", "onaylayan_id", "INT", "NULL, FK -> kullanicilar (RESTRICT)", "Onay/red işlemi yapan yönetici"],
            ["abonelikler", "durum", "VARCHAR(20)", "NOT NULL, DEFAULT 'BEKLEMEDE', CHECK (5 durum)", "BEKLEMEDE, AKTIF, REDDEDILDI, IPTAL, SURESI_DOLDU"],
            ["abonelikler", "talep_tarihi", "TIMESTAMP", "NOT NULL, DEFAULT NOW", "Talebin oluşturulma zamanı"],
            ["abonelikler", "baslangic_tarihi", "DATE", "NULL (AKTIF'te NOT NULL)", "Aktif abonelik başlangıç tarihi"],
            ["abonelikler", "bitis_tarihi", "DATE", "NULL, CHECK (bitis >= baslangic)", "Aktif abonelik bitiş tarihi"],
            ["abonelikler", "red_nedeni", "VARCHAR(200)", "NULL", "Yönetici red gerekçesi"],
            ["dagitim_kayitlari", "dagitim_id", "SERIAL", "PK", "Gönderi teslimat kaydı kimliği"],
            ["dagitim_kayitlari", "abonelik_id", "INT", "NOT NULL, FK -> abonelikler (CASCADE)", "Bağlı aktif abonelik"],
            ["dagitim_kayitlari", "dagitim_tarihi", "DATE", "NOT NULL, DEFAULT CURRENT_DATE", "Planlanan dağıtım tarihi"],
            ["dagitim_kayitlari", "teslim_durumu", "VARCHAR(20)", "NOT NULL, DEFAULT 'HAZIRLANIYOR', CHECK (4 durum)", "HAZIRLANIYOR, DAGITIMDA, TESLIM_EDILDI, IPTAL"],
            ["dagitim_kayitlari", "notlar", "VARCHAR(200)", "NULL", "Kurye / teslimat notu"],
            ["abonelik_loglari", "log_id", "SERIAL", "PK", "Denetim logu tekil kimliği"],
            ["abonelik_loglari", "abonelik_id", "INT", "NOT NULL (FK yok / DELETE korunur)", "İzlenen abonelik kimliği"],
            ["abonelik_loglari", "islem_tipi", "VARCHAR(10)", "NOT NULL, CHECK (INSERT/UPDATE/DELETE)", "Tetikleyici işlem türü"],
            ["abonelik_loglari", "eski_durum", "VARCHAR(20)", "NULL", "İşlem öncesi abonelik durumu"],
            ["abonelik_loglari", "yeni_durum", "VARCHAR(20)", "NULL", "İşlem sonrası abonelik durumu"],
            ["abonelik_loglari", "log_zamani", "TIMESTAMP", "NOT NULL, DEFAULT NOW", "Log kaydının oluşma zamanı"],
        ],
        col_widths_cm=[2.6, 3.3, 2.5, 4.4, 3.8],
        caption="Tablo 1: Veri Sözlüğü (Tüm 8 Tablo / 52 Sütun)"
    )

    # 3.2 Mantıksal Tasarım
    add_heading(doc, "3.2. Mantıksal Tasarım ve Normalleştirmeler (UNF–3NF)", level=2)
    add_body(
        doc,
        "Mantıksal modelde varlıklar güçlü ve zayıf tiplere ayrıldı, çoktan-çoğa ilişkiler ara tabloyla çözüldü ve tüm "
        "ilişki şemaları üçüncü normal forma kadar adım adım normalleştirildi:"
    )
    add_styled_table(
        doc,
        ["Varlık Adı", "Varlık Tipi", "İlişki / Bağımlılık Gerekçesi"],
        [
            ["roller, kullanicilar, bolgeler, yayin_paketleri", "Güçlü Varlık", "Kendi birincil anahtarlarıyla bağımsız var olabilen temel varlıklar"],
            ["adresler", "Zayıf / Bağımlı Varlık", "Bir kullanıcıya bağlıdır (ON DELETE CASCADE); kullanıcı olmadan anlam taşımaz"],
            ["abonelikler", "İlişkisel / Bağımlı Varlık", "Adresler ile Yayın Paketleri arasındaki N:M ilişkiyi 1:N ilişkilerine böler"],
            ["dagitim_kayitlari", "Zayıf Varlık", "Yalnızca aktif bir aboneliğe bağlı olarak üretilir (ON DELETE CASCADE)"],
            ["abonelik_loglari", "Denetim / Zayıf Varlık", "Abonelik yaşam döngüsünü izler; DELETE loglarını korumak için sert FK içermez"],
        ],
        col_widths_cm=[4.2, 3.6, 8.8],
        caption="Tablo 2: Mantıksal Varlık Tipleri ve Bağımlılık Gerekçeleri"
    )

    add_styled_table(
        doc,
        ["Aşama", "Giderilen Sorun", "İlişki Şeması Dönüşümü"],
        [
            [
                "UNF",
                "Tekrarlayan adres, paket ve teslimat grupları",
                "AbonelikSiparis(kullanici_id, ad, soyad, eposta, sifre_hash, telefon, aktif_mi, kayit_tarihi, rol_id, rol_adi, rol_aciklama, {adres_id, adres_basligi, acik_adres, posta_kodu, varsayilan_mi, bolge_id, sehir, bolge_adi, maks_kapasite}, {abonelik_id, onaylayan_id, durum, talep_tarihi, baslangic_tarihi, bitis_tarihi, red_nedeni, paket_id, paket_adi, yayin_turu, dagitim_periyodu, abonelik_suresi_gun, ucret, aciklama, paket_aktif_mi, {dagitim_id, dagitim_tarihi, teslim_durumu, notlar}})"
            ],
            [
                "1NF",
                "Tekrarlayan gruplar düzleştirildi; her hücre atomik",
                "SiparisSatir(abonelik_id, kullanici_id, ad, soyad, eposta, sifre_hash, telefon, aktif_mi, kayit_tarihi, rol_id, rol_adi, rol_aciklama, adres_id, adres_basligi, acik_adres, posta_kodu, varsayilan_mi, bolge_id, sehir, bolge_adi, maks_kapasite, paket_id, paket_adi, yayin_turu, dagitim_periyodu, abonelik_suresi_gun, ucret, aciklama, paket_aktif_mi, onaylayan_id, durum, talep_tarihi, baslangic_tarihi, bitis_tarihi, red_nedeni, dagitim_id, dagitim_tarihi, teslim_durumu, notlar)"
            ],
            [
                "2NF",
                "Bileşik anahtara kısmi bağımlılıklar ayrıldı (AdresBolge dahil)",
                "Kullanici(kullanici_id, rol_id, rol_adi, rol_aciklama, ad, soyad, eposta, sifre_hash, telefon, aktif_mi, kayit_tarihi); AdresBolge(adres_id, kullanici_id, adres_basligi, acik_adres, posta_kodu, varsayilan_mi, bolge_id, sehir, bolge_adi, maks_kapasite); Paket(paket_id, paket_adi, yayin_turu, dagitim_periyodu, abonelik_suresi_gun, ucret, aciklama, aktif_mi); Abonelik(abonelik_id, adres_id, paket_id, onaylayan_id, durum, talep_tarihi, baslangic_tarihi, bitis_tarihi, red_nedeni); Dagitim(dagitim_id, abonelik_id, dagitim_tarihi, teslim_durumu, notlar)"
            ],
            [
                "3NF",
                "Geçişli (transitif) bağımlılıklar ayrıldı: Kullanici -> roller + kullanicilar; AdresBolge -> bolgeler + adresler",
                "roller(rol_id, rol_adi, aciklama); kullanicilar(kullanici_id, rol_id, ...); bolgeler(bolge_id, bolge_adi, sehir, maks_kapasite, /aktif_abone_sayisi); adresler(adres_id, kullanici_id, bolge_id, ...); yayin_paketleri(paket_id, ...); abonelikler(abonelik_id, adres_id, paket_id, onaylayan_id, ...); dagitim_kayitlari(dagitim_id, abonelik_id, ...)"
            ],
        ],
        col_widths_cm=[1.4, 3.8, 11.4],
        caption="Tablo 3: Normalleştirme Adımları (UNF -> 1NF -> 2NF -> 3NF)"
    )
    add_body(
        doc,
        "Başlıca Fonksiyonel Bağımlılıklar: rol_id -> {rol_adi, aciklama}; kullanici_id -> {rol_id, ad, soyad, eposta, sifre_hash, "
        "telefon, aktif_mi, kayit_tarihi}; bolge_id -> {bolge_adi, sehir, maks_kapasite}; adres_id -> {kullanici_id, bolge_id, "
        "adres_basligi, acik_adres, posta_kodu, varsayilan_mi}; paket_id -> {paket_adi, yayin_turu, dagitim_periyodu, "
        "abonelik_suresi_gun, ucret, aciklama, aktif_mi}; abonelik_id -> {adres_id, paket_id, onaylayan_id, durum, talep_tarihi, "
        "baslangic_tarihi, bitis_tarihi, red_nedeni}; dagitim_id -> {abonelik_id, dagitim_tarihi, teslim_durumu, notlar}."
    )
    add_body(
        doc,
        "Not: abonelikler tablosunda bolge_id ayrıca tutulmayıp adres_id -> adresler.bolge_id üzerinden elde edildiği için "
        "geçişli bağımlılık yoktur. bolgeler.aktif_abone_sayisi alanı ise eşzamanlı kapasite kilidini ve O(1) doluluk "
        "kontrolünü sağlamak amacıyla trigger ile senkronize tutulan kontrollü türetilmiş niteliktir. abonelik_loglari(log_id, "
        "abonelik_id, islem_tipi, eski_durum, yeni_durum, log_zamani) tablosu ise UNF iş verisinin normalleştirilmesinden "
        "türetilmeyip mantıksal/fiziksel tasarım katmanında tetikleyici tabanlı denetim izi (audit log) tutmak amacıyla eklenen "
        "operasyonel bir tablodur; DELETE kayıtlarının korunması için abonelik_id üzerinde sert FK tanımlanmamıştır."
    )

    # 3.3 Fiziksel Tasarım
    add_heading(doc, "3.3. Fiziksel Tasarım (Adım 3–8)", level=2)
    add_bullet(
        doc,
        "Adım 3 — DBMS Veri Tiplerinin Belirlenmesi: ",
        "PostgreSQL 17 üzerinde otomatik artan anahtarlar için SERIAL, metinler için sınırlı VARCHAR, parasal ücretler için "
        "NUMERIC(10,2), zaman damgaları için TIMESTAMP ve DATE tipleri seçildi."
    )
    add_bullet(
        doc,
        "Adım 4 — İş Kuralları ve Türetilmiş Alanlar: ",
        "CHECK kısıtları ile tarih ve durum tutarlılığı, kısmi UNIQUE indeksler ile tek varsayılan adres ve mükerrer "
        "talep engeli, trg_abonelik_durum_ve_log ile türetilmiş abone sayacı korundu."
    )
    add_bullet(
        doc,
        "Adım 5 — Fiziksel İndeksleme: ",
        "Sık aranan ad/soyad, şehir/bölge, yayın türü, abonelik durumu ve yabancı anahtar sütunları üzerine B-Tree indeksler eklendi."
    )
    add_bullet(
        doc,
        "Adım 6 — Görünümler ve Saklı Yordamlar: ",
        "Raporlama için vw_bolge_doluluk_raporu, vw_paket_bolge_dagilim_raporu ve vw_abonelik_detay görünümleri; iş mantığı "
        "için dört saklı yordam oluşturuldu."
    )
    add_bullet(
        doc,
        "Adım 7 — Güvenlik Mekanizmaları: ",
        "BCrypt parola özetleme, SECURITY DEFINER SET search_path = public koruması ve abonelik_loglari üzerinde REVOKE uygulandı."
    )
    add_bullet(
        doc,
        "Adım 8 — İlk Verilerin Yüklenmesi: ",
        "04_seed.sql betiği ile toplam 98 başlangıç satırı yüklendi; mevcut veritabanları için ileri yönlü "
        "05_hardening_migration.sql migrasyon betiği hazırlandı."
    )
    add_styled_table(
        doc,
        ["Tablo Adı", "Sütun", "Temel Kısıt / İndeks Özeti", "Seed Kayıt"],
        [
            ["roller", "3", "PK, UNIQUE(rol_adi), TRIM>0", "2"],
            ["kullanicilar", "9", "PK, FK(rol_id), UNIQUE(eposta), uq_kullanicilar_eposta_lower", "12"],
            ["bolgeler", "5", "PK, UNIQUE(sehir, bolge_adi), chk_bolgeler_kapasite", "10"],
            ["adresler", "7", "PK, FK(CASCADE/RESTRICT), uq_adresler_varsayilan (Partial UQ)", "12"],
            ["yayin_paketleri", "8", "PK, UNIQUE(paket_adi), tur/periyot/süre/ücret CHECK", "10"],
            ["abonelikler", "9", "PK, 3 FK, tarih/durum CHECK, uq_abonelikler_aktif_bekleyen", "14"],
            ["dagitim_kayitlari", "5", "PK, FK(CASCADE), teslim_durumu CHECK, trg_dagitim_abonelik_kontrol", "12"],
            ["abonelik_loglari", "6", "PK, FK'sız (DELETE izi korunur), islem_tipi CHECK, REVOKE ALL", "26"],
        ],
        col_widths_cm=[3.4, 1.5, 9.7, 2.0],
        caption="Tablo 4: Fiziksel Şema Tablo, Kısıt ve Başlangıç Verisi Özeti"
    )
    add_code_block(
        doc,
        """CREATE TABLE abonelikler (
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
    CONSTRAINT chk_abonelik_tarih CHECK (bitis_tarihi IS NULL OR baslangic_tarihi IS NULL OR bitis_tarihi >= baslangic_tarihi),
    CONSTRAINT chk_abonelik_aktif_alanlar CHECK (durum <> 'AKTIF' OR (onaylayan_id IS NOT NULL AND baslangic_tarihi IS NOT NULL AND bitis_tarihi IS NOT NULL))
);
CREATE UNIQUE INDEX uq_abonelikler_aktif_bekleyen ON abonelikler (adres_id, paket_id) WHERE durum IN ('BEKLEMEDE', 'AKTIF');"""
    )

    # --- 4. GÜNCEL VERİTABANI VE UML DİYAGRAMI ---
    add_heading(doc, "4. GÜNCEL VERİTABANI VE UML DİYAGRAMI", level=1)
    add_body(
        doc,
        "Son durumda veritabanı sekiz tablo, üç rapor görünümü, üç tetikleyici ve dört saklı yordamdan oluşmaktadır. "
        "Tablolar arası ilişkiler, birincil/yabancı anahtarlar, kardinaliteler ve yordam metotları aşağıdaki UML diyagramında "
        "gösterilmiştir."
    )
    add_figure(
        doc,
        DIAGRAMS_DIR / "guncel_uml_veritabani_diyagrami.png",
        "Şekil 7: Güncel Veritabanı Şeması ve UML Sınıf / İlişki Diyagramı",
        width_cm=16.5
    )

    # --- 5. SONUÇ ---
    add_heading(doc, "5. SONUÇ", level=1)
    add_body(
        doc,
        "Geliştirilen Bölgesel Kapasite ve Onay Yönetimli Abonelik & Yayın/Kutu Dağıtım Sistemi; iki farklı kullanıcı yetkisi, "
        "BCrypt doğrulamalı giriş ekranı, tüm temel veri nesnelerinde tam CRUD ve arama yeteneği, tetikleyiciler, saklı yordamlar "
        "ve 3NF uyumlu ilişkisel tasarımıyla ders isterlerinin tamamını karşılamaktadır."
    )
    add_heading(doc, "5.1. Mevcut Projelerden Farkımız (Karşılaştırma)", level=2)
    add_styled_table(
        doc,
        ["Kriter", "Klasik Abonelik Projeleri", "Bu Projenin Özgün Yaklaşımı"],
        [
            ["Kapasite Kontrolü", "Yalnızca uygulama kodunda SELECT + IF kontrolü", "sp_abonelik_onayla içinde FOR UPDATE OF ab, a, b satır kilidi ve CHECK kısıtı"],
            ["Adres & Bölge İlişkisi", "Bölge bilgisi abonelikte tekrarlanır veya adres yok", "3NF uyumlu adresler tablosu + trg_adres_bolge_koruma ile otomatik kapasite aktarımı"],
            ["Denetim Logları", "ON DELETE CASCADE ile abonelik silinince log da silinir", "REVOKE + FK'sız abonelik_loglari sayesinde DELETE logları dahi korunur"],
            ["Mükerrer Talep & Tekil Adres", "Uygulama içi uyarıya bağlıdır", "Kısmi UNIQUE indeksler (WHERE durum IN ('BEKLEMEDE','AKTIF')) ile DB koruması"],
            ["Parola & Yetki Güvenliği", "Düz metin şifre veya yalnızca UI gizleme", "BCrypt (workFactor=12), Cookie RBAC ve DB yordamlarında IDOR sahiplik kontrolü"],
        ],
        col_widths_cm=[3.6, 5.4, 7.6],
        caption="Tablo 5: Mevcut Projeler ile Özgün Yaklaşımın Karşılaştırılması"
    )
    add_body(
        doc,
        "Sistem tekil bir PostgreSQL örneği üzerinde çalışacak biçimde tasarlanmış "
        "olup dağıtık mesaj kuyruğu veya çoklu şube replikasyonu içermez. Ödeme/fatura entegrasyonu, kurye için mobil saha "
        "uygulaması ve canlı konum takibi kapsam dışı bırakılmıştır; ayrıca süresi dolan aboneliklerin kapatılması şimdilik "
        "otomatik zamanlanmış görev yerine yönetici panelindeki düğme ile tetiklenmektedir.",
        bold_prefix="Projenin Eksi Yönleri ve Sınırlılıkları: "
    )
    add_body(
        doc,
        "Sistem yalnızca tek bir dağıtım bölgesinde veya kurye takibi gerektirmeyen "
        "küçük ölçekli bir işletmede kullanılacaksa dagitim_kayitlari tablosu ve teslimat durumu akışı kapsam dışına çıkarılabilir. "
        "Benzer biçimde her abonenin tek adresle çalıştığı senaryolarda varsayilan_mi bayrağı ile kısmi UNIQUE varsayılan adres "
        "indeksi kaldırılarak adres yönetimi sadeleştirilebilir.",
        bold_prefix="Sadeleştirme ve Çıkarılabilecek Kısımlar: "
    )
    add_body(
        doc,
        "İleriki aşamalarda kurye rolü, otomatik e-posta bildirimi ve zamanlanmış "
        "arka plan göreviyle süre sonu kapatma eklenebilir. Proje sürecinde PostgreSQL satır kilitleme mekanizmaları, çoklu "
        "tetikleyici senkronizasyonu ve parametreli Npgsql mimarisi konusunda kapsamlı mühendislik deneyimi kazanıldı.",
        bold_prefix="Geliştirilebilecek Yönler ve Kazanımlar: "
    )

    # --- 6. KAYNAKÇA ---
    add_heading(doc, "6. KAYNAKÇA", level=1)
    refs = [
        "PostgreSQL Global Development Group. PostgreSQL 17 Documentation: Triggers, PL/pgSQL and Explicit Locking. https://www.postgresql.org/docs/17/",
        "Microsoft Learn. ASP.NET Core MVC Overview & Cookie Authentication in .NET 9. https://learn.microsoft.com/aspnet/core/",
        "Npgsql Development Team. Npgsql — .NET Access to PostgreSQL Documentation. https://www.npgsql.org/doc/",
        "OWASP Foundation. SQL Injection Prevention & Password Storage Cheat Sheets. https://cheatsheetseries.owasp.org/",
        "BCrypt.Net-Next. Secure Password Hashing Library for .NET. https://github.com/BcryptNet/bcrypt.net",
        "Connolly, T., & Begg, C. Database Systems: A Practical Approach to Design, Implementation, and Management (6th ed.). Pearson.",
    ]
    for i, ref in enumerate(refs, start=1):
        p = doc.add_paragraph()
        p.alignment = WD_ALIGN_PARAGRAPH.JUSTIFY
        p.paragraph_format.keep_together = True
        p.paragraph_format.line_spacing = 1.0
        p.paragraph_format.space_after = Pt(2)
        pPr = p._p.get_or_add_pPr()
        ind = pPr.get_or_add_ind()
        ind.set(qn("w:left"), "426")
        ind.set(qn("w:hanging"), "142")
        r = p.add_run(f"[{i}]: {ref}")
        r.font.name = "Calibri"
        r.font.size = Pt(9.5)
        r.font.color.rgb = DARK

    doc.save(OUT_DOCX)
    print(f"Saved report: {OUT_DOCX}")


if __name__ == "__main__":
    build_report()
