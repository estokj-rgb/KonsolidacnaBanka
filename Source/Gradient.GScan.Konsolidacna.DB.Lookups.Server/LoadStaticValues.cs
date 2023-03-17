using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Gradient.Services;
using Gradient.GScan.Konsolidacna.Plugin.DBLookups;
using GScanEnterprise.ViewModelSupport;
using Gradient.OCR.Data.Template;
using System.IO;
using Gradient.ObjectSerializer;
using GScanInterfaces;
using System.IO.Compression;
using Gradient.GScan.Konsolidacna.Plugin;

namespace Gradient.GScan.Konsolidacna.DB.Lookups.Server
{
    public class LoadStaticValues : IHostedService
    {
        static List<KeyValuePair<string, Dictionary<string, string>>> dovodZastaveniaMapping = new List<KeyValuePair<string, Dictionary<string, string>>>();
        static List<KeyValuePair<string, Dictionary<string, string>>> dovodZastavenia = new List<KeyValuePair<string, Dictionary<string, string>>>();
        static Dictionary<string, List<string>> dovodZastaveniaFxMapping = new Dictionary<string, List<string>>();

        static List<KeyValuePair<string, Dictionary<string, string>>> documentTypesMapping = new List<KeyValuePair<string, Dictionary<string, string>>>();
        static List<KeyValuePair<string, Dictionary<string, string>>> documentSubTypesMapping = new List<KeyValuePair<string, Dictionary<string, string>>>();

        static List<KeyValuePair<string, Dictionary<string, string>>> documentTypes = new List<KeyValuePair<string, Dictionary<string, string>>>();
        static List<KeyValuePair<string, Dictionary<string, string>>> documentSubTypes = new List<KeyValuePair<string, Dictionary<string, string>>>();
        
        static List<KeyValuePair<string, Dictionary<string, string>>> documentTypesPostupcovia = new List<KeyValuePair<string, Dictionary<string, string>>>();
        static List<KeyValuePair<string, Dictionary<string, string>>> documentSubTypesPostupcovia = new List<KeyValuePair<string, Dictionary<string, string>>>();

        static List<KeyValuePair<string, Dictionary<string, string>>> exekutori = new List<KeyValuePair<string, Dictionary<string, string>>>();
        static Dictionary<string, string> exekutoriVyhladavanie = new Dictionary<string, string>();
        static Dictionary<string, string> exekutoriVyhladavanieNoSpaces = new Dictionary<string, string>();
        static Dictionary<string, string> exekutoriVyhladavanieNoSpacesReversed = new Dictionary<string, string>();
        static List<KeyValuePair<string, Dictionary<string, string>>> ignoreWords = new List<KeyValuePair<string, Dictionary<string, string>>>();
        static List<KeyValuePair<string, Dictionary<string, string>>> sudniExekutoriIgnoreWords = new List<KeyValuePair<string, Dictionary<string, string>>>();

        static List<KeyValuePair<string, Dictionary<string, string>>> exekutoriDodavatelia = new List<KeyValuePair<string, Dictionary<string, string>>>();
        static Dictionary<string, string> exekutoriDodavateliaVyhladavanie = new Dictionary<string, string>();
        static Dictionary<string, string> exekutoriDodavateliaVyhladavanieNoSpaces = new Dictionary<string, string>();
        static Dictionary<string, string> exekutoriDodavateliaVyhladavanieNoSpacesReversed = new Dictionary<string, string>();

        static List<KeyValuePair<string, Dictionary<string, string>>> danoveUrady = new List<KeyValuePair<string, Dictionary<string, string>>>();
        static Dictionary<string, string> danoveUradyVyhladavanie = new Dictionary<string, string>();
        static Dictionary<string, string> danoveUradyVyhladavanieNoSpaces = new Dictionary<string, string>();

        static List<KeyValuePair<string, Dictionary<string, string>>> povinni = new List<KeyValuePair<string, Dictionary<string, string>>>();

        static Dictionary<string, string> povinniVyhladavaniePartnerNazov = new Dictionary<string, string>();
        static Dictionary<string, string> povinniVyhladavanieNoSpacesPartnerNazov = new Dictionary<string, string>();
        static Dictionary<string, string> povinniVyhladavanieNoSpacesReversedPartnerNazov = new Dictionary<string, string>();

        static Dictionary<string, string> povinniVyhladavanieMenoPriezvisko = new Dictionary<string, string>();

        static Dictionary<string, string> povinniVyhladavanieNoSpacesMenoPriezvisko = new Dictionary<string, string>();

        static Dictionary<string, string> povinniVyhladavanieNoSpacesReversedMenoPriezvisko = new Dictionary<string, string>();

        static Dictionary<string, string> povinniVyhladavanieMenoRodPriezvisko = new Dictionary<string, string>();
        static Dictionary<string, string> povinniVyhladavanieNoSpacesMenoRodPriezvisko = new Dictionary<string, string>();
        static Dictionary<string, string> povinniVyhladavanieNoSpacesReversedMenoRodPriezvisko = new Dictionary<string, string>();

        static Dictionary<string, string> exekutoriDodavateliaByIBANs = new Dictionary<string, string>();

        static List<KeyValuePair<string, Dictionary<string, string>>> sudy = new List<KeyValuePair<string, Dictionary<string, string>>>();
        static Dictionary<string, string> sudyVyhladavanie = new Dictionary<string, string>();
        static Dictionary<string, string> sudyVyhladavanieNoSpaces = new Dictionary<string, string>();
        static List<KeyValuePair<string, Dictionary<string, string>>> sudyIgnoreWords = new List<KeyValuePair<string, Dictionary<string, string>>>();

        static List<KeyValuePair<string, Dictionary<string, string>>> exekutorskeUrady = new List<KeyValuePair<string, Dictionary<string, string>>>();
        static Dictionary<string, string> exekutorskeUradyVyhladavanie = new Dictionary<string, string>();
        static Dictionary<string, string> exekutorskeUradyVyhladavanieNoSpaces = new Dictionary<string, string>();

        static Dictionary<string, List<string>> docTypeMapping = new Dictionary<string, List<string>>();
        static Dictionary<Tuple<string, string>, List<string>> subDocTypeMapping = new Dictionary<Tuple<string, string>, List<string>>();
        //static Dictionary<string, string> subDocTypeMapping = new Dictionary<string, string>();

        //static Dictionary<string, string> docTypeMappingExPrikaz = new Dictionary<string, string>();
        //static Dictionary<string, string> subDocTypeMappingExPrikaz = new Dictionary<string, string>();

        //static List<KeyValuePair<string, Dictionary<string, string>>> docTypes = new List<KeyValuePair<string, Dictionary<string, string>>>();
        //static List<KeyValuePair<string, Dictionary<string, string>>> docTypesExPrikaz = new List<KeyValuePair<string, Dictionary<string, string>>>();

        static List<KeyValuePair<string, Dictionary<string, string>>> exekucnaZnackaDlznici = new List<KeyValuePair<string, Dictionary<string, string>>>();
        static List<KeyValuePair<string, Dictionary<string, string>>> exekucnaZnackaExekutor = new List<KeyValuePair<string, Dictionary<string, string>>>();

        static bool dataLoaded = false;

        static string tableNamePovinni = "dbo.cis_dlznici INNER JOIN dbo.cis_fopo ON dbo.cis_dlznici.nb_fyzicka_osoba = dbo.cis_fopo.nb_partner_typ_id";

        static List<KeyValuePair<string, Dictionary<string, string>>> invoiceDocType = new List<KeyValuePair<string, Dictionary<string, string>>>();

        static public string OleDBConnectionString { get; set; }

        static public string OCRTemplatesPath { get; set; }

        static public string OCRGeyserConfiguration { get; set; }


        private String serviceName = String.Empty;

        #region IHostedService Members

        public void Initialize(ServiceHostContext context, string name, System.Configuration.NameValueConfigurationCollection parameters)
        {
            // load all db tables
            InitializeStaticDBData();
        }

        public string Name
        {
            get
            {
                return this.serviceName;
            }
            set
            {
                this.serviceName = value;
            }
        }

        public void StartService(ServiceHostContext context)
        {
        }

        private static void InitializeStaticDBData()
        {
            try
            {
                if (dataLoaded)
                {
                    return;
                }

                OleDBConnectionString = System.Configuration.ConfigurationManager.AppSettings["OleDBConnectionString"];

                OCRTemplatesPath = System.Configuration.ConfigurationManager.AppSettings["OCRTemplatesPath"];
                OCRGeyserConfiguration = System.Configuration.ConfigurationManager.AppSettings["OCRGeyserConfiguration"];

                dovodZastavenia = DBSupport.ReadStringTable("cis_dovod_zastavenia_exe", "id", -1, new List<string>() { "id", "dovod_zastavenia_exe" }, OleDBConnectionString, "id = id ORDER BY id");
                dovodZastaveniaMapping = DBSupport.ReadStringTable("cis_dovod_zastavenia_mapping", "id", -1, new List<string>() { "id", "id_dovod_zastavenia", "s_fulltext" }, OleDBConnectionString, string.Empty);

                documentTypes = DBSupport.ReadStringTable("[dbo].[v_cis_dokument]", "id", -1, "id_hlavny_dokument as id, hlavny_typ_dokumentu as dokument_typ", new List<string>() { "id", "dokument_typ" }, OleDBConnectionString, "[id_dokument_skupina] = 0 GROUP BY [id_hlavny_dokument], [hlavny_typ_dokumentu], [id_dokument_skupina] ORDER BY dokument_typ");
                documentSubTypes = DBSupport.ReadStringTable("[dbo].[v_cis_dokument]", "id_dokument", -1, new List<string>() { "id_dokument", "id_hlavny_dokument", "podtyp_dokumentu", "vec", "prideleny" }, OleDBConnectionString, "[id_dokument_skupina] = 0 ORDER BY podtyp_dokumentu");

                documentTypesMapping = DBSupport.ReadStringTable("cis_DocumentTypesMapping", "Id", -1, new List<string>() { "Id", "id_hlavny_dokument", "s_DocumentTypeMappingText" }, OleDBConnectionString, string.Empty);

                documentTypesPostupcovia = DBSupport.ReadStringTable("[dbo].[v_cis_dokument]", "id", -1, "id_hlavny_dokument as id, hlavny_typ_dokumentu as dokument_typ", new List<string>() { "id", "dokument_typ" }, OleDBConnectionString, "[id_dokument_skupina] = 1 GROUP BY [id_hlavny_dokument], [hlavny_typ_dokumentu], [id_dokument_skupina] ORDER BY dokument_typ");
                documentSubTypesPostupcovia = DBSupport.ReadStringTable("[dbo].[v_cis_dokument]", "id_dokument", -1, new List<string>() { "id_dokument", "id_hlavny_dokument", "podtyp_dokumentu", "vec", "prideleny" }, OleDBConnectionString, "[id_dokument_skupina] = 1 ORDER BY podtyp_dokumentu");
                
                foreach (var item in dovodZastaveniaMapping)
                {
                    //Dictionary<string, string> columns = item.Value;

                    string typeText = item.Value["s_fulltext"];
                    string id = item.Value["id"];
                    string idHlavnyDokument = item.Value["id_dovod_zastavenia"];

                    if (!string.IsNullOrEmpty(idHlavnyDokument))
                    {

                        string idDoc = idHlavnyDokument;

                        Dictionary<string, string> pharsesValidation = new Dictionary<string, string>();

                        if (!string.IsNullOrEmpty(typeText))
                        {
                            List<string> docTexts = null;

                            if (!dovodZastaveniaFxMapping.ContainsKey(idDoc))
                            {
                                docTexts = new List<string>();

                                dovodZastaveniaFxMapping.Add(idDoc, docTexts);
                            }
                            else
                            {
                                docTexts = dovodZastaveniaFxMapping[idDoc];
                            }

                            string[] parts = typeText.Split('|');

                            foreach (var part in parts)
                            {
                                if (!string.IsNullOrEmpty(part.Trim()))
                                {
                                    string tempText = TextSupport.RemoveDiacritics(part.ToLower().Trim().Trim(',').Trim('.').Trim(), false);

                                    if (!docTexts.Contains(tempText))
                                    {
                                        if (pharsesValidation.ContainsKey(tempText))
                                        {
                                            if (idDoc != pharsesValidation[tempText])
                                            {
                                                throw new Exception(string.Format("Phrase '{0}' is duplicit, documents: id_dovod_zastavenia: {1}, id_dovod_zastavenia: {2}", tempText, idDoc, pharsesValidation[tempText]));
                                            }
                                        }
                                        else
                                        {
                                            pharsesValidation.Add(tempText, idDoc);
                                        }

                                        docTexts.Add(tempText);
                                    }
                                }
                            }
                        }
                    }
                }


                foreach (var item in documentTypesMapping)
                {
                    //Dictionary<string, string> columns = item.Value;

                    string typeText = item.Value["s_DocumentTypeMappingText"];
                    string id = item.Value["Id"];
                    string idHlavnyDokument = item.Value["id_hlavny_dokument"];

                    if (!string.IsNullOrEmpty(idHlavnyDokument))
                    {

                        string idDoc = idHlavnyDokument;

                        Dictionary<string, string> pharsesValidation = new Dictionary<string, string>();

                        if (!string.IsNullOrEmpty(typeText))
                        {
                            List<string> docTexts = null;

                            if (!docTypeMapping.ContainsKey(idDoc))
                            {
                                docTexts = new List<string>();

                                docTypeMapping.Add(idDoc, docTexts);
                            }
                            else
                            {
                                docTexts = docTypeMapping[idDoc];
                            }

                            string[] parts = typeText.Split('|');

                            foreach (var part in parts)
                            {
                                if (!string.IsNullOrEmpty(part.Trim()))
                                {
                                    string tempText = TextSupport.RemoveDiacritics(part.ToLower().Trim().Trim(',').Trim('.').Trim(), false);

                                    if (!docTexts.Contains(tempText))
                                    {
                                        if (pharsesValidation.ContainsKey(tempText))
                                        {
                                            if (idDoc != pharsesValidation[tempText])
                                            {
                                                throw new Exception(string.Format("Phrase '{0}' is duplicit, documents: id_hlavny_dokument: {1}, id_hlavny_dokument: {2}", tempText, idDoc, pharsesValidation[tempText]));
                                            }
                                        }
                                        else
                                        {
                                            pharsesValidation.Add(tempText, idDoc);
                                        }

                                        docTexts.Add(tempText);
                                    }
                                }
                            }
                        }
                    }
                }

                documentSubTypesMapping = DBSupport.ReadStringTable("cis_DocumentSubTypesMapping", "Id", -1, new List<string>() { "Id", "id_dokument", "id_hlavny_dokument", "id_sub_dokument", /*"DocumentTypeMappingText", */"s_SubDocumentTypeMappingText" }, OleDBConnectionString, string.Empty);

                foreach (var item in documentSubTypesMapping)
                {
                    //Dictionary<string, string> columns = item.Value;

                    string subTypeText = item.Value["s_SubDocumentTypeMappingText"];
                    string id = item.Value["Id"];
                    string idHlavnyDokument = item.Value["id_hlavny_dokument"];
                    //string idSubDokument = item.Value["id_sub_dokument"];
                    string idDokument = item.Value["id_dokument"];

                    if (!string.IsNullOrEmpty(idHlavnyDokument) || !string.IsNullOrEmpty(idDokument))
                    {
                        Tuple<string, string> idDoc = new Tuple<string, string>(idHlavnyDokument, idDokument);

                        Dictionary<string, Tuple<string, string>> pharsesValidation = new Dictionary<string, Tuple<string, string>>();

                        if (!string.IsNullOrEmpty(subTypeText))
                        {
                            List<string> docTexts = null;

                            if (!subDocTypeMapping.ContainsKey(idDoc))
                            {
                                docTexts = new List<string>();

                                subDocTypeMapping.Add(idDoc, docTexts);
                            }
                            else
                            {
                                docTexts = subDocTypeMapping[idDoc];
                            }

                            string[] parts = subTypeText.Split('|');

                            foreach (var part in parts)
                            {
                                if (!string.IsNullOrEmpty(part.Trim()))
                                {
                                    string tempText = TextSupport.RemoveDiacritics(part.ToLower().Trim().Trim(',').Trim('.').Trim(), false);

                                    if (!docTexts.Contains(tempText))
                                    {
                                        if (pharsesValidation.ContainsKey(tempText))
                                        {
                                            if (CompareDocumentID(idDoc, pharsesValidation[tempText]))
                                            {
                                                throw new Exception(string.Format("Phrase '{0}' is duplicit, sub documents: id_hlavny_dokument: {1}, id_dokument: {2} & id_hlavny_dokument: {3}, id_dokument: {4}", tempText, idDoc.Item1, idDoc.Item2, pharsesValidation[tempText].Item1, pharsesValidation[tempText].Item2));
                                            }
                                        }
                                        else
                                        {
                                            pharsesValidation.Add(tempText, idDoc);
                                        }

                                        docTexts.Add(tempText);
                                    }
                                }
                            }
                        }
                    }
                }

                TransformOCRTemplates(OCRTemplatesPath, OCRGeyserConfiguration);

                exekutori = DBSupport.ReadStringTable("cis_dodavatelia", "nl_partner_id", -1, new List<string>() { "nl_partner_id", "s_partner_nazov", "typ_partnera", "s_ico", "s_ic_dph", "s_dic_2004", "s_kod_banky", "s_bankovy_ucet", "s_iban", "ni_partner_skupina_id", "ni_exekutorsky_urad_id" }, OleDBConnectionString, "ni_partner_skupina_id = 54 ORDER BY s_partner_nazov");
                ignoreWords = DBSupport.ReadStringTable("ExekutorIgnoreWords", "IgnoreWord", -1, new List<string>() { "IgnoreWord" }, OleDBConnectionString, string.Empty);
                sudniExekutoriIgnoreWords = DBSupport.ReadStringTable("ExekutorIgnoreWords", "IgnoreWord", -1, new List<string>() { "IgnoreWord" }, OleDBConnectionString, string.Empty);
                exekutoriVyhladavanie = DBSupport.CreateSearchDB(exekutori, sudniExekutoriIgnoreWords, "s_partner_nazov", "IgnoreWord", false);

                exekutoriVyhladavanieNoSpaces.Clear();
                exekutoriVyhladavanieNoSpacesReversed.Clear();

                foreach (var line in exekutoriVyhladavanie)
                {
                    string word = string.Empty;
                    string reverseWord = string.Empty;

                    string[] parts = line.Value.Split(' ');

                    int count = parts.Length;

                    for (int i = 0; i < count; i++)
                    {
                        word += parts[i];
                        reverseWord += parts[count - i - 1];
                    }

                    exekutoriVyhladavanieNoSpaces.Add(line.Key, word);
                    exekutoriVyhladavanieNoSpacesReversed.Add(line.Key, reverseWord);
                }

                exekutoriDodavatelia = DBSupport.ReadStringTable("cis_dodavatelia", "nl_partner_id", -1, new List<string>() { "nl_partner_id", "s_partner_nazov", "typ_partnera", "s_ico", "s_ic_dph", "s_dic_2004", "s_kod_banky", "s_bankovy_ucet", "s_iban", "ni_partner_skupina_id" }, OleDBConnectionString, "ni_partner_skupina_id = 70 OR ni_partner_skupina_id = 4 OR ni_partner_skupina_id = 69 ORDER BY s_partner_nazov");
                exekutoriDodavateliaVyhladavanie = DBSupport.CreateSearchDB(exekutoriDodavatelia, ignoreWords, "s_partner_nazov", "IgnoreWord", false);

                exekutoriDodavateliaVyhladavanieNoSpaces.Clear();
                exekutoriDodavateliaVyhladavanieNoSpacesReversed.Clear();

                // recount IBAN value
                foreach (var line in exekutoriDodavatelia)
                {
                    if (string.IsNullOrEmpty(line.Value["s_iban"]) && !string.IsNullOrEmpty(line.Value["s_kod_banky"]) && !string.IsNullOrEmpty(line.Value["s_bankovy_ucet"]))
                    {
                        string account = line.Value["s_bankovy_ucet"];
                        string bankCode = line.Value["s_kod_banky"];

                        string iban = DBSupport.GenerateSKK_IBANNumber(account.Replace(" ", ""), bankCode.Replace(" ", ""));

                        if (!string.IsNullOrEmpty(iban))
                        {
                            line.Value["s_iban"] = iban;
                        }
                    }

                    if (!string.IsNullOrEmpty(line.Value["s_iban"]))
                    {
                        line.Value["s_iban"] = line.Value["s_iban"].ToUpper();

                        if (!exekutoriDodavateliaByIBANs.ContainsKey(line.Value["s_iban"]))
                        {
                            exekutoriDodavateliaByIBANs.Add(line.Value["s_iban"], line.Key);
                        }
                    }
                }

                foreach (var line in exekutoriDodavateliaVyhladavanie)
                {
                    string word = string.Empty;
                    string reverseWord = string.Empty;

                    string[] parts = line.Value.Split(' ');

                    int count = parts.Length;

                    for (int i = 0; i < count; i++)
                    {
                        word += parts[i];
                        reverseWord += parts[count - i - 1];
                    }

                    exekutoriDodavateliaVyhladavanieNoSpaces.Add(line.Key, word);
                    exekutoriDodavateliaVyhladavanieNoSpacesReversed.Add(line.Key, reverseWord);
                }

                danoveUrady = DBSupport.ReadStringTable("cis_dodavatelia", "nl_partner_id", -1, new List<string>() { "nl_partner_id", "s_partner_nazov", "typ_partnera", "s_ico", "s_ic_dph", "s_dic_2004", "s_kod_banky", "s_bankovy_ucet", "s_iban", "ni_partner_skupina_id" }, OleDBConnectionString, "ni_partner_skupina_id = 68 ORDER BY s_partner_nazov");
                danoveUradyVyhladavanie = DBSupport.CreateSearchDB(danoveUrady, sudyIgnoreWords, "s_partner_nazov", "IgnoreWord", false);

                danoveUradyVyhladavanieNoSpaces.Clear();


                foreach (var line in danoveUradyVyhladavanie)
                {
                    string word = string.Empty;
                    string reverseWord = string.Empty;

                    string[] parts = line.Value.Split(' ');

                    int count = parts.Length;

                    for (int i = 0; i < count; i++)
                    {
                        word += parts[i];
                        reverseWord += parts[count - i - 1];
                    }

                    danoveUradyVyhladavanieNoSpaces.Add(line.Key, word);
                }

                povinni = DBSupport.ReadStringTable(tableNamePovinni, "dlznik_id", -1, new List<string>() { "dlznik_id", "ni_partner_skupina_id", "s_titul", "s_partner_nazov", "s_meno", "s_priezvisko", "s_rodne_priezvisko", "s_rc", "s_titul_za", "s_drc", "s_ico", "s_dic_2004", "s_ulica", "s_psc", "s_mesto", "s_stat_oznacenie", "s_iban", "s_kod_banky", "s_bankovy_ucet", "nl_zamestnanec_id", "nl_pravnik_id", "datum_upd", "fopo" }, OleDBConnectionString, "");

                {
                    // hladanie podla stlpca partner nazov

                    povinniVyhladavaniePartnerNazov = DBSupport.CreateSearchDB(povinni, ignoreWords, "s_partner_nazov", "IgnoreWord", false);

                    povinniVyhladavanieNoSpacesPartnerNazov.Clear();
                    povinniVyhladavanieNoSpacesReversedPartnerNazov.Clear();

                    foreach (var line in povinniVyhladavaniePartnerNazov)
                    {
                        string word = string.Empty;
                        string reverseWord = string.Empty;

                        string[] parts = line.Value.Split(' ');

                        int count = parts.Length;

                        for (int i = 0; i < count; i++)
                        {
                            word += parts[i];
                            reverseWord += parts[count - i - 1];
                        }

                        povinniVyhladavanieNoSpacesPartnerNazov.Add(line.Key, word);
                        povinniVyhladavanieNoSpacesReversedPartnerNazov.Add(line.Key, reverseWord);
                    }
                }

                {
                    // hladanie podla stlpca meno a priezvisko

                    povinniVyhladavanieMenoPriezvisko = DBSupport.CreateSearchDB(povinni, ignoreWords, "s_meno", "s_priezvisko", "IgnoreWord", false);

                    povinniVyhladavanieNoSpacesMenoPriezvisko.Clear();
                    povinniVyhladavanieNoSpacesReversedMenoPriezvisko.Clear();

                    foreach (var line in povinniVyhladavanieMenoPriezvisko)
                    {
                        string word = string.Empty;
                        string reverseWord = string.Empty;

                        string[] parts = line.Value.Split(' ');

                        int count = parts.Length;

                        for (int i = 0; i < count; i++)
                        {
                            word += parts[i];
                            reverseWord += parts[count - i - 1];
                        }

                        povinniVyhladavanieNoSpacesMenoPriezvisko.Add(line.Key, word);
                        povinniVyhladavanieNoSpacesReversedMenoPriezvisko.Add(line.Key, reverseWord);
                    }
                }

                {
                    // hladanie podla stlpca meno a rodne priezvisko

                    povinniVyhladavanieMenoRodPriezvisko = DBSupport.CreateSearchDB(povinni, ignoreWords, "s_meno", "s_rodne_priezvisko", "IgnoreWord", false);

                    povinniVyhladavanieNoSpacesMenoRodPriezvisko.Clear();
                    povinniVyhladavanieNoSpacesReversedMenoRodPriezvisko.Clear();

                    foreach (var line in povinniVyhladavanieMenoRodPriezvisko)
                    {
                        string word = string.Empty;
                        string reverseWord = string.Empty;

                        string[] parts = line.Value.Split(' ');

                        int count = parts.Length;

                        for (int i = 0; i < count; i++)
                        {
                            word += parts[i];
                            reverseWord += parts[count - i - 1];
                        }

                        povinniVyhladavanieNoSpacesMenoRodPriezvisko.Add(line.Key, word);
                        povinniVyhladavanieNoSpacesReversedMenoRodPriezvisko.Add(line.Key, reverseWord);
                    }
                }


                sudy = DBSupport.ReadStringTable("cis_sud", "SUBJ_ID", -1, new List<string>() { "SUBJ_ID", "SUBJ_Text", "SUBJ_Name" }, OleDBConnectionString, string.Empty);
                sudyIgnoreWords = new List<KeyValuePair<string, Dictionary<string, string>>>();
                sudyVyhladavanie = DBSupport.CreateSearchDB(sudy, sudyIgnoreWords, "SUBJ_Text", "IgnoreWord", false);
                sudyVyhladavanieNoSpaces = DBSupport.CreateSearchDB(sudy, sudyIgnoreWords, "SUBJ_Text", "IgnoreWord", true);

                exekutorskeUrady = DBSupport.ReadStringTable("cis_exekutorskyurad", "SUBJ_ID", -1, new List<string>() { "SUBJ_ID", "SUBJ_Text", "SUBJ_Name" }, OleDBConnectionString, string.Empty);
                exekutorskeUradyVyhladavanie = DBSupport.CreateSearchDB(exekutorskeUrady, sudyIgnoreWords, "SUBJ_Text", "IgnoreWord", false);
                exekutorskeUradyVyhladavanieNoSpaces = DBSupport.CreateSearchDB(exekutorskeUrady, sudyIgnoreWords, "SUBJ_Text", "IgnoreWord", true);

                exekucnaZnackaDlznici = DBSupport.ReadStringTable("cis_dlznik_exekutor_spisovaznacka", "dlznik_exekutor_id", -1, new List<string>() { "dlznik_exekutor_id", "idpu", "spisovaznackaex" }, OleDBConnectionString, "typ = 8 and spisovaznackaex <> '' and spisovaznackaex <> 'ex'");
                exekucnaZnackaExekutor = DBSupport.ReadStringTable("cis_dlznik_exekutor_spisovaznacka", "dlznik_exekutor_id", -1, new List<string>() { "dlznik_exekutor_id", "idpu", "spisovaznackaex" }, OleDBConnectionString, "typ = 16 and spisovaznackaex <> '' and spisovaznackaex <> 'ex'");

                invoiceDocType = DBSupport.ReadStringTable("cis_InvoiceTypes", "Id", -1, new List<string>() { "Id", "id_dokument", "Label", "HeaderReplaceText", "HeaderPrefix" }, OleDBConnectionString, "Disabled <> 1 ORDER BY Id");

                List<int> indexesToDelete = new List<int>();
                int countEx = exekucnaZnackaDlznici.Count;

                for (int i = 0; i < countEx; i++)
                {
                    var exZnacka = exekucnaZnackaDlznici[i];

                    exZnacka.Value["spisovaznackaex"] = FormatExZnacka(exZnacka.Value["spisovaznackaex"]);

                    if (string.IsNullOrEmpty(exZnacka.Value["spisovaznackaex"]))
                    {
                        indexesToDelete.Add(i);
                    }
                }

                indexesToDelete.Reverse();
                countEx = indexesToDelete.Count;

                for (int i = 0; i < countEx; i++)
                {
                    exekucnaZnackaDlznici.RemoveAt(indexesToDelete[i]);
                }

                indexesToDelete = new List<int>();
                countEx = exekucnaZnackaExekutor.Count;

                for (int i = 0; i < countEx; i++)
                {
                    var exZnacka = exekucnaZnackaExekutor[i];

                    exZnacka.Value["spisovaznackaex"] = FormatExZnacka(exZnacka.Value["spisovaznackaex"]);

                    if (string.IsNullOrEmpty(exZnacka.Value["spisovaznackaex"]))
                    {
                        indexesToDelete.Add(i);
                    }
                }

                indexesToDelete.Reverse();
                countEx = indexesToDelete.Count;

                for (int i = 0; i < countEx; i++)
                {
                    exekucnaZnackaExekutor.RemoveAt(indexesToDelete[i]);
                }

                //docTypes = DBSupport.ReadStringTable
                //    ("cis_dokument",
                //     "lDT_ID",
                //     -1,
                //     new List<string>() { "lDT_ID", "lDT_Title", "lDT_Description" },
                //     OleDBConnectionString,
                //     "lDT_ID >= 0 ORDER BY lDt_Description");

                //docTypesExPrikaz = DBSupport.ReadStringTable
                //    ("cis_exekucny_prikaz",
                //     "lLEDET_ID",
                //     -1,
                //     new List<string>() { "lLEDET_ID", "lLEDET_Desc" },
                //     OleDBConnectionString,
                //     "lLEDET_ID >= 0 ORDER BY lLEDET_Desc");

                dataLoaded = true;
            }
            catch (Exception ex)
            {
                DBSupport.LogError(ex, 1000);
                throw;
            }
        }

        private static bool CompareDocumentID(Tuple<string, string> id1, Tuple<string, string> id2)
        {
            return (id1.Item1 == id2.Item1 && id1.Item2 == id2.Item2);
        }

        public void StopService(ServiceHostContext context)
        {

        }

        static internal List<Plugin.DBLookups.DataRow> AdvanceFind(string searchText, SearchTypeAdvanceFind searchType)
        {
            List<KeyValuePair<Dictionary<string, string>, int>> allAlternatives = new List<KeyValuePair<Dictionary<string, string>, int>>();
            Dictionary<string, string> row = null;

            string columnIDName = string.Empty;

            switch (searchType)
            {
                case SearchTypeAdvanceFind.Exekutori:

                    columnIDName = "nl_partner_id";

                    row = DBSupport.AdvanceFindDBRowById(
                            searchText,
                            columnIDName,
                            exekutori,
                            ignoreWords,
                            exekutoriVyhladavanie,
                            exekutoriVyhladavanieNoSpaces,
                            exekutoriVyhladavanieNoSpacesReversed,
                            2,
                            3,
                            ref allAlternatives,
                            true);

                    break;
                case SearchTypeAdvanceFind.PovinnyPartnerNazov:

                    columnIDName = "dlznik_id";

                    row = DBSupport.AdvanceFindDBRowById(
                            searchText,
                            columnIDName,
                            povinni,
                            ignoreWords,
                            povinniVyhladavaniePartnerNazov,
                            povinniVyhladavanieNoSpacesPartnerNazov,
                            povinniVyhladavanieNoSpacesReversedPartnerNazov,
                            2,
                            3,
                            ref allAlternatives,
                            false);



                    break;
                case SearchTypeAdvanceFind.PovinnyMenoPriezvisko:

                    columnIDName = "dlznik_id";

                    row = DBSupport.AdvanceFindDBRowById(
                            searchText,
                            columnIDName,
                            povinni,
                            ignoreWords,
                            povinniVyhladavanieMenoPriezvisko,
                            povinniVyhladavanieNoSpacesMenoPriezvisko,
                            povinniVyhladavanieNoSpacesReversedMenoPriezvisko,
                            2,
                            3,
                            ref allAlternatives,
                            false);

                    break;
                case SearchTypeAdvanceFind.PovinnyMenoRodPriezvisko:

                    columnIDName = "dlznik_id";

                    row = DBSupport.AdvanceFindDBRowById(
                            searchText,
                            columnIDName,
                            povinni,
                            ignoreWords,
                            povinniVyhladavanieMenoRodPriezvisko,
                            povinniVyhladavanieNoSpacesMenoRodPriezvisko,
                            povinniVyhladavanieNoSpacesReversedMenoRodPriezvisko,
                            2,
                            3,
                            ref allAlternatives,
                            false);

                    break;
                case SearchTypeAdvanceFind.ExekutorskyUrad:

                    columnIDName = "SUBJ_ID";

                    row = DBSupport.FindDBRowByText(
                                searchText,
                                columnIDName,
                                exekutorskeUrady,
                                exekutorskeUradyVyhladavanieNoSpaces,
                                sudyIgnoreWords,
                                true,
                                3,
                                3,
                                ref allAlternatives,
                                false);

                    if (row == null)
                    {
                        row = DBSupport.FindDBRowByText(
                                    searchText,
                                    columnIDName,
                                    exekutorskeUrady,
                                    exekutorskeUradyVyhladavanie,
                                    sudyIgnoreWords,
                                    false,
                                    3,
                                    1,
                                    ref allAlternatives,
                                    false);
                    }

                    break;

                case SearchTypeAdvanceFind.Sud:

                    columnIDName = "SUBJ_ID";

                    row = DBSupport.FindDBRowByText(
                                searchText,
                                columnIDName,
                                sudy,
                                sudyVyhladavanieNoSpaces,
                                sudyIgnoreWords,
                                true,
                                3,
                                3,
                                ref allAlternatives,
                                false);

                    if (row == null)
                    {
                        row = DBSupport.FindDBRowByText(
                                            searchText,
                                            columnIDName,
                                            sudy,
                                            sudyVyhladavanie,
                                            sudyIgnoreWords,
                                            false,
                                            3,
                                            1,
                                            ref allAlternatives,
                                            false);
                    }

                    break;

                case SearchTypeAdvanceFind.PovinnyIDByEx:
                    {
                        string exToSearch = FormatExZnacka(searchText);

                        List<DataRow> exs = new List<DataRow>();

                        foreach (var znacka in exekucnaZnackaDlznici)
                        {
                            if (string.IsNullOrEmpty(exToSearch))
                            {
                                continue;
                            }

                            if (znacka.Value["spisovaznackaex"].Contains(exToSearch) || exToSearch.Contains(znacka.Value["spisovaznackaex"]))
                            {
                                DataRow rw = new DataRow()
                                {
                                    ID = znacka.Key
                                };

                                exs.Add(rw);

                                rw.Columns.Add("dlznik_exekutor_id");
                                rw.Columns.Add("idpu");
                                rw.Columns.Add("spisovaznackaex");

                                rw.Cells.Add(znacka.Value["dlznik_exekutor_id"]);
                                rw.Cells.Add(znacka.Value["idpu"]);
                                rw.Cells.Add(znacka.Value["spisovaznackaex"]);
                            }
                        }

                        return exs;
                    }

                case SearchTypeAdvanceFind.ExekutorIDByEx:
                    {
                        string exToSearch = FormatExZnacka(searchText);

                        List<DataRow> exs = new List<DataRow>();

                        foreach (var znacka in exekucnaZnackaExekutor)
                        {
                            if (string.IsNullOrEmpty(exToSearch))
                            {
                                continue;
                            }

                            if (znacka.Value["spisovaznackaex"].Contains(exToSearch) || exToSearch.Contains(znacka.Value["spisovaznackaex"]))
                            {
                                DataRow rw = new DataRow()
                                {
                                    ID = znacka.Key
                                };

                                exs.Add(rw);

                                rw.Columns.Add("dlznik_exekutor_id");
                                rw.Columns.Add("idpu");
                                rw.Columns.Add("spisovaznackaex");

                                rw.Cells.Add(znacka.Value["dlznik_exekutor_id"]);
                                rw.Cells.Add(znacka.Value["idpu"]);
                                rw.Cells.Add(znacka.Value["spisovaznackaex"]);
                            }
                        }

                        return exs;
                    }

                case SearchTypeAdvanceFind.DanovyUrad:

                    columnIDName = "nl_partner_id";

                    row = DBSupport.FindDBRowByText(
                                searchText,
                                columnIDName,
                                danoveUrady,
                                danoveUradyVyhladavanieNoSpaces,
                                sudyIgnoreWords,
                                true,
                                3,
                                3,
                                ref allAlternatives,
                                false);

                    if (row == null)
                    {
                        row = DBSupport.FindDBRowByText(
                                    searchText,
                                    columnIDName,
                                    danoveUrady,
                                    danoveUradyVyhladavanie,
                                    sudyIgnoreWords,
                                    false,
                                    3,
                                    1,
                                    ref allAlternatives,
                                    false);
                    }

                    break;

                default:
                    return new List<DataRow>();
            }

            if (row != null)
            {
                List<Plugin.DBLookups.DataRow> ret = new List<DataRow>();

                DataRow mainRow = TransformDBRowToDataRow(row, columnIDName);

                ret.Add(mainRow);

                if (mainRow != null && allAlternatives != null && allAlternatives.Count > 0)
                {
                    foreach (var alt in allAlternatives)
                    {
                        if (alt.Key != null && alt.Key[columnIDName] != null && !string.IsNullOrEmpty(alt.Key[columnIDName]))
                        {
                            DataRow newRow = TransformDBRowToDataRow(alt.Key, columnIDName);

                            if (mainRow.ID == newRow.ID)
                            {
                                mainRow.Columns.Add("Difference");
                                mainRow.Cells.Add(alt.Value.ToString());
                                continue;
                            }
                            else
                            {
                                newRow.Columns.Add("Difference");
                                newRow.Cells.Add(alt.Value.ToString());
                                ret.Add(newRow);
                            }
                        }
                    }
                }

                return ret;
            }
            else
            {
                return null;
            }
        }

        private static DataRow TransformDBRowToDataRow(Dictionary<string, string> row, string columnIDName)
        {
            Plugin.DBLookups.DataRow rowRet = new Plugin.DBLookups.DataRow();

            if (!string.IsNullOrEmpty(columnIDName))
            {
                rowRet.ID = row[columnIDName];
            }
            else
            {
                rowRet.ID = string.Empty;
            }

            foreach (var columnName in row.Keys)
            {
                rowRet.Columns.Add(columnName);
                rowRet.Cells.Add(row[columnName]);
            }

            return rowRet;
        }

        internal static string GetDbRowIdByText(List<Plugin.DBLookups.DataRow> tableData, string searchColumnName, string textToFind, ref Dictionary<Dictionary<string, string>, int> allAlternatives)
        {
            List<KeyValuePair<string, Dictionary<string, string>>> dbTable = new List<KeyValuePair<string, Dictionary<string, string>>>();

            foreach (var row in tableData)
            {
                Dictionary<string, string> rowData = new Dictionary<string, string>();

                foreach (var colName in row.Columns)
                {
                    if (!rowData.ContainsKey(colName))
                    {
                        rowData.Add(colName, row[colName]);
                    }
                }

                dbTable.Add(new KeyValuePair<string, Dictionary<string, string>>(row.ID, rowData));
            }

            Dictionary<string, string> selected = DBSupport.CreateSearchDB(dbTable, ignoreWords, DBSupport.ModifyInjectionCharacters(searchColumnName), "IgnoreWord", false);

            Dictionary<string, int> tempAlternatives = new Dictionary<string, int>();

            string retRow = DBSupport.FindDBValueByText(
                                    DBSupport.ModifyInjectionCharacters(textToFind),
                                    selected,
                                    ignoreWords,
                                    false,
                                    2,
                                    3,
                                    ref tempAlternatives,
                                    false);


            return retRow;
        }

        internal static string GetPartnerIdByIBAN(string iban)
        {
            if (exekutoriDodavateliaByIBANs.ContainsKey(iban))
            {
                return exekutoriDodavateliaByIBANs[iban];
            }
            else
            {
                return string.Empty;
            }
        }

        internal static List<string> GetPartnerIdaBySubIBAN(string subIban)
        {
            List<string> ids = new List<string>();
            string upperText = subIban.ToUpper();

            foreach (var ex in exekutoriDodavateliaByIBANs)
            {
                if (ex.Key.Contains(upperText))
                {
                    ids.Add(ex.Value);
                }
            }

            return ids;
        }

        internal static List<DataRow> GetAllData(SearchTypeGetAll searchType)
        {
            List<Plugin.DBLookups.DataRow> ret = new List<Plugin.DBLookups.DataRow>();

            List<KeyValuePair<string, Dictionary<string, string>>> data = null;

            switch (searchType)
            {
                case SearchTypeGetAll.DanoveUrady:
                    data = danoveUrady;
                    break;
                case SearchTypeGetAll.Exekutori:
                    data = exekutori;
                    break;
                case SearchTypeGetAll.DocumentTypes:
                    data = documentTypes;
                    break;
                case SearchTypeGetAll.SubDocumentTypes:
                    data = documentSubTypes;
                    break;
                case SearchTypeGetAll.DocumentTypesMapping:
                    data = documentTypesMapping;
                    break;
                case SearchTypeGetAll.SubDocumentTypesMapping:
                    data = documentSubTypesMapping;
                    break;
                case SearchTypeGetAll.Sudy:
                    data = sudy;
                    break;
                case SearchTypeGetAll.ExekutorskeUrady:
                    data = exekutorskeUrady;
                    break;
                case SearchTypeGetAll.DovodZastavenia:
                    data = dovodZastavenia;
                    break;
                case SearchTypeGetAll.DovodZastaveniaMapping:
                    data = dovodZastaveniaMapping;
                    break;
                case SearchTypeGetAll.SpisovaZnackaDlznik:
                    data = exekucnaZnackaDlznici;
                    break;
                case SearchTypeGetAll.SpisovaZnackaExekutor:
                    data = exekucnaZnackaExekutor;
                    break;
                case SearchTypeGetAll.InvoiceDocTypes:
                    data = invoiceDocType;
                    break;
                case SearchTypeGetAll.DocumentTypesPostupcovia:
                    data = documentTypesPostupcovia;
                    break;
                case SearchTypeGetAll.SubDocumentTypesPostupcovia:
                    data = documentSubTypesPostupcovia;
                    break;
                default:
                    break;
            }

            if (data != null)
            {
                foreach (var item in data)
                {
                    Plugin.DBLookups.DataRow row = new Plugin.DBLookups.DataRow();
                    row.ID = item.Key;

                    foreach (var columnName in item.Value.Keys)
                    {
                        row.Columns.Add(columnName);
                        row.Cells.Add(item.Value[columnName]);
                    }

                    ret.Add(row);
                }
            }

            return ret;
        }

        internal static DataRow GetPovinnyByID(string povinnyID)
        {
            DataRow ret = null;

            foreach (var povinny in povinni)
            {
                if (povinny.Key == povinnyID)
                {
                    ret = new DataRow();
                    ret.ID = povinnyID;

                    foreach (var columnName in povinny.Value.Keys)
                    {
                        ret.Columns.Add(columnName);
                        ret.Cells.Add(povinny.Value[columnName]);
                    }

                    break;
                }
            }

            return ret;
        }

        private static void TransformOCRTemplates(string oCRTemplatesPath, string oCRGeyserConfiguration)
        {
            StringBuilder phrasesText = new StringBuilder();

            foreach (var docType in docTypeMapping)
            {
                if (docType.Value != null)
                {
                    foreach (var phrase in docType.Value)
                    {
                        if (string.IsNullOrEmpty(phrase))
                        {
                            continue;
                        }

                        if (phrasesText.Length > 0)
                        {
                            phrasesText.Append('|');
                        }

                        phrasesText.Append(phrase);
                    }
                }
            }

            StringBuilder subPhrasesText = new StringBuilder();

            foreach (var docType in subDocTypeMapping)
            {
                if (docType.Value != null)
                {
                    foreach (var phrase in docType.Value)
                    {
                        if (string.IsNullOrEmpty(phrase))
                        {
                            continue;
                        }

                        if (subPhrasesText.Length > 0)
                        {
                            subPhrasesText.Append('|');
                        }

                        subPhrasesText.Append(phrase);
                    }
                }
            }

            StringBuilder dovodZastaveniaText = new StringBuilder();

            foreach (var dovodZastavenia in dovodZastaveniaFxMapping)
            {
                if (dovodZastavenia.Value != null)
                {
                    foreach (var phrase in dovodZastavenia.Value)
                    {
                        if (string.IsNullOrEmpty(phrase))
                        {
                            continue;
                        }

                        if (dovodZastaveniaText.Length > 0)
                        {
                            dovodZastaveniaText.Append('|');
                        }

                        dovodZastaveniaText.Append(phrase);
                    }
                }
            }

            string[] files = Directory.GetFiles(oCRTemplatesPath, "*.xml");

            foreach (var file in files)
            {
                try
                {
                    RecoData template = ObjectSerializer.ObjectSerializer.Load<RecoData>(file);

                    RecoItem refTypDokumentu = template["RefTypDokumentu"];

                    if (refTypDokumentu != null &&
                        refTypDokumentu.TextPhraseRegExExtendedProperties != null &&
                        !string.IsNullOrEmpty(refTypDokumentu.TextPhraseRegExExtendedProperties.MainFileName))
                    {
                        string dictionaryFilePath = Path.Combine(
                            oCRTemplatesPath,
                            "Phrases",
                            Path.GetFileNameWithoutExtension(refTypDokumentu.TextPhraseRegExExtendedProperties.MainFileName) + ".general.txt");


                        //if (File.Exists(dictionaryFilePath))
                        {
                            IOSupport.RepeatingSaveAllText(dictionaryFilePath, phrasesText.ToString());
                        }

                        if (File.Exists(oCRGeyserConfiguration))
                        {
                            using (ZipArchive zip = ZipFile.Open(oCRGeyserConfiguration, ZipArchiveMode.Update))
                            {
                                string dictionaryEntryName = Path.Combine("OCRTemplates", "konsolidacnaexekucie", "Phrases", Path.GetFileName(dictionaryFilePath));

                                ZipArchiveEntry oldEntry = null;

                                foreach (var entry in zip.Entries)
                                {
                                    if (entry.FullName.ToUpper() == dictionaryEntryName.ToUpper())
                                    {
                                        oldEntry = entry;
                                    }
                                }

                                if (oldEntry != null)
                                {
                                    oldEntry.Delete();
                                }

                                zip.CreateEntryFromFile(dictionaryFilePath, dictionaryEntryName, CompressionLevel.Optimal);
                            }
                        }
                    }

                    RecoItem refSubTypDokumentu = template["RefSubTypDokumentu"];

                    if (refSubTypDokumentu != null &&
                        refSubTypDokumentu.TextPhraseRegExExtendedProperties != null &&
                        !string.IsNullOrEmpty(refSubTypDokumentu.TextPhraseRegExExtendedProperties.MainFileName))
                    {
                        string dictionaryFilePath = Path.Combine(
                            oCRTemplatesPath,
                            "Phrases",
                            Path.GetFileNameWithoutExtension(refSubTypDokumentu.TextPhraseRegExExtendedProperties.MainFileName) + ".general.txt");


                        //if (File.Exists(dictionaryFilePath))
                        {
                            IOSupport.RepeatingSaveAllText(dictionaryFilePath, subPhrasesText.ToString());
                        }

                        if (File.Exists(oCRGeyserConfiguration))
                        {
                            using (ZipArchive zip = ZipFile.Open(oCRGeyserConfiguration, ZipArchiveMode.Update))
                            {
                                string dictionaryEntryName = Path.Combine("OCRTemplates", "konsolidacnaexekucie", "Phrases", Path.GetFileName(dictionaryFilePath));

                                ZipArchiveEntry oldEntry = null;

                                foreach (var entry in zip.Entries)
                                {
                                    if (entry.FullName.ToUpper() == dictionaryEntryName.ToUpper())
                                    {
                                        oldEntry = entry;
                                    }
                                }

                                if (oldEntry != null)
                                {
                                    oldEntry.Delete();
                                }

                                zip.CreateEntryFromFile(dictionaryFilePath, dictionaryEntryName, CompressionLevel.Optimal);
                            }
                        }
                    }

                    RecoItem dovodZastaveniaRef = template["RefDovodZastavenia"];

                    if (dovodZastaveniaRef != null &&
                        dovodZastaveniaRef.TextPhraseRegExExtendedProperties != null &&
                        !string.IsNullOrEmpty(dovodZastaveniaRef.TextPhraseRegExExtendedProperties.MainFileName))
                    {
                        string dictionaryFilePath = Path.Combine(
                            oCRTemplatesPath,
                            "Phrases",
                            Path.GetFileNameWithoutExtension(dovodZastaveniaRef.TextPhraseRegExExtendedProperties.MainFileName) + ".general.txt");


                        //if (File.Exists(dictionaryFilePath))
                        {
                            IOSupport.RepeatingSaveAllText(dictionaryFilePath, dovodZastaveniaText.ToString());
                        }

                        if (File.Exists(oCRGeyserConfiguration))
                        {
                            using (ZipArchive zip = ZipFile.Open(oCRGeyserConfiguration, ZipArchiveMode.Update))
                            {
                                string dictionaryEntryName = Path.Combine("OCRTemplates", "konsolidacnaexekucie", "Phrases", Path.GetFileName(dictionaryFilePath));

                                ZipArchiveEntry oldEntry = null;

                                foreach (var entry in zip.Entries)
                                {
                                    if (entry.FullName.ToUpper() == dictionaryEntryName.ToUpper())
                                    {
                                        oldEntry = entry;
                                    }
                                }

                                if (oldEntry != null)
                                {
                                    oldEntry.Delete();
                                }

                                zip.CreateEntryFromFile(dictionaryFilePath, dictionaryEntryName, CompressionLevel.Optimal);
                            }
                        }
                    }
                }
                catch
                {
                    // probably not template, just continue
                }
            }
        }

        private static string FormatExZnacka(string exZnacka)
        {
            string ret = exZnacka == null ? string.Empty : exZnacka.ToUpper().Replace(" ", "").Trim();

            for (int i = 0; i <= DateTime.Now.Year % 100; i++)
            {
                if (i != 20)
                {
                    ret = ret.Replace(string.Format("/{0:00}", i), string.Format("/{0:0000}", i + 2000));
                }
                else
                {
                    if (ret.EndsWith(string.Format("/{0:00}", i)))
                    {
                        ret = ret.Replace(string.Format("/{0:00}", i), string.Format("/{0:0000}", i + 2000));
                    }
                    else
                    {
                        ret = ret.Replace(string.Format("/{0:00}-", i), string.Format("/{0:0000}-", i + 2000));
                    }
                }
            }

            for (int i = 89; i <= 99; i++)
            {
                ret = ret.Replace(string.Format("/{0:00}", i), string.Format("/{0:0000}", i + 1900));
            }

            return ImporterXZEP.ValidateSpisovaZnackaEX(ret);
        }

        #endregion
    }
}
