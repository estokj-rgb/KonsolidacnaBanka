using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Aspose.Pdf;
using Aspose.Pdf.Text;

namespace Gradient.GScan.Konsolidacna.Plugin
{
    /// <summary>
    /// Vizualizácia UBL e-faktúry / dobropisu do PDF (Aspose.Pdf 7.0 – iba text na pevných pozíciách).
    /// </summary>
    public class UBLInvoicePdfGenerator
    {
        private const float PageWidth = 595f;   // A4
        private const float PageHeight = 842f;
        private const float Left = 40f;
        private const float Right = 555f;
        private const float Top = 800f;
        private const float Bottom = 50f;
        private const float MidColumn = 310f;

        private static readonly CultureInfo Sk = new CultureInfo("sk-SK");

        private Document document;
        private Page page;
        private TextBuilder builder;
        private Font font;
        private float y;

        /// <summary>
        /// Vygeneruje PDF z údajov faktúry. sourceFileName sa vypíše do päty (môže byť prázdny).
        /// </summary>
        public static byte[] Generate(UBLInvoiceData data, string sourceFileName)
        {
            // Konštruktor PDFGeneratorFromTemplate nastaví Aspose licenciu (bez nej má PDF "Evaluation Only").
            using (Indexer.GScanExtension.PDFGeneratorFromTemplate license = new Indexer.GScanExtension.PDFGeneratorFromTemplate())
            {
            }

            return new UBLInvoicePdfGenerator().Build(data, sourceFileName);
        }

        private byte[] Build(UBLInvoiceData d, string sourceFileName)
        {
            document = new Document();
            font = FontRepository.FindFont("Arial");
            NewPage();

            // --- hlavička
            Write(Left, y, d.IsCreditNote ? "DOBROPIS" : "FAKTÚRA", 18, true);
            WriteRight(Right, y, "č. " + d.CisloFaktury, 11, true);
            y -= 16;
            Write(Left, y, "Vizualizácia elektronického dokladu (UBL 2.1 / Peppol BIS Billing 3.0)" + (string.IsNullOrEmpty(d.TypDokladu) ? "" : ", typ dokladu " + d.TypDokladu), 8, false, Gray);
            y -= 10;
            Rule();

            // --- strany
            float top = y;
            float yLeft = PartyBlock(Left, top, "Dodávateľ", d.Dodavatel);
            float yRight = PartyBlock(MidColumn, top, "Odberateľ", d.Odberatel);
            y = Math.Min(yLeft, yRight) - 4;
            Rule();

            // --- dátumy a platba
            top = y;
            float yl = top, yr = top;
            yl = Field(Left, yl, "Dátum vystavenia:", Date(d.DatumVystavenia));
            yl = Field(Left, yl, "Dátum dodania:", Date(d.DatumDodania));
            yl = Field(Left, yl, "Dátum splatnosti:", Date(d.DatumSplatnosti), true);
            if (!string.IsNullOrEmpty(d.ReferenciaOdberatela) && d.ReferenciaOdberatela != d.CisloFaktury)
                yl = Field(Left, yl, "Referencia odberateľa:", d.ReferenciaOdberatela);
            if (!string.IsNullOrEmpty(d.CisloObjednavky))
                yl = Field(Left, yl, "Číslo objednávky:", d.CisloObjednavky);

            yr = Field(MidColumn, yr, "Spôsob úhrady:", d.SposobUhrady);
            yr = Field(MidColumn, yr, "IBAN:", FormatIban(d.IBAN), true);
            yr = Field(MidColumn, yr, "Variabilný symbol:", d.VariabilnySymbol, true);
            yr = Field(MidColumn, yr, "Mena:", d.Mena);

            y = Math.Min(yl, yr) - 4;
            Rule();

            // --- položky
            ItemsTable(d);

            // --- rekapitulácia DPH
            if (d.RekapitulaciaDPH.Count > 0)
            {
                EnsureSpace(30 + d.RekapitulaciaDPH.Count * 13);
                y -= 6;
                Write(Left, y, "Rekapitulácia DPH", 10, true);
                y -= 14;
                Write(Left, y, "Sadzba", 8, true, Gray);
                WriteRight(330, y, "Základ dane", 8, true, Gray);
                WriteRight(430, y, "DPH", 8, true, Gray);
                y -= 12;

                foreach (var t in d.RekapitulaciaDPH)
                {
                    string label = Num(t.Sadzba, "0.##") + " %" + (t.Kategoria != "S" && !string.IsNullOrEmpty(t.Kategoria) ? " (" + t.Kategoria + ")" : "");
                    Write(Left, y, label, 9);
                    WriteRight(330, y, Money(t.Zaklad), 9);
                    WriteRight(430, y, Money(t.DPH), 9);
                    y -= 12;

                    if (!string.IsNullOrEmpty(t.DovodOslobodenia))
                    {
                        foreach (string l in Wrap(t.DovodOslobodenia, 95))
                        {
                            Write(Left + 10, y, l, 8, false, Gray);
                            y -= 10;
                        }
                    }
                }
            }

            // --- súčty
            EnsureSpace(80);
            y -= 8;
            Rule();
            y = Total(y, "Spolu bez DPH:", d.SumaBezDPH, d.Mena, false);
            y = Total(y, "DPH:", d.SumaDPH, d.Mena, false);
            y = Total(y, "Spolu s DPH:", d.SumaSDPH, d.Mena, false);

            if (d.Zaplatene != 0)
                y = Total(y, "Zaplatené zálohy:", d.Zaplatene, d.Mena, false);

            y -= 2;
            y = Total(y, d.IsCreditNote ? "Na vrátenie:" : "Suma na úhradu:", d.SumaNaUhradu, d.Mena, true);

            // --- poznámka
            if (!string.IsNullOrEmpty(d.Poznamka))
            {
                y -= 10;
                EnsureSpace(30);
                Write(Left, y, "Poznámka", 10, true);
                y -= 13;

                foreach (string l in Wrap(d.Poznamka, 110))
                {
                    EnsureSpace(12);
                    Write(Left, y, l, 9);
                    y -= 11;
                }
            }

            // --- platobné podmienky (napr. „NEUHRÁDZAŤ – uhradené z exekúcie“)
            if (!string.IsNullOrEmpty(d.PlatobnePodmienky))
            {
                y -= 10;
                EnsureSpace(30);
                Write(Left, y, "Platobné podmienky", 10, true);
                y -= 13;

                foreach (string l in Wrap(d.PlatobnePodmienky, 110))
                {
                    EnsureSpace(12);
                    Write(Left, y, l, 9);
                    y -= 11;
                }
            }

            // --- päta na každej strane
            int pages = document.Pages.Count;

            for (int i = 1; i <= pages; i++)
            {
                TextBuilder tb = new TextBuilder(document.Pages[i]);
                string footer = "Strana " + i + " / " + pages + (string.IsNullOrEmpty(sourceFileName) ? "" : "   •   Zdroj: " + sourceFileName);
                AppendText(tb, Left, 30, footer, 7, false, Gray);
            }

            using (MemoryStream ms = new MemoryStream())
            {
                document.Save(ms);
                return ms.ToArray();
            }
        }

        #region bloky

        private float PartyBlock(float x, float yStart, string title, UBLParty p)
        {
            float yy = yStart;
            Write(x, yy, title, 10, true, Gray);
            yy -= 14;

            foreach (string l in Wrap(p.Nazov, 48))
            {
                Write(x, yy, l, 10, true);
                yy -= 12;
            }

            if (!string.IsNullOrEmpty(p.Ulica))
            {
                Write(x, yy, p.Ulica, 9);
                yy -= 11;
            }

            string city = (p.PSC + " " + p.Mesto).Trim();

            if (!string.IsNullOrEmpty(city) || !string.IsNullOrEmpty(p.Krajina))
            {
                Write(x, yy, city + (string.IsNullOrEmpty(p.Krajina) ? "" : (city.Length > 0 ? ", " : "") + p.Krajina), 9);
                yy -= 11;
            }

            yy -= 3;
            yy = Field(x, yy, "IČO:", p.ICO, true);
            yy = Field(x, yy, "DIČ:", p.DIC);
            yy = Field(x, yy, "IČ DPH:", p.ICDPH);
            yy = Field(x, yy, "Peppol ID:", p.PeppolID);
            yy = Field(x, yy, "E-mail:", p.Email);
            yy = Field(x, yy, "Telefón:", p.Telefon);

            return yy;
        }

        private float Field(float x, float yy, string label, string value, bool bold = false)
        {
            if (string.IsNullOrEmpty(value))
                return yy;

            Write(x, yy, label, 9, false, Gray);
            Write(x + 95, yy, value, 9, bold);
            return yy - 11;
        }

        private void ItemsTable(UBLInvoiceData d)
        {
            EnsureSpace(40);
            Write(Left, y, "Položky", 10, true);
            y -= 14;
            ItemsHeader();

            foreach (var line in d.Polozky)
            {
                List<string> name = Wrap(line.Nazov, 46);

                if (!string.IsNullOrEmpty(line.Popis) && line.Popis != line.Nazov)
                    name.AddRange(Wrap(line.Popis, 52).Select(s => "\u0001" + s));

                if (EnsureSpace(name.Count * 11 + 4))
                    ItemsHeader();

                Write(Left, y, line.Cislo, 9);
                WriteRight(330, y, Num(line.Mnozstvo, "#,##0.###"), 9);
                Write(336, y, line.Jednotka, 9);
                WriteRight(420, y, Money(line.JednotkovaCena), 9);
                WriteRight(465, y, Num(line.SadzbaDPH, "0.##") + " %", 9);
                WriteRight(Right, y, Money(line.SumaBezDPH), 9);

                foreach (string l in name)
                {
                    if (l.StartsWith("\u0001"))
                        Write(62, y, l.Substring(1), 8, false, Gray);
                    else
                        Write(62, y, l, 9);

                    y -= 11;
                }

                y -= 3;
            }

            Rule();
        }

        private void ItemsHeader()
        {
            Write(Left, y, "#", 8, true, Gray);
            Write(62, y, "Názov", 8, true, Gray);
            WriteRight(330, y, "Množstvo", 8, true, Gray);
            Write(336, y, "MJ", 8, true, Gray);
            WriteRight(420, y, "Jedn. cena", 8, true, Gray);
            WriteRight(465, y, "DPH", 8, true, Gray);
            WriteRight(Right, y, "Spolu bez DPH", 8, true, Gray);
            y -= 10;
            Rule();
        }

        private float Total(float yy, string label, decimal value, string currency, bool bold)
        {
            int size = bold ? 12 : 10;
            WriteRight(440, yy, label, size, bold);
            WriteRight(Right, yy, Money(value) + " " + currency, size, bold);
            return yy - (bold ? 16 : 13);
        }

        #endregion

        #region kreslenie

        private static System.Drawing.Color Gray
        {
            get { return System.Drawing.Color.FromArgb(102, 102, 102); }
        }

        private void NewPage()
        {
            page = document.Pages.Add();   // predvolene A4 (595 x 842)
            builder = new TextBuilder(page);
            y = Top;
        }

        /// <summary>Ak sa nezmestí výška h, založí novú stranu. Vráti true, ak sa strana zmenila.</summary>
        private bool EnsureSpace(float h)
        {
            if (y - h < Bottom)
            {
                NewPage();
                return true;
            }

            return false;
        }

        private void Rule()
        {
            // Aspose 7.0 nemá verejné kresliace operátory -> čiara z podčiarkovníkov
            // '_' v Arial 8pt ~ 4,45 pt -> 116 znakov ~ šírka Left..Right (515 pt)
            Write(Left, y + 6, new string('_', 116), 8, false, System.Drawing.Color.FromArgb(178, 178, 178));
            y -= 12;
        }

        private void Write(float x, float yy, string text, float size, bool bold = false, System.Drawing.Color? color = null)
        {
            AppendText(builder, x, yy, text, size, bold, color);
        }

        private void WriteRight(float xRight, float yy, string text, float size, bool bold = false, System.Drawing.Color? color = null)
        {
            Write(xRight - TextWidth(text, size, bold), yy, text, size, bold, color);
        }

        private void AppendText(TextBuilder tb, float x, float yy, string text, float size, bool bold, System.Drawing.Color? color)
        {
            if (string.IsNullOrEmpty(text))
                return;

            TextFragment tf = new TextFragment(text);
            tf.Position = new Position(x, yy);
            tf.TextState.Font = font;
            tf.TextState.FontSize = size;

            if (bold)
                tf.TextState.FontStyle = FontStyles.Bold;

            if (color.HasValue)
                tf.TextState.ForegroundColor = color.Value;

            tb.AppendText(tf);
        }

        /// <summary>Odhad šírky textu v Arial (Aspose 7.0 nevie text odmerať).</summary>
        private static float TextWidth(string text, float size, bool bold)
        {
            double w = 0;

            foreach (char c in text)
            {
                if (char.IsDigit(c)) w += 0.556;
                else if (c == ' ' || c == ' ' || c == ',' || c == '.') w += 0.278;
                else if (c == '%') w += 0.889;
                else if (char.IsUpper(c)) w += 0.667;
                else if ("ijlítľ".IndexOf(c) >= 0) w += 0.25;
                else if ("mwMW".IndexOf(c) >= 0) w += 0.833;
                else w += 0.52;
            }

            return (float)(w * size * (bold ? 1.05 : 1.0));
        }

        #endregion

        #region formát

        private static string Money(decimal v)
        {
            return v.ToString("#,##0.00", Sk);
        }

        private static string Num(decimal v, string format)
        {
            return v.ToString(format, Sk);
        }

        private static string Date(DateTime? d)
        {
            return d.HasValue ? d.Value.ToString("dd.MM.yyyy") : string.Empty;
        }

        private static string FormatIban(string iban)
        {
            if (string.IsNullOrEmpty(iban))
                return string.Empty;

            StringBuilder sb = new StringBuilder();

            for (int i = 0; i < iban.Length; i++)
            {
                if (i > 0 && i % 4 == 0)
                    sb.Append(' ');

                sb.Append(iban[i]);
            }

            return sb.ToString();
        }

        private static List<string> Wrap(string text, int maxChars)
        {
            List<string> lines = new List<string>();

            if (string.IsNullOrEmpty(text))
                return lines;

            string line = string.Empty;

            foreach (string word in text.Replace("\r", " ").Replace("\n", " ").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string w = word;

                while (w.Length > maxChars)
                {
                    if (line.Length > 0)
                    {
                        lines.Add(line);
                        line = string.Empty;
                    }

                    lines.Add(w.Substring(0, maxChars));
                    w = w.Substring(maxChars);
                }

                if (line.Length > 0 && line.Length + 1 + w.Length > maxChars)
                {
                    lines.Add(line);
                    line = w;
                }
                else
                {
                    line = line.Length > 0 ? line + " " + w : w;
                }
            }

            if (line.Length > 0)
                lines.Add(line);

            return lines;
        }

        #endregion
    }
}
