using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml;

namespace Gradient.GScan.Konsolidacna.Plugin
{
    /// <summary>
    /// Údaje z UBL 2.1 e-faktúry / dobropisu (Peppol BIS Billing 3.0).
    /// </summary>
    public class UBLInvoiceData
    {
        public const string NsInvoice = "urn:oasis:names:specification:ubl:schema:xsd:Invoice-2";
        public const string NsCreditNote = "urn:oasis:names:specification:ubl:schema:xsd:CreditNote-2";
        public const string NsCac = "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2";
        public const string NsCbc = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";

        /// <summary>"Invoice" alebo "CreditNote"</summary>
        public string DocumentType { get; set; }

        public string CisloFaktury { get; set; }
        public string TypDokladu { get; set; }
        public DateTime? DatumVystavenia { get; set; }
        public DateTime? DatumSplatnosti { get; set; }
        public DateTime? DatumDodania { get; set; }
        public string Mena { get; set; }
        public string ReferenciaOdberatela { get; set; }
        public string CisloObjednavky { get; set; }
        public string Poznamka { get; set; }
        public string PlatobnePodmienky { get; set; }

        public UBLParty Dodavatel { get; set; }
        public UBLParty Odberatel { get; set; }

        public string IBAN { get; set; }
        public string VariabilnySymbol { get; set; }
        public string SposobUhrady { get; set; }

        public decimal SumaBezDPH { get; set; }
        public decimal SumaDPH { get; set; }
        public decimal SumaSDPH { get; set; }
        public decimal Zaplatene { get; set; }
        public decimal SumaNaUhradu { get; set; }

        public List<UBLTaxSubtotal> RekapitulaciaDPH { get; set; }
        public List<UBLInvoiceLine> Polozky { get; set; }

        public UBLInvoiceData()
        {
            DocumentType = string.Empty;
            CisloFaktury = string.Empty;
            TypDokladu = string.Empty;
            Mena = string.Empty;
            ReferenciaOdberatela = string.Empty;
            CisloObjednavky = string.Empty;
            Poznamka = string.Empty;
            PlatobnePodmienky = string.Empty;
            Dodavatel = new UBLParty();
            Odberatel = new UBLParty();
            IBAN = string.Empty;
            VariabilnySymbol = string.Empty;
            SposobUhrady = string.Empty;
            RekapitulaciaDPH = new List<UBLTaxSubtotal>();
            Polozky = new List<UBLInvoiceLine>();
        }

        public bool IsCreditNote
        {
            get { return DocumentType == "CreditNote"; }
        }

        /// <summary>
        /// Načíta UBL Invoice / CreditNote. Vráti null, ak XML nie je UBL faktúra / dobropis.
        /// </summary>
        public static UBLInvoiceData Parse(byte[] xmlBinaryData)
        {
            XmlDocument doc = new XmlDocument();

            using (MemoryStream ms = new MemoryStream(xmlBinaryData))
            {
                doc.Load(ms);
            }

            XmlElement root = doc.DocumentElement;

            if (root == null)
                return null;

            string docType;

            if (root.LocalName == "Invoice" && root.NamespaceURI == NsInvoice)
                docType = "Invoice";
            else if (root.LocalName == "CreditNote" && root.NamespaceURI == NsCreditNote)
                docType = "CreditNote";
            else
                return null;

            XmlNamespaceManager ns = new XmlNamespaceManager(doc.NameTable);
            ns.AddNamespace("cac", NsCac);
            ns.AddNamespace("cbc", NsCbc);

            UBLInvoiceData ret = new UBLInvoiceData();
            ret.DocumentType = docType;

            ret.CisloFaktury = Text(root, "cbc:ID", ns);
            ret.TypDokladu = docType == "Invoice" ? Text(root, "cbc:InvoiceTypeCode", ns) : Text(root, "cbc:CreditNoteTypeCode", ns);
            ret.DatumVystavenia = Date(root, "cbc:IssueDate", ns);
            ret.DatumSplatnosti = Date(root, "cbc:DueDate", ns) ?? Date(root, "cac:PaymentTerms/cbc:PaymentDueDate", ns) ?? Date(root, "cac:PaymentMeans/cbc:PaymentDueDate", ns);
            ret.DatumDodania = Date(root, "cac:Delivery/cbc:ActualDeliveryDate", ns) ?? Date(root, "cbc:TaxPointDate", ns);
            ret.Mena = Text(root, "cbc:DocumentCurrencyCode", ns);
            ret.ReferenciaOdberatela = Text(root, "cbc:BuyerReference", ns);
            ret.CisloObjednavky = Text(root, "cac:OrderReference/cbc:ID", ns);
            ret.Poznamka = string.Join(" ", root.SelectNodes("cbc:Note", ns).Cast<XmlNode>().Select(n => n.InnerText.Trim()).Where(s => s.Length > 0));
            ret.PlatobnePodmienky = string.Join(" ", root.SelectNodes("cac:PaymentTerms/cbc:Note", ns).Cast<XmlNode>().Select(n => n.InnerText.Trim()).Where(s => s.Length > 0));

            ret.Dodavatel = UBLParty.Parse(root.SelectSingleNode("cac:AccountingSupplierParty/cac:Party", ns), ns);
            ret.Odberatel = UBLParty.Parse(root.SelectSingleNode("cac:AccountingCustomerParty/cac:Party", ns), ns);

            XmlNode payment = root.SelectSingleNode("cac:PaymentMeans", ns);

            if (payment != null)
            {
                ret.IBAN = Text(payment, "cac:PayeeFinancialAccount/cbc:ID", ns).Replace(" ", "");
                ret.VariabilnySymbol = Text(payment, "cbc:PaymentID", ns);
                ret.SposobUhrady = PaymentMeansName(Text(payment, "cbc:PaymentMeansCode", ns));
            }

            XmlNode totals = root.SelectSingleNode("cac:LegalMonetaryTotal", ns);

            if (totals != null)
            {
                ret.SumaBezDPH = Dec(totals, "cbc:TaxExclusiveAmount", ns);
                ret.SumaSDPH = Dec(totals, "cbc:TaxInclusiveAmount", ns);
                ret.Zaplatene = Dec(totals, "cbc:PrepaidAmount", ns);
                ret.SumaNaUhradu = Dec(totals, "cbc:PayableAmount", ns);
            }

            // TaxTotal v mene dokladu (môže byť viac TaxTotal – jeden v mene DPH)
            foreach (XmlNode taxTotal in root.SelectNodes("cac:TaxTotal", ns))
            {
                XmlNode amount = taxTotal.SelectSingleNode("cbc:TaxAmount", ns);

                if (amount == null)
                    continue;

                string currency = amount.Attributes["currencyID"] != null ? amount.Attributes["currencyID"].Value : ret.Mena;

                if (!string.IsNullOrEmpty(ret.Mena) && currency != ret.Mena)
                    continue;

                ret.SumaDPH = ParseDec(amount.InnerText);

                foreach (XmlNode sub in taxTotal.SelectNodes("cac:TaxSubtotal", ns))
                {
                    ret.RekapitulaciaDPH.Add(new UBLTaxSubtotal()
                    {
                        Kategoria = Text(sub, "cac:TaxCategory/cbc:ID", ns),
                        Sadzba = Dec(sub, "cac:TaxCategory/cbc:Percent", ns),
                        Zaklad = Dec(sub, "cbc:TaxableAmount", ns),
                        DPH = Dec(sub, "cbc:TaxAmount", ns),
                        DovodOslobodenia = Text(sub, "cac:TaxCategory/cbc:TaxExemptionReason", ns)
                    });
                }

                break;
            }

            string lineName = docType == "Invoice" ? "cac:InvoiceLine" : "cac:CreditNoteLine";
            string qtyName = docType == "Invoice" ? "cbc:InvoicedQuantity" : "cbc:CreditedQuantity";

            foreach (XmlNode line in root.SelectNodes(lineName, ns))
            {
                XmlNode qty = line.SelectSingleNode(qtyName, ns);

                ret.Polozky.Add(new UBLInvoiceLine()
                {
                    Cislo = Text(line, "cbc:ID", ns),
                    Nazov = Text(line, "cac:Item/cbc:Name", ns),
                    Popis = Text(line, "cac:Item/cbc:Description", ns),
                    Mnozstvo = qty != null ? ParseDec(qty.InnerText) : 0,
                    Jednotka = qty != null && qty.Attributes["unitCode"] != null ? UnitName(qty.Attributes["unitCode"].Value) : string.Empty,
                    JednotkovaCena = Dec(line, "cac:Price/cbc:PriceAmount", ns),
                    SadzbaDPH = Dec(line, "cac:Item/cac:ClassifiedTaxCategory/cbc:Percent", ns),
                    SumaBezDPH = Dec(line, "cbc:LineExtensionAmount", ns)
                });
            }

            // dobropis: UBL uvádza sumy kladne (znamienko určuje typ dokladu) -> v GScane / exporte záporné ako pri papierovom dobropise
            if (ret.IsCreditNote)
            {
                ret.NegateAmounts();
            }

            return ret;
        }

        /// <summary>
        /// Otočí znamienko všetkých súm (súhrn, rekapitulácia DPH, jednotková cena a suma položiek). Množstvo a sadzby ostávajú.
        /// Ak dodávateľ poslal dobropis už so zápornou celkovou sumou, nechá sa bez zmeny (dobropis je v GScane vždy záporný).
        /// </summary>
        private void NegateAmounts()
        {
            decimal celkom = SumaSDPH != 0 ? SumaSDPH : (SumaBezDPH != 0 ? SumaBezDPH : SumaNaUhradu);

            if (celkom < 0)
            {
                return;
            }

            SumaBezDPH = -SumaBezDPH;
            SumaDPH = -SumaDPH;
            SumaSDPH = -SumaSDPH;
            Zaplatene = -Zaplatene;
            SumaNaUhradu = -SumaNaUhradu;

            foreach (UBLTaxSubtotal t in RekapitulaciaDPH)
            {
                t.Zaklad = -t.Zaklad;
                t.DPH = -t.DPH;
            }

            foreach (UBLInvoiceLine l in Polozky)
            {
                l.JednotkovaCena = -l.JednotkovaCena;
                l.SumaBezDPH = -l.SumaBezDPH;
            }
        }

        #region helpers

        internal static string Text(XmlNode node, string xpath, XmlNamespaceManager ns)
        {
            if (node == null)
                return string.Empty;

            XmlNode n = node.SelectSingleNode(xpath, ns);
            return n != null ? n.InnerText.Trim() : string.Empty;
        }

        private static DateTime? Date(XmlNode node, string xpath, XmlNamespaceManager ns)
        {
            string s = Text(node, xpath, ns);
            DateTime d;

            if (DateTime.TryParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d))
                return d;

            return null;
        }

        private static decimal Dec(XmlNode node, string xpath, XmlNamespaceManager ns)
        {
            return ParseDec(Text(node, xpath, ns));
        }

        private static decimal ParseDec(string s)
        {
            decimal d;

            if (decimal.TryParse((s ?? string.Empty).Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out d))
                return d;

            return 0;
        }

        private static string PaymentMeansName(string code)
        {
            switch (code)
            {
                case "10": return "Hotovosť";
                case "30": return "Prevodom";
                case "31": return "Prevodom (debet)";
                case "42": return "Prevodom na účet";
                case "48": return "Platobnou kartou";
                case "49": return "Inkasom";
                case "57": return "Trvalým príkazom";
                case "58": return "SEPA prevodom";
                case "59": return "SEPA inkasom";
                default: return code ?? string.Empty;
            }
        }

        private static string UnitName(string unitCode)
        {
            switch (unitCode)
            {
                case "H87":
                case "C62":
                case "EA": return "ks";
                case "HUR": return "hod";
                case "DAY": return "deň";
                case "MON": return "mes";
                case "KGM": return "kg";
                case "MTR": return "m";
                case "LTR": return "l";
                case "KWH": return "kWh";
                case "SET": return "súb";
                case "XPK":
                case "PK": return "bal";
                case "XBX": return "krab";
                case "PR": return "pár";
                case "MTK": return "m²";
                case "MTQ": return "m³";
                case "TNE": return "t";
                default: return unitCode;
            }
        }

        #endregion
    }

    public class UBLParty
    {
        public string Nazov { get; set; }
        public string ICO { get; set; }
        public string DIC { get; set; }
        public string ICDPH { get; set; }
        public string PeppolID { get; set; }
        public string Ulica { get; set; }
        public string Mesto { get; set; }
        public string PSC { get; set; }
        public string Krajina { get; set; }
        public string Email { get; set; }
        public string Telefon { get; set; }

        public UBLParty()
        {
            Nazov = string.Empty;
            ICO = string.Empty;
            DIC = string.Empty;
            ICDPH = string.Empty;
            PeppolID = string.Empty;
            Ulica = string.Empty;
            Mesto = string.Empty;
            PSC = string.Empty;
            Krajina = string.Empty;
            Email = string.Empty;
            Telefon = string.Empty;
        }

        internal static UBLParty Parse(XmlNode party, XmlNamespaceManager ns)
        {
            UBLParty p = new UBLParty();

            if (party == null)
                return p;

            p.Nazov = UBLInvoiceData.Text(party, "cac:PartyLegalEntity/cbc:RegistrationName", ns);

            if (string.IsNullOrEmpty(p.Nazov))
                p.Nazov = UBLInvoiceData.Text(party, "cac:PartyName/cbc:Name", ns);

            p.ICO = UBLInvoiceData.Text(party, "cac:PartyLegalEntity/cbc:CompanyID", ns);

            if (string.IsNullOrEmpty(p.ICO))
                p.ICO = UBLInvoiceData.Text(party, "cac:PartyIdentification/cbc:ID", ns);

            p.ICO = p.ICO.Replace(" ", "");

            foreach (XmlNode tax in party.SelectNodes("cac:PartyTaxScheme", ns))
            {
                string scheme = UBLInvoiceData.Text(tax, "cac:TaxScheme/cbc:ID", ns);
                string id = UBLInvoiceData.Text(tax, "cbc:CompanyID", ns).Replace(" ", "");

                if (scheme == "VAT" && string.IsNullOrEmpty(p.ICDPH))
                    p.ICDPH = id;
                else if (string.IsNullOrEmpty(p.DIC))
                    p.DIC = id;
            }

            // SK: DIČ = IČ DPH bez "SK"
            if (string.IsNullOrEmpty(p.DIC) && p.ICDPH.StartsWith("SK", StringComparison.OrdinalIgnoreCase))
                p.DIC = p.ICDPH.Substring(2);

            XmlNode endpoint = party.SelectSingleNode("cbc:EndpointID", ns);

            if (endpoint != null)
            {
                string scheme = endpoint.Attributes["schemeID"] != null ? endpoint.Attributes["schemeID"].Value : string.Empty;
                p.PeppolID = string.IsNullOrEmpty(scheme) ? endpoint.InnerText.Trim() : scheme + ":" + endpoint.InnerText.Trim();
            }

            p.Ulica = UBLInvoiceData.Text(party, "cac:PostalAddress/cbc:StreetName", ns);

            string additional = UBLInvoiceData.Text(party, "cac:PostalAddress/cbc:AdditionalStreetName", ns);

            if (!string.IsNullOrEmpty(additional))
                p.Ulica = (p.Ulica + ", " + additional).Trim(' ', ',');

            p.Mesto = UBLInvoiceData.Text(party, "cac:PostalAddress/cbc:CityName", ns);
            p.PSC = UBLInvoiceData.Text(party, "cac:PostalAddress/cbc:PostalZone", ns);
            p.Krajina = UBLInvoiceData.Text(party, "cac:PostalAddress/cac:Country/cbc:IdentificationCode", ns);
            p.Email = UBLInvoiceData.Text(party, "cac:Contact/cbc:ElectronicMail", ns);
            p.Telefon = UBLInvoiceData.Text(party, "cac:Contact/cbc:Telephone", ns);

            return p;
        }
    }

    public class UBLTaxSubtotal
    {
        public string Kategoria { get; set; }
        public decimal Sadzba { get; set; }
        public decimal Zaklad { get; set; }
        public decimal DPH { get; set; }
        public string DovodOslobodenia { get; set; }

        public UBLTaxSubtotal()
        {
            Kategoria = string.Empty;
            DovodOslobodenia = string.Empty;
        }
    }

    /// <summary>
    /// Rozpis rekapitulácie DPH UBL faktúry do skupín, ktoré pozná indexer / export:
    /// zvýšená sadzba (ZaD), znížená sadzba (ZnD), 0 % (Bez). Ostatné sadzby (napr. 19 %) sú v UnknownRates.
    /// </summary>
    public class UBLVatBreakdown
    {
        public decimal ZakladZaD { get; set; }
        public decimal DphZaD { get; set; }
        public decimal ZakladZnD { get; set; }
        public decimal DphZnD { get; set; }
        public decimal ZakladBez { get; set; }
        public List<decimal> UnknownRates { get; set; }

        public UBLVatBreakdown()
        {
            UnknownRates = new List<decimal>();
        }

        public static UBLVatBreakdown Compute(UBLInvoiceData d, decimal zvysenaDan, decimal znizenaDan)
        {
            UBLVatBreakdown b = new UBLVatBreakdown();

            foreach (var t in d.RekapitulaciaDPH)
            {
                if (t.Sadzba == zvysenaDan)
                {
                    b.ZakladZaD += t.Zaklad;
                    b.DphZaD += t.DPH;
                }
                else if (t.Sadzba == znizenaDan)
                {
                    b.ZakladZnD += t.Zaklad;
                    b.DphZnD += t.DPH;
                }
                else if (t.Sadzba == 0)
                {
                    b.ZakladBez += t.Zaklad;
                }
                else if (!b.UnknownRates.Contains(t.Sadzba))
                {
                    b.UnknownRates.Add(t.Sadzba);
                }
            }

            return b;
        }
    }

    public class UBLInvoiceLine
    {
        public string Cislo { get; set; }
        public string Nazov { get; set; }
        public string Popis { get; set; }
        public decimal Mnozstvo { get; set; }
        public string Jednotka { get; set; }
        public decimal JednotkovaCena { get; set; }
        public decimal SadzbaDPH { get; set; }
        public decimal SumaBezDPH { get; set; }

        public UBLInvoiceLine()
        {
            Cislo = string.Empty;
            Nazov = string.Empty;
            Popis = string.Empty;
            Jednotka = string.Empty;
        }
    }
}
