using Indexer.GScanExtension;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GScanEnterprise.ViewModelSupport;
using GScanInterfaces;
using Indexer.GScanExtension.Export;
using Indexer.GScanExtension.ViewModel;
using Gradient.OCR.FreeText;
using System.Collections;
using System.Text.RegularExpressions;
using System.Xml;
using System.Globalization;
using System.Diagnostics;
using Gradient.GScan.Konsolidacna.Plugin.MisRegistratura;
using Gradient.GScan.Konsolidacna.Plugin.Registratura;
using Gradient.GScan.Konsolidacna.Plugin.MisSystem;
using Gradient.GScan.Konsolidacna.Plugin.DBLookups;
using System.Drawing;
using System.IO;
using Gradient.OCR.WCF.DocumentsStructure;
using Gradient.OCR.WCF.Processor;
using System.Windows.Threading;
using Indexer.GScanExtension.LearningMode;
using Gradient.OCR.Data.Result;
using Gradient.OCR.Data.FreeText;
using System.Windows;
using GScanEnterprise.Assets.Dialogs;
using Gradient.GScan.Konsolidacna.Plugin.ViewModel;
using Gradient.GScan.Konsolidacna.Plugin.View;
using System.Collections.ObjectModel;
using Gradient.GScan.Konsolidacna.Plugin.GScanWrapper;

namespace Gradient.GScan.Konsolidacna.Plugin
{

    // gswin64c.exe -dBATCH -dNOPAUSE -q -sDEVICE=pdfwrite -dPDFSETTINGS=/prepress -sOutputFile=out.pdf 1011998.pdf 1091999.pdf 1252012.pdf 1362000.pdf



    public class ExekucieDocPlugin : IValidator
    {
        Gradient.Invoice.Validation.Plugin.DocumentValidators.MainValidator invoiceDocumentPlugin = new Invoice.Validation.Plugin.DocumentValidators.MainValidator();

        bool enabledInvoicePlugin = false;

        string tableNamePovinni = "dbo.cis_dlznici INNER JOIN dbo.cis_fopo ON dbo.cis_dlznici.nb_fyzicka_osoba = dbo.cis_fopo.nb_partner_typ_id";

        static BatchObjectData currentConfiguration = null;

        static List<DataRow> exekutori = new List<DataRow>();

        static List<DataRow> dovodZastaveniaMapping = new List<DataRow>();
        static List<DataRow> dovodZastavenia = new List<DataRow>();
        static Dictionary<string, List<string>> dovodZastaveniaFxMapping = new Dictionary<string, List<string>>();

        static Dictionary<string, List<string>> docTypeMapping = new Dictionary<string, List<string>>();
        static Dictionary<Tuple<string, string>, List<string>> subDocTypeMapping = new Dictionary<Tuple<string, string>, List<string>>();

        static List<DataRow> documentTypesMapping = new List<DataRow>();
        static List<DataRow> documentSubTypesMapping = new List<DataRow>();

        static List<DataRow> documentTypes = new List<DataRow>();
        static List<DataRow> documentSubTypes = new List<DataRow>();

        static List<DataRow> documentTypesPostupcovia = new List<DataRow>();
        static List<DataRow> documentSubTypesPostupcovia = new List<DataRow>();

        static List<string> documentSubTypesPostupcoviaAll = new List<string>();

        static List<DataRow> sudy = new List<DataRow>();
        static List<DataRow> danoveUrady = new List<DataRow>();
        static List<DataRow> exekutorskeUrady = new List<DataRow>();

        static List<DataRow> invoiceDocTypes = new List<DataRow>();

        static Hashtable ibanConvertTable = null;

        ButtonItemViewModel lastMappedSearchBtn = null;
        ComboBoxItemViewModel lastMappedSearchBy = null;

        IndexerViewModel lastIndexer = null;

        bool modified = true;

        internal static List<DataRow> Exekutori
        {
            get
            {
                return exekutori;
            }
        }

        internal static List<DataRow> DocumentTypes
        {
            get
            {
                return documentTypes;
            }
        }


        internal static List<DataRow> DocumentSubTypes
        {
            get
            {
                return documentSubTypes;
            }
        }

        internal static List<DataRow> DocumentTypesPostupcovia
        {
            get
            {
                return documentTypesPostupcovia;
            }
        }


        internal static List<DataRow> DocumentSubTypesPostupcovia
        {
            get
            {
                return documentSubTypesPostupcovia;
            }
        }

        internal static List<DataRow> InvoiceDocTypes
        {
            get
            {
                return invoiceDocTypes;
            }
        }

        public bool AlwaysEnabled
        {
            get
            {
                return false;
            }
        }

        public BatchObjectData Configuration
        {
            set
            {
                invoiceDocumentPlugin.Configuration = value;

                ConfigureStaticVariables(value);
            }
        }

        internal static void ConfigureStaticVariables(BatchObjectData configuration)
        {
            try
            {
                if (currentConfiguration != null)
                {
                    return;
                }

                if (configuration != null && configuration.Profiles != null && configuration.Profiles.Count > 0)
                {
                    exekutori = BatchPlugin.GetAllData(SearchTypeGetAll.Exekutori);

                    sudy = BatchPlugin.GetAllData(SearchTypeGetAll.Sudy);
                    danoveUrady = BatchPlugin.GetAllData(SearchTypeGetAll.DanoveUrady);
                    exekutorskeUrady = BatchPlugin.GetAllData(SearchTypeGetAll.ExekutorskeUrady);

                    documentTypes = BatchPlugin.GetAllData(SearchTypeGetAll.DocumentTypes);
                    documentSubTypes = BatchPlugin.GetAllData(SearchTypeGetAll.SubDocumentTypes);

                    documentTypesPostupcovia = BatchPlugin.GetAllData(SearchTypeGetAll.DocumentTypesPostupcovia);
                    documentSubTypesPostupcovia = BatchPlugin.GetAllData(SearchTypeGetAll.SubDocumentTypesPostupcovia);

                    dovodZastavenia = BatchPlugin.GetAllData(SearchTypeGetAll.DovodZastavenia);
                    dovodZastaveniaMapping = BatchPlugin.GetAllData(SearchTypeGetAll.DovodZastaveniaMapping);

                    documentTypesMapping = BatchPlugin.GetAllData(SearchTypeGetAll.DocumentTypesMapping);
                    documentSubTypesMapping = BatchPlugin.GetAllData(SearchTypeGetAll.SubDocumentTypesMapping);

                    invoiceDocTypes = BatchPlugin.GetAllData(SearchTypeGetAll.InvoiceDocTypes);

                    foreach (var item in dovodZastaveniaMapping)
                    {
                        string typeText = item["s_fulltext"];
                        string id = item["id"];
                        string idHlavnyDokument = item["id_dovod_zastavenia"];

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
                        string typeText = item["s_DocumentTypeMappingText"];
                        string id = item["Id"];
                        string idHlavnyDokument = item["id_hlavny_dokument"];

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

                    foreach (var item in documentSubTypesMapping)
                    {
                        string subTypeText = item["s_SubDocumentTypeMappingText"];
                        //string id = item["Id"];
                        string idHlavnyDokument = item["id_hlavny_dokument"];
                        //string idSubDokument = item.Value["id_sub_dokument"];
                        string idDokument = item["id_dokument"];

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

                    List<string> postupcoviaIDs = new List<string>();

                    foreach (var item in documentSubTypesPostupcovia)
                    {
                        postupcoviaIDs.Add(item.ID);
                    }

                    Dictionary<string, List<string>> postupcoviaMappingSubStrings = new Dictionary<string, List<string>>();

                    foreach (var item in documentSubTypesMapping)
                    {
                        string subTypeText = item["s_SubDocumentTypeMappingText"];
                        //string id = item["Id"];
                        string idHlavnyDokument = item["id_hlavny_dokument"];
                        //string idSubDokument = item.Value["id_sub_dokument"];
                        string idDokument = item["id_dokument"];

                        if (postupcoviaIDs.Contains(idDokument))
                        {
                            documentSubTypesPostupcoviaAll.Add(idDokument);

                            string[] parts = subTypeText.Split('|');

                            List<string> subStrings = new List<string>();

                            foreach (var part in parts)
                            {
                                if (!string.IsNullOrEmpty(part.Trim()))
                                {
                                    string tempText = TextSupport.RemoveDiacritics(part.ToLower().Trim().Trim(',').Trim('.').Trim(), false);

                                    if (!subStrings.Contains(tempText))
                                    {
                                        subStrings.Add(tempText);
                                    }
                                }
                            }

                            postupcoviaMappingSubStrings.Add(idDokument, subStrings);
                        }
                    }

                    foreach (var item in documentSubTypesMapping)
                    {
                        string subTypeText = item["s_SubDocumentTypeMappingText"];
                        //string id = item["Id"];
                        string idHlavnyDokument = item["id_hlavny_dokument"];
                        //string idSubDokument = item.Value["id_sub_dokument"];
                        string idDokument = item["id_dokument"];

                        if (!postupcoviaIDs.Contains(idDokument))
                        {
                            string[] parts = subTypeText.Split('|');

                            List<string> subStrings = new List<string>();

                            bool found = false;

                            foreach (var part in parts)
                            {
                                if (!string.IsNullOrEmpty(part.Trim()))
                                {
                                    string tempText = TextSupport.RemoveDiacritics(part.ToLower().Trim().Trim(',').Trim('.').Trim(), false);

                                    foreach (var itemKey in postupcoviaMappingSubStrings.Keys)
                                    {
                                        if (postupcoviaMappingSubStrings[itemKey].Contains(tempText))
                                        {
                                            documentSubTypesPostupcoviaAll.Add(idDokument);
                                            found = true;
                                            break;
                                        }
                                    }

                                    if (found)
                                    {
                                        break;
                                    }
                                }
                            }
                        }
                    }

                    currentConfiguration = configuration;
                }
            }
            catch (Exception ex)
            {
                MainProperties.FormatMessageTextToLog(ex.ToString(), true, true, null, MainProperties.MainPropertiesGlobal.LogDirectory, Environment.UserName, false);
            }
        }

        private static bool CompareDocumentID(Tuple<string, string> id1, Tuple<string, string> id2)
        {
            return (id1.Item1 == id2.Item1 && id1.Item2 == id2.Item2);
        }

        public string PluginName
        {
            get
            {
                return "Konsolidacna - exekúcie - validator";
            }
        }

        public void ButtonPressed(ParentItemViewModel button)
        {
            if (enabledInvoicePlugin)
            {
                invoiceDocumentPlugin.ButtonPressed(button);
            }

            if (button.FieldName == "ManualModifyingBatchBtn")
            {
                if (button.IndexerControl.DocumentObjectInterface != null &&
                    GScanInterfaces.Globals.ActualDisplayedBatch != null &&
                    GScanInterfaces.Globals.LastLoadedUIBatchObj != null &&
                    DocumentObject.LastLoadedDocumentInfo != null)
                {
                    ModifyBatchDocuments(GScanInterfaces.Globals.LastLoadedUIBatchObj, GScanInterfaces.Globals.ActualDisplayedBatch, DocumentObject.LastLoadedDocumentInfo);

                    return;
                }
            }

            bool recountOnlyLines = false;

            if ((button.FieldName == "InvoiceButtons_0" || button.FieldName == "InvoiceButtons_10" || button.FieldName == "InvoiceButtons_20") &&
                  button.IndexerControl != null)
            {
                LineItemViewModel invoiceItems = button.IndexerControl["InvoiceLineItems", string.Empty] as LineItemViewModel;

                if (invoiceItems != null)
                {
                    for (int i = 0; i < invoiceItems.RowsCount; i++)
                    {
                        SelectableItemCollection<ParentItemViewModel> row = invoiceItems.GetLine(i);

                        foreach (var col in row)
                        {
                            if (col.FieldName == "ExCol" || col.FieldName == "ErCol")
                            {
                                TextBoxItemViewModel itm = col as TextBoxItemViewModel;

                                if (itm != null && !string.IsNullOrEmpty(itm.TextValue))
                                {
                                    recountOnlyLines = true;
                                    break;
                                }
                            }
                        }

                        if (recountOnlyLines)
                        {
                            break;
                        }
                    }
                }
            }

            if (button.FieldName == "InvoiceButtons_Search_BY_EX" && button.IndexerControl != null)
            {
                LineItemViewModel invoiceItems = button.IndexerControl["InvoiceLineItems", string.Empty] as LineItemViewModel;

                ComboBoxItemViewModel dodavatel = button.IndexerControl["MappedDodavatel", null] as ComboBoxItemViewModel;

                string exekutorIDByDodavatel = GetExekutorIDByDodavatelID(dodavatel);

                if (invoiceItems != null)
                {
                    int rowsCount = invoiceItems.RowsCount;

                    Dispatcher.CurrentDispatcher.Invoke(new Action(() =>
                    {
                        ProgressDialogViewModel.CreateViewModel("Nastavenie EX značky",
                        "Riadok",
                        string.Empty,
                        true,
                        false);

                        ProgressDialogViewModel.SetProgressValue1(0, rowsCount);

                        button.IndexerControl.IsEnabled = false;

                    }), DispatcherPriority.ApplicationIdle);

                    try
                    {

                        for (int i = 0; i < rowsCount; i++)
                        {
                            TextBoxItemViewModel exItem = null;
                            TextBoxItemViewModel searchByTextItem = null;
                            ComboBoxItemViewModel mappedPovinny = null;
                            ComboBoxItemViewModel druhPovinny = null;
                            DateTimeItemViewModel datumNarodeniaPovinny = null;

                            SelectableItemCollection<ParentItemViewModel> row = invoiceItems.GetLine(i);

                            exItem = row[0] as TextBoxItemViewModel;
                            searchByTextItem = row[3] as TextBoxItemViewModel;
                            mappedPovinny = row[4] as ComboBoxItemViewModel;
                            druhPovinny = row[5] as ComboBoxItemViewModel;
                            datumNarodeniaPovinny = row[6] as DateTimeItemViewModel;



                            if (exItem != null && mappedPovinny != null && druhPovinny != null && datumNarodeniaPovinny != null && searchByTextItem != null)
                            {
                                string povinnyNazov = searchByTextItem.Tag1;
                                string povinnyICO = searchByTextItem.Tag2;
                                string povinnyRC = searchByTextItem.Tag3;

                                string ex = exItem.TextValue.Trim().Replace(" ", "").ToUpper();

                                if (!string.IsNullOrEmpty(ex))
                                {
                                    //List<DataRow> dlznici = null;
                                    //bool duplicit = false;
                                    //bool byRc = false;
                                    //bool byDatumNarodenia = false;
                                    //bool byICO = false;
                                    //bool validated = false;

                                    //dlznici = GetDlzniciByEX(exekutorIDByDodavatel, ex);

                                    //if (dlznici == null || dlznici.Count > 1 || dlznici.Count == 0 )
                                    //{
                                    //    List<DataRow> dlzniciByRC = new List<DataRow>();

                                    //    string returnMessage = SearchDlznikByData(
                                    //        povinnyNazov,
                                    //        null,
                                    //        povinnyRC,
                                    //        povinnyICO,
                                    //        ex,
                                    //        out dlzniciByRC, out duplicit, out byRc, out byDatumNarodenia, out byICO, out validated);

                                    //    if (validated && !duplicit && dlzniciByRC != null && dlzniciByRC.Count == 1)
                                    //    {
                                    //        dlznici = dlzniciByRC;
                                    //    }
                                    //}

                                    List<DataRow> dlznici = null;
                                    bool duplicit = false;
                                    bool byRc = false;
                                    bool byDatumNarodenia = false;
                                    bool byICO = false;
                                    bool validated = false;

                                    string returnMessage = SearchDlznikByData(
                                            null,
                                            povinnyNazov,
                                            null,
                                            povinnyRC,
                                            povinnyICO,
                                            ex,
                                            true,
                                            out dlznici, out duplicit, out byRc, out byDatumNarodenia, out byICO, out validated);

                                    // náhradné hľadanie: ak pôvodné hľadanie nevrátilo nič (napr. krátka EX značka patrí konaniam viacerých exekútorov),
                                    // skúsiť EX + exekútor podľa dodávateľa – rovnako ako pri načítaní dokumentu (MapExToDlzniziByDodavatelID).
                                    // Pri jednom výsledku sa dlžník vyberie, pri viacerých sa ponúknu na výber.
                                    if (dlznici == null || dlznici.Count == 0)
                                    {
                                        List<DataRow> dlzniciByEx = GetDlzniciByEX(exekutorIDByDodavatel, ex);

                                        if (dlzniciByEx != null && dlzniciByEx.Count > 0)
                                        {
                                            dlznici = dlzniciByEx;
                                            validated = dlzniciByEx.Count == 1;
                                            duplicit = dlzniciByEx.Count > 1;
                                        }
                                    }

                                    //if (!validated || duplicit || dlznici == null || dlznici.Count > 1)
                                    //{
                                    //    List<DataRow> dlzniciByEx = GetDlzniciByEX(exekutorIDByDodavatel, ex);

                                    //    if (dlzniciByEx != null && dlzniciByEx.Count > 0 && (dlznici == null || dlznici.Count == 0 || dlznici.Count == 1))
                                    //    {
                                    //        dlznici = dlzniciByEx;
                                    //    }
                                    //}

                                    if (dlznici != null)
                                    {
                                        SetDlznik(mappedPovinny, null, dlznici, true);

                                        Dispatcher.CurrentDispatcher.Invoke(new Action(() =>
                                        {
                                            mappedPovinny.Items.CanSendChangeSelectionEvent = false;

                                            try
                                            {
                                                mappedPovinny.Items.ClearSelectedItems();
                                            }
                                            finally
                                            {
                                                mappedPovinny.Items.CanSendChangeSelectionEvent = true;
                                            }

                                            if (!validated || duplicit)
                                            {
                                                if (mappedPovinny.Items.Count > 0)
                                                {
                                                    mappedPovinny.Items[0].IsSelected = true;
                                                }
                                            }
                                            else
                                            {
                                                if (mappedPovinny.Items.Count == 1)
                                                {
                                                    mappedPovinny.Items[0].IsSelected = true;
                                                }

                                                if (mappedPovinny.Items.Count == 2 && string.IsNullOrEmpty(mappedPovinny.Items[0].Id))
                                                {
                                                    mappedPovinny.Items[1].IsSelected = true;
                                                }

                                                if (mappedPovinny.Items.Count > 2 && string.IsNullOrEmpty(mappedPovinny.Items[0].Id))
                                                {
                                                    mappedPovinny.Items[0].IsSelected = true;
                                                }
                                            }

                                            DlznikCombo_SelectionChanged(mappedPovinny.Items, new EventArgs());

                                            ProgressDialogViewModel.SetProgressValue1(i, rowsCount);

                                            mappedPovinny.Items.SelectionChanged -= DlznikCombo_SelectionChanged;
                                            mappedPovinny.Items.SelectionChanged += DlznikCombo_SelectionChanged;

                                        }), DispatcherPriority.ApplicationIdle);
                                    }
                                }
                            }
                        }
                    }
                    finally
                    {
                        Dispatcher.CurrentDispatcher.Invoke(new Action(() =>
                        {
                            ProgressDialogViewModel.CloseProgressDialog();

                            button.IndexerControl.IsEnabled = true;

                        }), DispatcherPriority.ApplicationIdle);
                    }

                }
            }

            if (button.FieldName == "InvoiceButtons_DefaultAmount")
            {
                InputMessageBoxViewModel model = new InputMessageBoxViewModel(
                    "Zadajte sumu s DPH pre položku",
                    "GScan",
                    MessageBoxButton.YesNo,
                    MessageBoxResult.Yes,
                    MessageBoxImage.Question);

                InputMessageBoxView dialog = new InputMessageBoxView();
                dialog.DataContext = model;

                bool? res = dialog.ShowDialog();

                if (res.HasValue && res.Value && !string.IsNullOrEmpty(model.OutputValue))
                {
                    decimal sumWithVat = 0;

                    LineItemViewModel invoiceItems = button.IndexerControl["InvoiceLineItems", string.Empty] as LineItemViewModel;

                    if (invoiceItems != null && decimal.TryParse(model.OutputValue.Replace(',', '.'), NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out sumWithVat))
                    {
                        for (int i = 0; i < invoiceItems.RowsCount; i++)
                        {
                            TextBoxItemViewModel sumWithVATItem = null;

                            SelectableItemCollection<ParentItemViewModel> row = invoiceItems.GetLine(i);

                            sumWithVATItem = row[10] as TextBoxItemViewModel;

                            if (sumWithVATItem != null)
                            {
                                sumWithVATItem.TextValue = sumWithVat.ToString();
                            }
                        }
                    }
                }
            }

            if (button.FieldName == "InvoiceButtons_AddEXByClipboard")
            {
                LineItemViewModel invoiceItems = button.IndexerControl["InvoiceLineItems", string.Empty] as LineItemViewModel;

                if (Clipboard.ContainsText(TextDataFormat.Text))
                {
                    try
                    {
                        string[] clipboardTextLines = Clipboard.GetText(TextDataFormat.Text).Split(new char[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);

                        int start = 0;

                        string headerRow = null;

                        for (int i = 0; i < clipboardTextLines.Length; i++)
                        {
                            if (!string.IsNullOrEmpty(clipboardTextLines[i]))
                            {
                                headerRow = clipboardTextLines[i];
                                start = i + 1;
                                break;
                            }
                        }

                        Dictionary<string, int> header = new Dictionary<string, int>();

                        int columnCount = -1;

                        if (headerRow != null)
                        {
                            string[] headerPart = TextSupport.RemoveDiacritics(headerRow.ToUpper(), false).Split('\t');

                            columnCount = headerPart.Length;

                            for (int i = 0; i < columnCount; i++)
                            {
                                if (headerPart[i] == "EX")
                                {
                                    header.Add("EX", i);
                                }
                                if (headerPart[i] == "ER_EK")
                                {
                                    header.Add("ER", i);
                                }
                                if (headerPart[i] == "TROVY BEZ DPH")
                                {
                                    header.Add("TROVY", i);
                                }
                                if (headerPart[i] == "TROVY DPH")
                                {
                                    header.Add("DPH", i);
                                }
                                if (headerPart[i] == "NAZOV")
                                {
                                    header.Add("NAZOV", i);
                                }
                                if (headerPart[i] == "ICO")
                                {
                                    header.Add("ICO", i);
                                }
                                if (headerPart[i] == "RODNE CISLO")
                                {
                                    header.Add("RC", i);
                                }
                            }

                            if (!header.ContainsKey("EX"))
                            {
                                GScanEnterprise.Assets.Dialogs.MyMessageBox.Show("Stĺpec 'EX' chýba!", "Spracovanie XLS pre fakturu", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information, System.Windows.MessageBoxResult.OK, System.Windows.MessageBoxOptions.DefaultDesktopOnly, true);
                                return;
                            }
                            if (!header.ContainsKey("ER"))
                            {
                                GScanEnterprise.Assets.Dialogs.MyMessageBox.Show("Stĺpec 'ER_EK' chýba!", "Spracovanie XLS pre fakturu", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information, System.Windows.MessageBoxResult.OK, System.Windows.MessageBoxOptions.DefaultDesktopOnly, true);
                                return;
                            }
                            if (!header.ContainsKey("TROVY"))
                            {
                                GScanEnterprise.Assets.Dialogs.MyMessageBox.Show("Stĺpec 'Trovy bez DPH' chýba!", "Spracovanie XLS pre fakturu", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information, System.Windows.MessageBoxResult.OK, System.Windows.MessageBoxOptions.DefaultDesktopOnly, true);
                                return;
                            }
                            if (!header.ContainsKey("DPH"))
                            {
                                GScanEnterprise.Assets.Dialogs.MyMessageBox.Show("Stĺpec 'Trovy DPH' chýba!", "Spracovanie XLS pre fakturu", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information, System.Windows.MessageBoxResult.OK, System.Windows.MessageBoxOptions.DefaultDesktopOnly, true);
                                return;
                            }
                            if (!header.ContainsKey("NAZOV"))
                            {
                                GScanEnterprise.Assets.Dialogs.MyMessageBox.Show("Stĺpec 'Nazov' chýba!", "Spracovanie XLS pre fakturu", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information, System.Windows.MessageBoxResult.OK, System.Windows.MessageBoxOptions.DefaultDesktopOnly, true);
                                return;
                            }
                            if (!header.ContainsKey("ICO"))
                            {
                                GScanEnterprise.Assets.Dialogs.MyMessageBox.Show("Stĺpec 'ICO' chýba!", "Spracovanie XLS pre fakturu", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information, System.Windows.MessageBoxResult.OK, System.Windows.MessageBoxOptions.DefaultDesktopOnly, true);
                                return;
                            }
                            if (!header.ContainsKey("RC"))
                            {
                                GScanEnterprise.Assets.Dialogs.MyMessageBox.Show("Stĺpec 'Rodne cislo' chýba!", "Spracovanie XLS pre fakturu", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information, System.Windows.MessageBoxResult.OK, System.Windows.MessageBoxOptions.DefaultDesktopOnly, true);
                                return;
                            }
                        }
                        else
                        {
                            start = int.MaxValue;
                        }

                        //Dispatcher.CurrentDispatcher.Invoke(new Action(() =>
                        {
                            //button.IndexerControl.IsEnabled = false;

                            invoiceItems.InitializeTableItems();

                            //ProgressDialogViewModel.CreateViewModel("Nastavenie EX značky",
                            //    "Riadok",
                            //    string.Empty,
                            //    true,
                            //    false);

                            //ProgressDialogViewModel.SetProgressValue1(0, clipboardTextLines.Length);

                        }//), DispatcherPriority.ApplicationIdle);

                        int lastInserted = 0;


                        if (start < clipboardTextLines.Length)
                        {
                            for (int i = start; i < clipboardTextLines.Length; i++)
                            {
                                var clipboardTextLine = clipboardTextLines[i];

                                string[] lineParts = clipboardTextLine.Split('\t');

                                if (lineParts.Length != columnCount)
                                {
                                    GScanEnterprise.Assets.Dialogs.MyMessageBox.Show("Riadok nemá požadovaný počet stĺpcov: " + clipboardTextLine, "Spracovanie XLS pre fakturu", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information, System.Windows.MessageBoxResult.OK, System.Windows.MessageBoxOptions.DefaultDesktopOnly, true);
                                    return;
                                }


                                //Dispatcher.CurrentDispatcher.Invoke(new Action(() =>
                                {

                                    if (lastInserted == 0 && invoiceItems.RowsCount == 1)
                                    {
                                        invoiceItems.DeleteLine(0);
                                    }

                                    SelectableItemCollection<ParentItemViewModel> row = invoiceItems.AddNewLine();

                                    invoiceItems.InsertRow(lastInserted, row);
                                    SelectableItemCollection<ParentItemViewModel> newRow = invoiceItems.GetLine(lastInserted);

                                    invoiceItems.UpdateTableLineWithDefaults(invoiceItems.GetLine(lastInserted));

                                    TextBoxItemViewModel exCol = row[0] as TextBoxItemViewModel;

                                    if (exCol != null)
                                    {
                                        exCol.TextValue = lineParts[header["EX"]].ToUpper().Replace(" ", "").Trim(); ;
                                    }

                                    TextBoxItemViewModel erCol = row[1] as TextBoxItemViewModel;

                                    if (erCol != null)
                                    {
                                        erCol.TextValue = lineParts[header["ER"]].ToUpper().Replace(" ", "").Trim(); ;
                                    }

                                    TextBoxItemViewModel searchText = row[3] as TextBoxItemViewModel;
                                    if (searchText != null)
                                    {
                                        searchText.TextValue = lineParts[header["NAZOV"]].Trim();

                                        searchText.Tag1 = searchText.TextValue;
                                        searchText.Tag2 = lineParts[header["ICO"]].ToUpper().Replace(" ", "").Trim();
                                        searchText.Tag3 = lineParts[header["RC"]].ToUpper().Replace("/", "").Replace(" ", "").Trim();
                                    }

                                    TextBoxItemViewModel trovyBezDPH = row[7] as TextBoxItemViewModel;

                                    if (trovyBezDPH != null)
                                    {
                                        trovyBezDPH.TextValue = lineParts[header["TROVY"]].Replace(" ", "").Trim();
                                    }

                                    TextBoxItemViewModel vat = row[9] as TextBoxItemViewModel;

                                    if (vat != null)
                                    {
                                        vat.TextValue = lineParts[header["DPH"]].Replace(" ", "").Trim(); ;
                                    }

                                    decimal trovy = 0;
                                    decimal dph = 0;

                                    if (decimal.TryParse(trovyBezDPH.TextValue.Replace(',', '.'), NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out trovy) &&
                                        decimal.TryParse(vat.TextValue.Replace(',', '.'), NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out dph))
                                    {
                                        decimal vatRateTemp = (dph / trovy) * (decimal)100;
                                        decimal vatRate = 0;

                                        if (vatRateTemp > 0 && vatRateTemp < 1)
                                        {
                                            vatRate = 0;
                                        }

                                        if (vatRateTemp > 9 && vatRateTemp < 11)
                                        {
                                            vatRate = 10;
                                        }

                                        if (vatRateTemp > 19 && vatRateTemp < 21)
                                        {
                                            vatRate = 20;
                                        }

                                        if (vatRate == 0 || vatRate == 10 || vatRate == 20)
                                        {
                                            decimal sumaSDPH = trovy + dph;

                                            TextBoxItemViewModel vatRateItem = row[8] as TextBoxItemViewModel;

                                            if (vatRateItem != null)
                                            {
                                                vatRateItem.TextValue = vatRate.ToString();
                                            }

                                            TextBoxItemViewModel sumaSDPHItem = row[10] as TextBoxItemViewModel;

                                            if (sumaSDPHItem != null)
                                            {
                                                sumaSDPHItem.TextValue = sumaSDPH.ToString();
                                            }
                                        }
                                    }

                                    row[4].Required = true;
                                    row[5].Required = true;
                                    row[7].Required = true;
                                    row[8].Required = true;
                                    row[9].Required = true;
                                    row[10].Required = true;


                                    lastInserted++;

                                    //ProgressDialogViewModel.SetProgressValue1(lastInserted, clipboardTextLines.Length);

                                }//), DispatcherPriority.ApplicationIdle);
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        MainProperties.FormatMessageTextToLog(ex.ToString(), true, true, null, MainProperties.MainPropertiesGlobal.LogDirectory, Environment.UserName, false);
                    }
                    finally
                    {
                        //Dispatcher.CurrentDispatcher.Invoke(new Action(() =>
                        //{
                        //    ProgressDialogViewModel.CloseProgressDialog();

                        //button.IndexerControl.IsEnabled = true;

                        //}), DispatcherPriority.ApplicationIdle);                        
                    }
                }

                invoiceItems.UpdateLineAndRowIndex();
            }

            if (recountOnlyLines)
            {
                LineItemViewModel invoiceItems = button.IndexerControl["InvoiceLineItems", string.Empty] as LineItemViewModel;
                decimal vatRate = 0;

                if (button.FieldName == "InvoiceButtons_10")
                {
                    vatRate = 5;
                }
                if (button.FieldName == "InvoiceButtons_20")
                {
                    vatRate = 23;
                }
                if (invoiceItems != null)
                {
                    bool globalError = false;

                    for (int i = 0; i < invoiceItems.RowsCount; i++)
                    {
                        TextBoxItemViewModel sumWithoutVATItem = null;
                        TextBoxItemViewModel vatRateItem = null;
                        TextBoxItemViewModel vatItem = null;
                        TextBoxItemViewModel sumWithVATItem = null;

                        SelectableItemCollection<ParentItemViewModel> row = invoiceItems.GetLine(i);

                        sumWithoutVATItem = row[7] as TextBoxItemViewModel;
                        vatRateItem = row[8] as TextBoxItemViewModel;
                        vatItem = row[9] as TextBoxItemViewModel;
                        sumWithVATItem = row[10] as TextBoxItemViewModel;


                        if (vatRateItem != null)
                        {
                            vatRateItem.TextValue = vatRate.ToString();
                        }

                        if (sumWithoutVATItem != null && sumWithVATItem != null && !string.IsNullOrEmpty(sumWithoutVATItem.TextValue) && string.IsNullOrEmpty(sumWithVATItem.TextValue))
                        {
                            //Math.Round(total, 2);
                            // dopocitaj sumWithVATItem
                            decimal sumWithoutVat = 0;

                            if (decimal.TryParse(sumWithoutVATItem.TextValue.Replace(',', '.'), NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out sumWithoutVat))
                            {
                                decimal sumWithVat = Math.Round(sumWithoutVat + (sumWithoutVat * ((vatRate) / 100)), 2);
                                sumWithVATItem.TextValue = sumWithVat.ToString();
                            }
                        }

                        if (sumWithoutVATItem != null && sumWithVATItem != null && string.IsNullOrEmpty(sumWithoutVATItem.TextValue) && !string.IsNullOrEmpty(sumWithVATItem.TextValue))
                        {
                            // dopocitaj sumWithoutVATItem

                            decimal sumWithVat = 0;

                            if (decimal.TryParse(sumWithVATItem.TextValue.Replace(',', '.'), NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out sumWithVat))
                            {
                                decimal withoutVAT = sumWithVat - Math.Round(((sumWithVat / (100 + vatRate)) * vatRate), 2);
                                sumWithoutVATItem.TextValue = withoutVAT.ToString();
                            }
                        }

                        if (sumWithoutVATItem != null && sumWithVATItem != null && !string.IsNullOrEmpty(sumWithoutVATItem.TextValue) && string.IsNullOrEmpty(vatItem.TextValue))
                        {
                            // dopocitaj vatItem
                            decimal sumWithoutVat = 0;

                            if (decimal.TryParse(sumWithoutVATItem.TextValue.Replace(',', '.'), NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out sumWithoutVat))
                            {
                                decimal vat = Math.Round((sumWithoutVat * ((vatRate) / 100)), 2);
                                vatItem.TextValue = vat.ToString();
                            }
                        }

                        if (sumWithVATItem != null)
                        {
                            globalError = sumWithVATItem.HasError(false, false);
                        }
                    }
                }
            }
            else
            {
                if (button.FieldName == "InvoiceButtons_0" && button.IndexerControl != null)
                {
                    SetVatSummaryLine(button, button.IndexerControl["TotalSum", string.Empty] as TextBoxItemViewModel, 0);
                }
                if (button.FieldName == "InvoiceButtons_10" && button.IndexerControl != null)
                {
                    SetVatSummaryLine(button, button.IndexerControl["TotalSum", string.Empty] as TextBoxItemViewModel, 5);
                }
                if (button.FieldName == "InvoiceButtons_20" && button.IndexerControl != null)
                {
                    SetVatSummaryLine(button, button.IndexerControl["TotalSum", string.Empty] as TextBoxItemViewModel, 23);
                }
            }
        }

        private static string GetExekutorIDByDodavatelID(ComboBoxItemViewModel dodavatelComboBox)
        {
            string exekutorIDByDodavatel = string.Empty;

            if (dodavatelComboBox != null && dodavatelComboBox.Items.SelectedItem != null && !string.IsNullOrEmpty(dodavatelComboBox.Items.SelectedItem.Tag))
            {
                XmlDocument doc = new XmlDocument();
                doc.LoadXml(dodavatelComboBox.Items.SelectedItem.Tag);

                VendorData data = ObjectSerializer.ObjectSerializer.Load<VendorData>(doc);

                if (data.GroupID == "4") // exekutor - dodavatel FA
                {
                    List<DataRow> exekutorPreFakturu = BatchPlugin.ReadStringTable(
                        "cis_dodavatelia", "nl_partner_id", 50, new List<string>() { "nl_partner_id", "s_partner_nazov", "typ_partnera", "s_ico", "s_ic_dph", "s_dic_2004", "s_kod_banky", "s_bankovy_ucet", "s_iban", "ni_partner_skupina_id" }, string.Format("ni_partner_skupina_id = 54 AND s_ico = '{0}'", data.ICO));

                    if (exekutorPreFakturu != null && exekutorPreFakturu.Count == 1)
                    {
                        exekutorIDByDodavatel = exekutorPreFakturu[0].ID;
                    }
                }
            }

            return exekutorIDByDodavatel;
        }

        private List<DataRow> GetDlzniciByEX(string exekutorIDByDodavatel, string ex)
        {
            List<DataRow> povinni = BatchPlugin.AdvanceFind(ex, SearchTypeAdvanceFind.PovinnyIDByEx);

            List<DataRow> exekutori = BatchPlugin.AdvanceFind(ex, SearchTypeAdvanceFind.ExekutorIDByEx);

            List<string> cislaPripadov = new List<string>();

            try
            {

                if (exekutori != null && !string.IsNullOrEmpty(exekutorIDByDodavatel))
                {
                    foreach (var item in exekutori)
                    {
                        if (item.ID == exekutorIDByDodavatel)
                        {
                            cislaPripadov.Add(item["idpu"]);
                        }
                    }
                }

                if (cislaPripadov.Count == 1)
                {
                    string cisloPrip = cislaPripadov[0];

                    for (int ii = povinni.Count - 1; ii >= 0; ii--)
                    {
                        if (povinni[ii]["idpu"] != cisloPrip)
                        {
                            povinni.RemoveAt(ii);
                        }
                    }
                }
            }
            catch (Exception ex2)
            {
                MainProperties.FormatMessageTextToLog(ex2.ToString(), true, true, null, MainProperties.MainPropertiesGlobal.LogDirectory, Environment.UserName, false);
            }

            List<DataRow> dlznici = null;

            if (povinni.Count > 0)
            {
                string where = string.Empty;

                foreach (var map in povinni)
                {
                    if (string.IsNullOrEmpty(where))
                    {
                        where = "dlznik_id = " + map.ID;
                    }
                    else
                    {
                        where += " OR dlznik_id = " + map.ID;
                    }
                }

                if (!string.IsNullOrEmpty(where))
                {
                    dlznici = BatchPlugin.ReadStringTable
                                (tableNamePovinni,
                                 "dlznik_id",
                                 100,
                                 new List<string>() { "dlznik_id", "s_partner_nazov", "s_ico", "s_rc", "s_meno", "s_priezvisko", "s_rodne_priezvisko", "fopo", "nl_zamestnanec_id", "nl_pravnik_id" },
                                 where);
                }
            }

            return dlznici;
        }

        private static void SetVatSummaryLine(ParentItemViewModel button, TextBoxItemViewModel totalSum, decimal dph)
        {
            LineItemViewModel invoiceItems = button.IndexerControl["InvoiceLineItems", string.Empty] as LineItemViewModel;

            if (invoiceItems != null && totalSum != null && !string.IsNullOrEmpty(totalSum.TextValue))
            {
                decimal total = 0;

                int rowsCount = invoiceItems.RowsCount;

                for (int i = 1; i < rowsCount; i++)
                {
                    invoiceItems.DeleteLine(1);
                }

                //invoiceItems.InsertRow(0, invoiceItems.AddNewLine());

                //invoiceItems.UpdateTableLineWithDefaults(invoiceItems.GetLine(0));
                invoiceItems.UpdateLineAndRowIndex();

                TextBoxItemViewModel withoutVat = null;
                TextBoxItemViewModel vatRate = null;
                TextBoxItemViewModel vatItem = null;
                TextBoxItemViewModel withVat = null;

                SelectableItemCollection<ParentItemViewModel> row = invoiceItems.GetLine(0);

                foreach (var col in row)
                {
                    if (col.FieldName == "WithoutVATCol")
                    {
                        withoutVat = col as TextBoxItemViewModel;
                    }
                    if (col.FieldName == "VATRateCol")
                    {
                        vatRate = col as TextBoxItemViewModel;
                    }
                    if (col.FieldName == "VAT")
                    {
                        vatItem = col as TextBoxItemViewModel;
                    }
                    if (col.FieldName == "SumWithVATCol")
                    {
                        withVat = col as TextBoxItemViewModel;
                    }
                }

                if (withoutVat == null || vatRate == null || vatItem == null || withVat == null)
                {
                    return;
                }

                if (decimal.TryParse(totalSum.TextValue.Replace(',', '.'), NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out total))
                {
                    decimal vatVal = Math.Round(((total / (100 + dph)) * dph), 2);
                    decimal withoutVAT = Math.Round(total - vatVal, 2);
                    decimal withVAT = Math.Round(total, 2);

                    withoutVat.TextValue = withoutVAT.ToString();
                    vatRate.TextValue = dph.ToString();
                    vatItem.TextValue = vatVal.ToString();
                    withVat.TextValue = total.ToString();
                }
            }



            //LineItemViewModel vatSummary = button.IndexerControl["VATSummary", string.Empty] as LineItemViewModel;

            //if (vatSummary != null && totalSum != null && !string.IsNullOrEmpty(totalSum.TextValue))
            //{
            //    decimal total = 0;

            //    if (decimal.TryParse(totalSum.TextValue.Replace(',', '.'), NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out total))
            //    {
            //        foreach (var cell in vatSummary.Cells)
            //        {
            //            TextBoxItemViewModel celTxt = cell as TextBoxItemViewModel;

            //            if (celTxt != null)
            //            {
            //                celTxt.TextValue = string.Empty;
            //            }
            //        }

            //        if (vatSummary.Cells != null && vatSummary.Cells.Count > 3)
            //        {
            //            decimal vatVal = Math.Round(((total / (100 + dph)) * dph), 2);
            //            decimal withoutVAT = Math.Round(total - vatVal, 2);

            //            TextBoxItemViewModel bezDPH = vatSummary.Cells[0] as TextBoxItemViewModel;
            //            TextBoxItemViewModel dphPer = vatSummary.Cells[1] as TextBoxItemViewModel;
            //            TextBoxItemViewModel dphVal = vatSummary.Cells[2] as TextBoxItemViewModel;
            //            TextBoxItemViewModel sDPH = vatSummary.Cells[3] as TextBoxItemViewModel;
            //            if (bezDPH != null)
            //            {
            //                bezDPH.TextValue = withoutVAT.ToString();
            //            }
            //            if (dphPer != null)
            //            {
            //                dphPer.TextValue = dph.ToString();
            //            }
            //            if (dphVal != null)
            //            {
            //                dphVal.TextValue = vatVal.ToString();
            //            }
            //            if (sDPH != null)
            //            {
            //                sDPH.TextValue = total.ToString();
            //            }
            //        }
            //    }
            //}
        }

        public string GetDeleteStringInfo(IndexerViewModel indexer, int page, DocumentInfo document)
        {
            if (enabledInvoicePlugin)
            {
                string ret = invoiceDocumentPlugin.GetDeleteStringInfo(indexer, page, document);

                if (!string.IsNullOrEmpty(ret))
                {
                    return ret;
                }
            }

            return string.Empty;
        }

        string lastSearchText = string.Empty;

        public void ItemEnterFocus(ParentItemViewModel item)
        {
            modified = true;

            if (enabledInvoicePlugin)
            {
                invoiceDocumentPlugin.ItemEnterFocus(item);
            }

            if (item.FieldName == "SearchTextDlznikCol" || item.FieldName == "MappedDlznikCol")
            {
                if (item.FieldName == "SearchTextDlznikCol" && item is TextBoxItemViewModel)
                {
                    lastSearchText = (item as TextBoxItemViewModel).TextValue;
                }

                LineItemViewModel invoiceItems = lastIndexer["InvoiceLineItems", string.Empty] as LineItemViewModel;

                if (invoiceItems != null)
                {
                    int rowIndex = invoiceItems.GetRowIndex(item);

                    if (rowIndex >= 0)
                    {
                        SelectableItemCollection<ParentItemViewModel> row = invoiceItems.GetLine(rowIndex);

                        foreach (var col in row)
                        {
                            if (col.FieldName == "MappedDlznikCol" && item is ComboBoxItemViewModel)
                            {
                                ComboBoxItemViewModel mapped = col as ComboBoxItemViewModel;
                                mapped.Items.SelectionChanged -= DlznikCombo_SelectionChanged;
                                mapped.Items.SelectionChanged += DlznikCombo_SelectionChanged;
                            }

                            //if (col.FieldName == "SearchByDlznikCol" && item is ComboBoxItemViewModel)
                            //{
                            //    ComboBoxItemViewModel searchBy = col as ComboBoxItemViewModel;
                            //    searchBy.Items.SelectionChanged -= SearchBy_SelectionChanged;
                            //    searchBy.Items.SelectionChanged += SearchBy_SelectionChanged;
                            //}
                        }
                    }
                }
            }
        }

        public void ItemLostFocus(ParentItemViewModel item)
        {
            if (enabledInvoicePlugin)
            {
                invoiceDocumentPlugin.ItemLostFocus(item);
            }

            if (item.FieldName == "SearchTextDlznikCol")
            {
                LineItemViewModel invoiceItems = item.IndexerControl["InvoiceLineItems", string.Empty] as LineItemViewModel;

                if (invoiceItems != null)
                {
                    int rowIndex = invoiceItems.GetRowIndex(item);

                    if (rowIndex >= 0)
                    {
                        SelectableItemCollection<ParentItemViewModel> row = invoiceItems.GetLine(rowIndex);

                        TextBoxItemViewModel searchTextBox = null;
                        ComboBoxItemViewModel searchTypeComboBox = null;
                        ComboBoxItemViewModel mappedDlznikComboBox = null;
                        ComboBoxItemViewModel dlznikDruhCol = null;

                        foreach (var col in row)
                        {
                            if (col.FieldName == "SearchByDlznikCol")
                            {
                                searchTypeComboBox = col as ComboBoxItemViewModel;
                            }

                            if (col.FieldName == "SearchTextDlznikCol")
                            {
                                searchTextBox = col as TextBoxItemViewModel;
                            }

                            if (col.FieldName == "MappedDlznikCol")
                            {
                                mappedDlznikComboBox = col as ComboBoxItemViewModel;
                            }

                            if (col.FieldName == "DlznikDruhCol")
                            {
                                dlznikDruhCol = col as ComboBoxItemViewModel;
                            }
                        }

                        if (searchTextBox == null || searchTypeComboBox == null || mappedDlznikComboBox == null || dlznikDruhCol == null)
                        {
                            return;
                        }

                        if (!BatchObjectWithExport.GeyserModeGlobal && mappedDlznikComboBox != null &&
                            mappedDlznikComboBox.Items.SelectedItem != null && !string.IsNullOrEmpty(mappedDlznikComboBox.Items.SelectedItem.Id))
                        {
                            if (item.FieldName == "SearchTextDlznikCol" && item is TextBoxItemViewModel)
                            {
                                if (lastSearchText == (item as TextBoxItemViewModel).TextValue)
                                {
                                    return;
                                }
                            }

                            if (GScanEnterprise.Assets.Dialogs.MyMessageBox.Show("Pre daný riadok dlžník už bol nastavený, chcete ho vyhľadať opäť?", "Vyhľadanie dlžníka", System.Windows.MessageBoxButton.YesNo, System.Windows.MessageBoxImage.Question, System.Windows.MessageBoxResult.No, System.Windows.MessageBoxOptions.DefaultDesktopOnly, true) == System.Windows.MessageBoxResult.No)
                            {
                                return;
                            }
                        }
                        else
                        {
                            if (string.IsNullOrEmpty(searchTextBox.TextValue))
                            {
                                return;
                            }
                        }

                        List<DataRow> dlznici = SearchDlznici(searchTextBox, searchTypeComboBox);

                        SetDlznik(mappedDlznikComboBox, searchTextBox, dlznici, true);

                        Dispatcher.CurrentDispatcher.Invoke(new Action(() =>
                        {
                            DlznikCombo_SelectionChanged(mappedDlznikComboBox.Items, new EventArgs());
                        }), DispatcherPriority.ApplicationIdle);
                    }
                }
            }
        }

        public void ItemValueEnteredFromRecognizer(ParentItemViewModel item)
        {
            modified = true;

            if (enabledInvoicePlugin)
            {
                invoiceDocumentPlugin.ItemValueEnteredFromRecognizer(item);
            }

            if (item.FieldName == "ExCol")
            {
                TextBoxItemViewModel exCol = item as TextBoxItemViewModel;

                if (exCol != null)
                {
                    string val = exCol.TextValue.Replace(" ", "").ToUpper();

                    if (!val.Contains("EX"))
                    {
                        val = "EX" + val;
                    }

                    exCol.TextValue = val;
                }
            }

            if (item.FieldName == "ErCol")
            {
                TextBoxItemViewModel erCol = item as TextBoxItemViewModel;

                if (erCol != null)
                {
                    string val = erCol.TextValue.Replace(" ", "").ToUpper();

                    if (!val.Contains("ER"))
                    {
                        val = "ER" + val;
                    }

                    erCol.TextValue = val;
                }
            }
        }

        public HierarchicalItem LoadHierarchicalLookup(HierarchicalComboBoxItemViewModel hierarchicalComboBoxItemViewModel)
        {
            if (enabledInvoicePlugin)
            {
                return invoiceDocumentPlugin.LoadHierarchicalLookup(hierarchicalComboBoxItemViewModel);
            }

            return null;
        }

        public SelectableItemCollection<DataValueItem> LoadLookup(ComboBoxItemViewModel comboBoxItemViewModel)
        {
            if (enabledInvoicePlugin)
            {
                return invoiceDocumentPlugin.LoadLookup(comboBoxItemViewModel);
            }

            return null;
        }

        static ExportObject previousExportObject = null;
        static string currentBatchName = string.Empty;

        public void OnBeforeWriteExportData(IndexerViewModel indexer, DocumentInfo docInfo, ExportObject exportObject)
        {
            // vytvorenie exportnych dat
            if (enabledInvoicePlugin)
            {
                invoiceDocumentPlugin.OnBeforeWriteExportData(indexer, docInfo, exportObject);
            }

            string batchName = exportObject.OriginalBatchName.ToLower();

            bool ignoreRZExportState = false;

            if (exportObject["IgnoreRZExport"] != null)
            {
                BoolItem ignoreRZExport = exportObject["IgnoreRZExport"] as BoolItem;

                if (ignoreRZExport != null && ignoreRZExport.Value)
                {
                    ignoreRZExportState = true;
                }

            }

            bool exportToPodatelnaOnly = false;

            if (exportObject.IndexerName.ToLower() != "priloha" &&
                exportObject.IndexerName.ToLower() != "dolozka")
            {
                previousExportObject = ObjectSerializer.ObjectSerializer.DeepClone<ExportObject>(exportObject);
                currentBatchName = batchName;
            }
            else
            {
                if (previousExportObject != null && currentBatchName == batchName)
                {
                    ExportObject tempExportObject = ObjectSerializer.ObjectSerializer.DeepClone<ExportObject>(previousExportObject);

                    string indexerId = tempExportObject.IndexerId;
                    string indexerName = tempExportObject.IndexerName;

                    if (currentConfiguration != null && currentConfiguration.Profiles.Count > 0)
                    {
                        foreach (var prof in currentConfiguration.Profiles)
                        {
                            if (prof.Name == "ImportDocs1")
                            {
                                indexerId = prof.GuidID;
                                indexerName = prof.Name;
                                break;
                            }
                        }
                    }

                    exportObject.IndexerId = indexerId;
                    exportObject.IndexerName = indexerName;

                    foreach (var item in tempExportObject.ExportItems)
                    {
                        if (exportObject[item.Name] == null)
                        {
                            exportObject.ExportItems.Add(item);
                        }
                    }
                }
                else
                {
                    //throw new Exception(string.Format("Document typu: {0} nemôže byť exportovaný samostatne!", exportObject.IndexerTitle));
                    exportToPodatelnaOnly = true;
                }
            }

            FullBatchInfo batchInfo = FullBatchInfo.CreateFullBatchInfoFile(Path.GetDirectoryName(Path.GetDirectoryName(docInfo.Path)), docInfo.BatchName);

            ValidateBatchHasUznesenieUpovedomenieDolozka(exportObject, batchName, batchInfo);

            DataRow povinnyData = null;

            if (exportObject["DlznikOutID"] != null && exportObject["DlznikOutID"] is IntegerItem)
            {
                IntegerItem dlznikId = exportObject["DlznikOutID"] as IntegerItem;

                if (dlznikId != null && dlznikId.Value.HasValue)
                {
                    string idPovinnny = dlznikId.Value.Value.ToString();

                    povinnyData = BatchPlugin.GetPovinnyByID(idPovinnny);

                    if (povinnyData != null)
                    {
                        IntegerItem idPravnika = exportObject["IDPravnika"] as IntegerItem;
                        IntegerItem idSpravcu = exportObject["IDSpravcu"] as IntegerItem;

                        if (idPravnika != null && povinnyData["nl_pravnik_id"] != null)
                        {
                            string idPravnikaString = povinnyData["nl_pravnik_id"];

                            int idPravnikaInt = -1;

                            if (int.TryParse(idPravnikaString, out idPravnikaInt))
                            {
                                idPravnika.Value = idPravnikaInt;
                            }
                        }

                        if (idSpravcu != null && povinnyData["nl_zamestnanec_id"] != null)
                        {
                            string idSpravcuString = povinnyData["nl_zamestnanec_id"];

                            int idSpravcuInt = -1;

                            if (int.TryParse(idSpravcuString, out idSpravcuInt))
                            {
                                idSpravcu.Value = idSpravcuInt;
                            }
                        }
                    }
                }
            }

            if (povinnyData != null)
            {
                string rc = string.Empty;
                string datumNarodenia = string.Empty;

                rc = povinnyData["s_rc"];
                DateTime? datumNarodeniaDate = ExekucieBatchPlugin.GetDatumNarodenia(rc);
                if (datumNarodeniaDate.HasValue)
                {
                    DateItem datumItem = exportObject["DatumNarodenia"] as DateItem;

                    if (datumItem != null)
                    {
                        datumItem.Value = datumNarodeniaDate;
                    }
                }
            }

            DateItem zverifikovaneDna = exportObject["ZverifikovaneDna"] as DateItem;

            if (zverifikovaneDna == null)
            {
                zverifikovaneDna = new DateItem()
                {
                    Name = "ZverifikovaneDna"
                };

                exportObject.ExportItems.Add(zverifikovaneDna);
            }

            StringItem formText = exportObject["FormText"] as StringItem;

            if (formText != null && !string.IsNullOrEmpty(formText.Value) && formText.Value.Length > 2040)
            {
                formText.Value = formText.Value.Substring(0, 2040);
            }

            zverifikovaneDna.Value = exportObject.BatchConfirmed;
        }

        private static void ValidateBatchHasUznesenieUpovedomenieDolozka(ExportObject exportObject, string batchName, FullBatchInfo batchInfo)
        {
            List<ExportObject> allExpObjects = null;

            lock (ExekucieBatchPlugin.LastExportedObjects)
            {
                if (ExekucieBatchPlugin.LastExportedObjects.ContainsKey(batchName))
                {
                    allExpObjects = ExekucieBatchPlugin.LastExportedObjects[batchName];
                }
                else
                {
                    allExpObjects = new List<ExportObject>();
                    ExekucieBatchPlugin.LastExportedObjects.Add(batchName, allExpObjects);
                }
            }

            allExpObjects.Add(exportObject);

            bool hasUznesenie = false;
            bool hasUpovedomenie = false;
            bool hasDolozka = false;

            BoolItem uznesenieState0 = allExpObjects[0]["RZObsahujeUznesenie"] as BoolItem;
            BoolItem upovedomenieState0 = allExpObjects[0]["RZObsahujeUpovedomenie"] as BoolItem;
            BoolItem dolozkaState0 = allExpObjects[0]["RZObsahujeDolozkaPravoplatnosti"] as BoolItem;

            if (uznesenieState0 != null)
            {
                hasUznesenie = uznesenieState0.Value;
            }
            if (upovedomenieState0 != null)
            {
                hasUpovedomenie = upovedomenieState0.Value;
            }
            if (dolozkaState0 != null)
            {
                hasDolozka = dolozkaState0.Value;
            }

            IntegerItem docType1 = exportObject["TypDokumentuOutID"] as IntegerItem;
            IntegerItem docType2 = exportObject["TypDokumentuOutID2"] as IntegerItem;
            IntegerItem docType3 = exportObject["TypDokumentuOutID3"] as IntegerItem;

            ValidateDocTypes(ref hasUznesenie, ref hasUpovedomenie, ref hasDolozka, docType1, GetSubDocumentTypes(exportObject));
            ValidateDocTypes(ref hasUznesenie, ref hasUpovedomenie, ref hasDolozka, docType2, GetSubDocumentTypes(exportObject));
            ValidateDocTypes(ref hasUznesenie, ref hasUpovedomenie, ref hasDolozka, docType3, GetSubDocumentTypes(exportObject));

            if (batchInfo != null)
            {
                string stateFile = Path.Combine(batchInfo.BatchesPath, batchInfo.BatchName, "ObsahujeDolozkuPravoplatnosti.txt");

                if (File.Exists(stateFile))
                {
                    hasDolozka = true;
                }
            }

            foreach (var expItem in allExpObjects)
            {
                BoolItem uznesenieState = expItem["RZObsahujeUznesenie"] as BoolItem;
                BoolItem upovedomenieState = expItem["RZObsahujeUpovedomenie"] as BoolItem;
                BoolItem dolozkaState = expItem["RZObsahujeDolozkaPravoplatnosti"] as BoolItem;

                if (uznesenieState != null)
                {
                    uznesenieState.Value = hasUznesenie;
                }
                if (upovedomenieState != null)
                {
                    upovedomenieState.Value = hasUpovedomenie;
                }
                if (dolozkaState != null)
                {
                    dolozkaState.Value = hasDolozka;
                }
            }
        }

        private static void ValidateDocTypes(ref bool hasUznesenie, ref bool hasUpovedomenie, ref bool hasDolozka, IntegerItem docType, List<DataRow> docSubTypes)
        {
            if (docType != null && docType.Value.HasValue)
            {
                foreach (var subType in docSubTypes)
                {
                    if (subType.ID != docType.Value.Value.ToString())
                    {
                        continue;
                    }

                    string mainDocType = subType["id_hlavny_dokument"];

                    if (mainDocType == ExekucieBatchPlugin.ConfigurationDataStatic.IdUznesenie.ToString())
                    {
                        hasUznesenie = true;
                    }

                    if (mainDocType == ExekucieBatchPlugin.ConfigurationDataStatic.IdUpovedomenie.ToString())
                    {
                        hasUpovedomenie = true;
                    }

                    if (mainDocType == ExekucieBatchPlugin.ConfigurationDataStatic.IdDolozka.ToString())
                    {
                        hasDolozka = true;
                    }
                }
            }
        }

        public bool OnLoad(IndexerViewModel indexer, DocumentInfo docInfo, string imagePath, bool uiEnabled)
        {
            modified = true;
            DataRow poleVecData = null;

            FullBatchInfo batchInfo = FullBatchInfo.CreateFullBatchInfoFile(Path.GetDirectoryName(Path.GetDirectoryName(docInfo.Path)), docInfo.BatchName);

            lastSearchText = string.Empty;

            StringBuilder errorMessage = new StringBuilder();

            try
            {
                // UBL e-faktúra: profil vyberá GScan podľa OCR šablóny, vygenerované PDF žiadnej nezodpovedá -> prepnúť na "Invoices"
                TrySwitchToInvoicesProfileForUbl(indexer, docInfo, batchInfo);

                CheckBoxItemViewModel sendToPodatelnaCheck = indexer["SendToPodatelnaCheck", null] as CheckBoxItemViewModel;

                if (sendToPodatelnaCheck == null)
                {
                    SeparatorItemViewModel identifikatorDokumentu = indexer["IdentifikatorDokumentu", null] as SeparatorItemViewModel;

                    if (identifikatorDokumentu != null)
                    {
                        sendToPodatelnaCheck = new CheckBoxItemViewModel()
                        {
                            FieldName = "SendToPodatelnaCheck",
                            Label = String.Empty,
                            IsChecked = false,
                            Exportable = true,
                            CheckBoxLabel = "   Odoslať iba na 'Podateľňa a výpravňa'"
                        };

                        indexer.ControlItems.Insert(indexer.ControlItems.IndexOf(identifikatorDokumentu), sendToPodatelnaCheck);
                    }
                }

                if (!BatchObjectWithExport.GeyserModeGlobal)
                {
                    TextBoxItemViewModel zverifikovane = indexer["Zverifikovane", null] as TextBoxItemViewModel;

                    if (zverifikovane == null)
                    {
                        zverifikovane = new TextBoxItemViewModel()
                        {
                            FieldName = "Zverifikovane",
                            Label = "Zverifikovane",
                            Hidden = true,
                            MinimalWidth = 40,
                            MaxWidth = 40,
                            MaxLength = 1024,
                            AllwaysColumnAutoWidth = true
                        };

                        indexer.ControlItems.Add(zverifikovane);
                    }

                    zverifikovane.TextValue = Environment.UserName;
                }

                TextBoxItemViewModel popis = indexer["Popis", null] as TextBoxItemViewModel;

                if (popis != null)
                {
                    if (string.IsNullOrEmpty(popis.Tag1) || popis.Tag1 != "loaded")
                    {
                        TryMapRecoDataToDifferentProfile(indexer, docInfo);
                    }
                }

                bool returnValueFromInvoices = true;

                if (indexer.Name == "Invoices")
                {
                    if (enabledInvoicePlugin)
                    {
                        if (!invoiceDocumentPlugin.OnLoad(indexer, docInfo, imagePath, uiEnabled))
                        {
                            returnValueFromInvoices = false;
                        }
                    }

                    enabledInvoicePlugin = true;
                }

                if (indexer.Name == "Refundacie")
                {
                    if (enabledInvoicePlugin)
                    {
                        if (!invoiceDocumentPlugin.OnLoad(indexer, docInfo, imagePath, uiEnabled))
                        {
                            returnValueFromInvoices = false;
                        }
                    }

                    enabledInvoicePlugin = true;
                }

                if (indexer.Name == "RefundacieSP")
                {
                    if (enabledInvoicePlugin)
                    {
                        if (!invoiceDocumentPlugin.OnLoad(indexer, docInfo, imagePath, uiEnabled))
                        {
                            returnValueFromInvoices = false;
                        }
                    }

                    enabledInvoicePlugin = true;
                }

                lastIndexer = indexer;

                CreateOdberatelAddressItem(indexer);

                if (docInfo.Confirmed)
                {
                    AppendComboDlznikEventsForInvoice(indexer);

                    CreateCheckBoxOdPostupcu(indexer);

                    ComboBoxItemViewModel odPostupcuCheck4 = indexer["OdPostupcuCheck", null] as ComboBoxItemViewModel;

                    if (odPostupcuCheck4 != null)
                    {
                        odPostupcuCheck4.Items.SelectionChanged -= Items_PostupcaSelectionChanged;
                        odPostupcuCheck4.Items.SelectionChanged += Items_PostupcaSelectionChanged;
                    }

                    return true && returnValueFromInvoices;
                }

                bool postupcaGlobal = false;

                foreach (var documentInfo in batchInfo.Documents)
                {
                    string xmlDataPath = DocumentObject.GetDataFilePath(documentInfo);

                    if (File.Exists(xmlDataPath))
                    {
                        IndexerViewModel indexerData = ObjectSerializer.ObjectSerializer.Load<IndexerViewModel>(xmlDataPath);

                        ComboBoxItemViewModel odPostupcuCheck3 = indexerData["OdPostupcuCheck", null] as ComboBoxItemViewModel;

                        if (odPostupcuCheck3 != null && odPostupcuCheck3.Items != null && odPostupcuCheck3.Items.SelectedItem != null && odPostupcuCheck3.Items.SelectedItem.Id == "1")
                        {
                            postupcaGlobal = true;

                            returnValueFromInvoices = false;
                            break;
                        }
                    }
                }

                ComboBoxItemViewModel comboDlznikDruhOsoby = indexer["Fopo", null] as ComboBoxItemViewModel;

                if (comboDlznikDruhOsoby != null && (comboDlznikDruhOsoby.Items.Count == 0 || (comboDlznikDruhOsoby.Items.Count == 1 && string.IsNullOrEmpty(comboDlznikDruhOsoby.Items[0].Id))))
                {
                    UpdateDruhOsoby(comboDlznikDruhOsoby);
                }

                TransformDlznikTable(indexer);

                TransformDodavatelTable(indexer);

                HierarchicalComboBoxItemViewModel documentType = indexer["DocumentType", null] as HierarchicalComboBoxItemViewModel;

                if (documentType != null)
                {
                    documentType.TreeViewItems.SelectionChanged -= DocumentType_SelectionChanged;
                    documentType.TreeViewItems.SelectionChanged += DocumentType_SelectionChanged;
                }

                ComboBoxItemViewModel comboDlznik = indexer["MappedDlznik", null] as ComboBoxItemViewModel;

                if (comboDlznik != null)
                {
                    comboDlznik.Items.SelectionChanged -= DlznikCombo_SelectionChanged;
                    comboDlznik.Items.SelectionChanged += DlznikCombo_SelectionChanged;
                }

                if (popis != null && !postupcaGlobal)
                {
                    if (!string.IsNullOrEmpty(popis.Tag1) && popis.Tag1 == "loaded")
                    {
                        AppendComboDlznikEventsForInvoice(indexer);

                        CreateCheckBoxOdPostupcu(indexer);

                        ComboBoxItemViewModel odPostupcuCheck4 = indexer["OdPostupcuCheck", null] as ComboBoxItemViewModel;

                        if (odPostupcuCheck4 != null)
                        {
                            odPostupcuCheck4.Items.SelectionChanged -= Items_PostupcaSelectionChanged;
                            odPostupcuCheck4.Items.SelectionChanged += Items_PostupcaSelectionChanged;
                        }

                        return true && returnValueFromInvoices;
                    }

                    popis.Tag1 = "loaded";
                }

                if (indexer.Name == "Invoices")
                {
                    string ret = UpdateInvoiceItems(batchInfo, docInfo, indexer);

                    if (!string.IsNullOrEmpty(ret))
                    {
                        errorMessage.AppendLine(ret);
                    }
                }

                if (indexer.Name == "Refundacie")
                {
                    string ret = UpdateRefundacieItemsMVSR(batchInfo, docInfo, indexer);

                    if (!string.IsNullOrEmpty(ret))
                    {
                        errorMessage.AppendLine(ret);
                    }
                }

                if (indexer.Name == "RefundacieSP")
                {
                    string ret = UpdateRefundacieItemsSP(batchInfo, docInfo, indexer);

                    if (!string.IsNullOrEmpty(ret))
                    {
                        errorMessage.AppendLine(ret);
                    }
                }

                if (indexer.Name == "Invoices")
                {
                    LineItemViewModel btnLine = null;

                    if (indexer["ManualModifyingBatchLn", null] == null)
                    {
                        btnLine = new LineItemViewModel()
                        {
                            FieldName = "ManualModifyingBatchLn",
                            Label = string.Empty,
                            ColumnSpacing = 10
                        };

                        indexer.ControlItems.Insert(0, btnLine);

                        btnLine.Columns.Add(new ButtonItemViewModel()
                        {
                            FieldName = "ManualModifyingBatchBtn",
                            ButtonLabel = "Manuálne modifikovanie faktúr - rozdelenie dokumentu",
                            Validator = this,
                            AllwaysColumnAutoWidth = true
                        });

                        btnLine.InsertRow(0, btnLine.AddNewLine());
                        btnLine.HideHeader(btnLine.GetLine(0));

                        btnLine.UpdateTableLineWithDefaults(btnLine.GetLine(0));
                        btnLine.UpdateLineAndRowIndex();
                    }
                    else
                    {
                        btnLine = indexer["ManualModifyingBatchLn", null] as LineItemViewModel;
                    }

                    string docName = docInfo.Name.ToUpper();
                    int index = docName.LastIndexOf('_');

                    if (index >= 0 && docName.Substring(0, index).EndsWith("_NRZ") && btnLine != null)
                    {
                        if (indexer["CreateNewRZ", null] == null)
                        {
                            CheckBoxItemViewModel newRZInvoice = new CheckBoxItemViewModel()
                            {
                                FieldName = "CreateNewRZ",
                                CheckBoxLabel = "   Vytvoriť nové RZ pre danú faktúru",
                                Label = string.Empty,
                                Validator = this,
                                IsChecked = true
                            };

                            indexer.ControlItems.Insert(indexer.ControlItems.IndexOf(btnLine) + 1, newRZInvoice);
                        }
                        else
                        {
                            CheckBoxItemViewModel newRZInvoice = indexer["CreateNewRZ", null] as CheckBoxItemViewModel;
                            newRZInvoice.IsChecked = false;
                        }
                    }
                    else
                    {
                        if (indexer["CreateNewRZ", null] == null)
                        {
                            CheckBoxItemViewModel newRZInvoice = new CheckBoxItemViewModel()
                            {
                                FieldName = "CreateNewRZ",
                                CheckBoxLabel = "   Vytvoriť nové RZ pre danú faktúru",
                                Label = string.Empty,
                                Validator = this,
                                IsChecked = false
                            };

                            indexer.ControlItems.Insert(indexer.ControlItems.IndexOf(btnLine) + 1, newRZInvoice);
                        }
                    }
                }

                DateTimeItemViewModel datumNarodenia = indexer["DatumNarodenia", null] as DateTimeItemViewModel;

                if (datumNarodenia != null && datumNarodenia.Date.HasValue)
                {
                    if (datumNarodenia.Date.Value <= new DateTime(1900, 1, 1) || datumNarodenia.Date.Value >= DateTime.Now)
                    {
                        datumNarodenia.Date = null;
                    }
                }

                XmlNode extData = docInfo.Pages[0].ExtendedNode;

                ScanObjectInputMetadata metadata = null;

                if (extData.Attributes["InputMetadata"] != null && extData.Attributes["InputMetadata"].Value != null)
                {
                    try
                    {
                        string metadataString = extData.Attributes["InputMetadata"].Value;

                        if (!string.IsNullOrEmpty(metadataString))
                        {
                            XmlDocument xmlDoc = new XmlDocument();
                            xmlDoc.LoadXml(metadataString);

                            metadata = ObjectSerializer.ObjectSerializer.Load<ScanObjectInputMetadata>(xmlDoc);

                            try
                            {
                                string poleVEC = metadata != null && metadata["FormSubject"] != null && metadata["FormSubject"].Value != null && !string.IsNullOrEmpty(metadata["FormSubject"].Value.ToString()) ? metadata["FormSubject"].Value.ToString() : "";

                                poleVecData = ParsePoleVEC(poleVEC);

                                if (poleVecData == null || poleVecData.Cells == null || poleVecData.Cells.Count == 0)
                                {
                                    poleVEC = metadata != null && metadata["ContainerMessageSubject"] != null && metadata["ContainerMessageSubject"].Value != null && !string.IsNullOrEmpty(metadata["ContainerMessageSubject"].Value.ToString()) ? metadata["ContainerMessageSubject"].Value.ToString() : "";

                                    poleVecData = ParsePoleVEC(poleVEC);
                                }
                            }
                            catch
                            {
                            }

                            if (BatchObjectWithExport.GeyserModeGlobal &&
                                indexer.Name != "upovedomenie" &&
                                // UBL e-faktúra má tiež IgnoreTemplateOCR, ale patrí do profilu Invoices
                                (metadata == null || metadata["UBLInvoiceData"] == null || metadata["UBLInvoiceData"].Value == null || string.IsNullOrEmpty(metadata["UBLInvoiceData"].Value.ToString())) &&
                                (metadata != null && metadata["IgnoreTemplateOCR"] != null &&
                                metadata["IgnoreTemplateOCR"].Value != null &&
                                metadata["IgnoreTemplateOCR"].Value.ToString().ToLower() == "true"))
                            {
                                foreach (var profile in currentConfiguration.Profiles)
                                {
                                    if (profile.Name == "upovedomenie")
                                    {
                                        indexer.ControlItems.Clear();

                                        IndexerViewModel profileToCopy = ObjectSerializer.ObjectSerializer.DeepClone<IndexerViewModel>(profile);

                                        indexer.ControlItems.AddRange(profileToCopy.ControlItems);

                                        indexer.Name = profile.Name;
                                        indexer.GuidID = profile.GuidID;
                                        indexer.Header = profile.Header;

                                        if (batchInfo != null)
                                        {
                                            DocumentObject.UpdateDefaultValuesForProfile(indexer, new List<StickyObject>(), docInfo, currentConfiguration, docInfo.BatchName, batchInfo.BatchTypeFileName);
                                        }

                                        break;
                                    }
                                }
                            }

                            if (indexer.Name == "upovedomenie")
                            {
                                TryTransformUpovedomenieFromXml(indexer, metadata);
                            }

                            // UBL e-faktúra / dobropis -> predvyplnenie indexera (pred SearchDodavatel, aby sa dodávateľ dohľadal podľa IBAN/IČO z XML)
                            if (indexer.Name == "Invoices")
                            {
                                TryTransformUblInvoiceFromXml(indexer, metadata);

                                // UpdateInvoiceItems (vyššie) kontroloval spisovú značku ešte pred načítaním UBL;
                                // ak ju e-faktúra obsahuje, hláška o chýbajúcej značke už neplatí
                                TextBoxItemViewModel ublEx = indexer["SpisovaZnackaEX", null] as TextBoxItemViewModel;
                                TextBoxItemViewModel ublEr = indexer["SpisovaZnackaEREk", null] as TextBoxItemViewModel;

                                if ((ublEx != null && !string.IsNullOrEmpty(ublEx.TextValue)) || (ublEr != null && !string.IsNullOrEmpty(ublEr.TextValue)))
                                {
                                    errorMessage.Replace("Nebola  nájdená žiadna spisová značka!" + Environment.NewLine, string.Empty);
                                }
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        MainProperties.FormatMessageTextToLog(ex.ToString(), true, true, null, MainProperties.MainPropertiesGlobal.LogDirectory, Environment.UserName, false);
                    }
                }

                if (poleVecData != null)
                {
                    string ex = poleVecData["EX"];
                    string er = poleVecData["ER"];

                    string exZnacka = ImporterXZEP.ValidateSpisovaZnackaEX(ex);

                    if (!string.IsNullOrEmpty(exZnacka))
                    {
                        TextBoxItemViewModel spisovaZnackaEx = indexer["SpisovaZnackaEX", null] as TextBoxItemViewModel;

                        if (spisovaZnackaEx != null && string.IsNullOrEmpty(spisovaZnackaEx.TextValue))
                        {
                            spisovaZnackaEx.TextValue = ex;
                        }
                    }

                    string erZnacka = ImporterXZEP.ValidateSpisovaZnackaER(er);

                    if (!string.IsNullOrEmpty(erZnacka))
                    {
                        TextBoxItemViewModel spisovaZnackaEREk = indexer["SpisovaZnackaEREk", string.Empty] as TextBoxItemViewModel;

                        if (spisovaZnackaEREk != null && string.IsNullOrEmpty(spisovaZnackaEREk.TextValue))
                        {
                            spisovaZnackaEREk.TextValue = er;
                        }
                    }
                }

                HierarchicalComboBoxItemViewModel vizualnaKontrola = indexer["VizualnaKontrola", null] as HierarchicalComboBoxItemViewModel;

                if (vizualnaKontrola == null)
                {
                    vizualnaKontrola = new HierarchicalComboBoxItemViewModel()
                    {
                        Required = true,
                        Label = "Vizuálna kontrola",
                        FieldName = "VizualnaKontrola"
                    };

                    vizualnaKontrola.TreeViewItems.MultipleSelection = false;

                    ParentItemViewModel poznamka = indexer["Poznamka", null];

                    if (poznamka != null)
                    {
                        indexer.ControlItems.Insert(indexer.ControlItems.IndexOf(poznamka) + 1, vizualnaKontrola);
                    }
                }

                TextBoxItemViewModel sudItem = indexer["Sud", null] as TextBoxItemViewModel;

                if (sudItem != null && !string.IsNullOrEmpty(sudItem.TextValue))
                {
                    List<DataRow> rows = BatchPlugin.AdvanceFind(sudItem.TextValue, SearchTypeAdvanceFind.Sud);

                    if (rows != null && rows.Count > 0)
                    {
                        sudItem.Tag1 = rows[0]["SUBJ_ID"];
                    }
                }

                TextBoxItemViewModel danovyUradItem = indexer["DanovyUrad", null] as TextBoxItemViewModel;

                if (danovyUradItem != null && !string.IsNullOrEmpty(danovyUradItem.TextValue))
                {
                    List<DataRow> rows = BatchPlugin.AdvanceFind(danovyUradItem.TextValue, SearchTypeAdvanceFind.DanovyUrad);

                    if (rows != null && rows.Count > 0)
                    {
                        danovyUradItem.Tag1 = rows[0].ID;
                    }
                }

                TextBoxItemViewModel menoDlznikaItem = indexer["NazovDlznika", null] as TextBoxItemViewModel;

                if (menoDlznikaItem != null)
                {
                    ComboBoxItemViewModel mappedDlznik = null;
                    TextBoxItemViewModel searchDlznik = null;
                    ComboBoxItemViewModel searchDlznikType = null;
                    TextBoxItemViewModel exCol = null;

                    if (indexer.Name != "Invoices" && indexer.Name != "Refundacie" && indexer.Name != "RefundacieSP")
                    {
                        mappedDlznik = indexer["MappedDlznik", null] as ComboBoxItemViewModel;

                        LineItemViewModel searchLine = indexer["TableDlznikSearch", string.Empty] as LineItemViewModel;

                        if (searchLine != null)
                        {
                            foreach (var col in searchLine.Cells)
                            {
                                if (col.FieldName == "SearchTextDlznik" && col is TextBoxItemViewModel)
                                {
                                    searchDlznik = col as TextBoxItemViewModel;
                                }

                                if (col.FieldName == "SearchByDlznik" && col is ComboBoxItemViewModel)
                                {
                                    searchDlznikType = col as ComboBoxItemViewModel;
                                }
                            }
                        }
                    }
                    else
                    {
                        if (indexer.Name == "Invoices")
                        {
                            LineItemViewModel invoiceItems = indexer["InvoiceLineItems", string.Empty] as LineItemViewModel;

                            if (invoiceItems != null && invoiceItems.RowsCount >= 0)
                            {
                                SelectableItemCollection<ParentItemViewModel> row = invoiceItems.GetLine(0);

                                foreach (var item in row)
                                {
                                    if (item.FieldName == "SearchTextDlznikCol")
                                    {
                                        searchDlznik = item as TextBoxItemViewModel;
                                    }
                                    if (item.FieldName == "SearchByDlznikCol")
                                    {
                                        searchDlznikType = item as ComboBoxItemViewModel;
                                    }

                                    if (item.FieldName == "MappedDlznikCol")
                                    {
                                        mappedDlznik = item as ComboBoxItemViewModel;
                                    }

                                    if (item.FieldName == "ExCol")
                                    {
                                        exCol = item as TextBoxItemViewModel;
                                    }

                                    if (searchDlznik != null && mappedDlznik != null && searchDlznikType != null)
                                    {
                                        break;
                                    }
                                }
                            }
                        }
                    }

                    string error = SearchDlznik(docInfo, indexer, exCol, menoDlznikaItem, mappedDlznik, searchDlznik, searchDlznikType, poleVecData);

                    if (!string.IsNullOrEmpty(error))
                    {
                        errorMessage.AppendLine(error);
                    }
                }

                string errorExekutor = SetExekutorAndUrad(indexer, poleVecData);

                if (!string.IsNullOrEmpty(errorExekutor))
                {
                    errorMessage.AppendLine(errorExekutor);
                }

                TextBoxItemViewModel dadavatelItem = indexer["Exekutor", null] as TextBoxItemViewModel;

                SearchDodavatel(indexer, dadavatelItem, poleVecData);

                CreateAndSetDovodZastavenia(indexer);

                if (indexer.Name != "Invoices" && indexer.Name != "Refundacie" && indexer.Name != "RefundacieSP")
                {
                    if (!CreateAndSetDocumentTypeItem(indexer, docInfo, poleVecData, GetSubDocumentTypes(indexer)))
                    {
                        if (indexer.Name != "Dolozka" && indexer.Name != "Priloha")
                        {
                            errorMessage.AppendLine("Súvislosť medzi typom dokumentu a podtypom nebola rozpoznaná!");
                        }
                    }

                    HierarchicalComboBoxItemViewModel documentTypeTemp = indexer["DocumentType", null] as HierarchicalComboBoxItemViewModel;

                    if (documentTypeTemp != null)
                    {
                        documentTypeTemp.TreeViewItems.SelectionChanged -= DocumentType_SelectionChanged;
                        documentTypeTemp.TreeViewItems.SelectionChanged += DocumentType_SelectionChanged;
                    }

                    if (indexer.Name == "ImportDocs1")
                    {
                        CreateAndSetDanovyUradItem(indexer);
                    }

                    CreateAndSetExekutorItem(indexer);

                    CreateAndSetExekutorskyUradItem(indexer);

                    CreateAndSetSudItem(indexer);

                }
                else
                {
                    // invoice

                    CreateAndSetInvoiceDocType(indexer);

                    TextBoxItemViewModel vs = indexer["VariabileSymbol", null] as TextBoxItemViewModel;

                    if (vs != null && string.IsNullOrEmpty(vs.TextValue) && poleVecData != null && !string.IsNullOrEmpty(poleVecData["VS"]))
                    {
                        vs.TextValue = poleVecData["VS"];
                    }

                    TextBoxItemViewModel danovyDokladItm = indexer["DanovyDoklad", null] as TextBoxItemViewModel;

                    string defaultInvoiceDocType = "0";

                    if (danovyDokladItm != null && danovyDokladItm.TextValue != null && danovyDokladItm.TextValue.StartsWith("DANOVYDOKLAD"))
                    {
                        defaultInvoiceDocType = "1";
                    }

                    //if (indexer.Name == "Refundacie")
                    //{
                    //    defaultInvoiceDocType = "2";
                    //}

                    //if (indexer.Name == "RefundacieSP")
                    //{
                    //    defaultInvoiceDocType = "5";
                    //}

                    ComboBoxItemViewModel invoiceDocTypeItm = indexer["InvoiceDocTypeLkp", null] as ComboBoxItemViewModel;

                    if (invoiceDocTypeItm != null)
                    {
                        foreach (var item in invoiceDocTypeItm.Items)
                        {
                            if (item.Id == defaultInvoiceDocType)
                            {
                                item.IsSelected = true;
                                break;
                            }
                        }
                    }

                    LineItemViewModel invoiceItems = indexer["InvoiceLineItems", string.Empty] as LineItemViewModel;

                    if (invoiceItems != null && indexer.Name == "Invoices")
                    {
                        int rwCount = invoiceItems.RowsCount;

                        for (int i = 0; i < rwCount; i++)
                        {
                            SelectableItemCollection<ParentItemViewModel> row = invoiceItems.GetLine(i);

                            foreach (var item in row)
                            {
                                if (item.FieldName == "MappedDlznikCol")
                                {
                                    ComboBoxItemViewModel mappedDlznik = item as ComboBoxItemViewModel;

                                    mappedDlznik.Items.SelectionChanged -= DlznikCombo_SelectionChanged;
                                    mappedDlznik.Items.SelectionChanged += DlznikCombo_SelectionChanged;
                                }
                            }
                        }

                        MapExToDlzniziByDodavatelID(indexer);
                    }
                }


                bool odPOstupcuState = false;

                if (metadata["ContainerSenderId"] != null && metadata["ContainerSenderId"].Value != null)
                {
                    // hladanie postupcu
                    string senderID = metadata["ContainerSenderId"].Value.ToString().ToLower();

                    bool exactPostupca = false;

                    if (!string.IsNullOrEmpty(senderID))
                    {
                        if (senderID.StartsWith("icoexact:"))
                        {
                            string[] parts = senderID.Split(new char[] { '/' }, StringSplitOptions.RemoveEmptyEntries);

                            if (parts.Length > 0)
                            {
                                senderID = parts[parts.Length - 1].TrimStart('0');

                                //exactPostupca = true;
                            }
                        }
                        else
                        {
                            if (senderID.Contains("ico:"))
                            {
                                string[] parts = senderID.Split(new char[] { '/' }, StringSplitOptions.RemoveEmptyEntries);

                                if (parts.Length > 0)
                                {
                                    senderID = parts[parts.Length - 1].TrimStart('0');
                                }
                            }
                        }

                        List<string> postupcovia = new List<string>(ExekucieBatchPlugin.ConfigurationDataStatic.VybraniPostupcovia.Split(new char[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries));

                        foreach (var postupca in postupcovia)
                        {
                            string postupcaICO = postupca.TrimStart('0');

                            if (postupcaICO == senderID)
                            {
                                foreach (var documentInfo in batchInfo.Documents)
                                {
                                    string recoPath = OCRObject.GetRecoResultDataFilePath(documentInfo);

                                    if (File.Exists(recoPath))
                                    {
                                        List<OCRObject> ocrObjectsForDoc = null;

                                        ocrObjectsForDoc = OCRObject.LoadResultDataForDocument(recoPath);

                                        if (ocrObjectsForDoc != null && ocrObjectsForDoc.Count > 0)
                                        {
                                            if (documentInfo.Pages != null && documentInfo.Pages.Count > 0)
                                            {
                                                try
                                                {
                                                    //TextBoxItemViewModel docTypeSearch = indexer["TypDokumentuID", null] as TextBoxItemViewModel;
                                                    //TextBoxItemViewModel subDocTypeSearch = indexer["TypDokumentuSubID", null] as TextBoxItemViewModel;

                                                    ResultItem recoDocType = null;
                                                    ResultItem recoDocSubType = null;

                                                    PageInfo pageInfo = documentInfo.Pages[0];

                                                    if (pageInfo != null &&
                                                        pageInfo.ExtendedNode != null &&
                                                        pageInfo.ExtendedNode.Attributes["ProcessingObjectID"] != null)
                                                    {
                                                        string pageId = pageInfo.ExtendedNode.Attributes["ProcessingObjectID"].Value;

                                                        foreach (var ocrObject in ocrObjectsForDoc)
                                                        {
                                                            if (ocrObject.ObjectID == pageId && ocrObject.ResultData != null)
                                                            {
                                                                if (ocrObject.ResultData["TypDokumentu"] != null)
                                                                {
                                                                    recoDocType = ocrObject.ResultData["TypDokumentu"];
                                                                }

                                                                if (ocrObject.ResultData["SubTypDokumentu"] != null)
                                                                {
                                                                    recoDocSubType = ocrObject.ResultData["SubTypDokumentu"];
                                                                }
                                                            }
                                                        }
                                                    }



                                                    string docTypeText = (recoDocType != null) ? recoDocType.TextValue : string.Empty;
                                                    Rectangle zone = (recoDocType != null) ? recoDocType.Zone : Rectangle.Empty;
                                                    List<string> docSubTypeTexts = new List<string>();
                                                    List<Rectangle> docSubTypeZones = new List<Rectangle>();
                                                    List<Tuple<string, string>> subTypeIDs = new List<Tuple<string, string>>();
                                                    List<Tuple<string, string>> validatedTypeIDs = new List<Tuple<string, string>>();
                                                    List<Rectangle> validatedDocSubTypeZones = new List<Rectangle>();

                                                    List<Rectangle> docSubTypeZonesFound = new List<Rectangle>();

                                                    if (recoDocSubType != null)
                                                    {
                                                        if (!string.IsNullOrEmpty(recoDocSubType.TextValue))
                                                        {
                                                            docSubTypeTexts.Add(recoDocSubType.TextValue);
                                                            docSubTypeZones.Add(recoDocSubType.Zone);
                                                        }

                                                        if (recoDocSubType.Alternatives != null && recoDocSubType.Alternatives.Count > 0)
                                                        {
                                                            foreach (var alt in recoDocSubType.Alternatives)
                                                            {
                                                                if (alt.Value != null && alt.Value.ToString().Length > 0)
                                                                {
                                                                    docSubTypeTexts.Add(alt.Value.ToString());
                                                                    docSubTypeZones.Add(alt.Zone);
                                                                }
                                                            }
                                                        }
                                                    }

                                                    //if (!File.Exists(recoPath))
                                                    //{
                                                    //    if (docTypeSearch != null && !string.IsNullOrEmpty(docTypeSearch.TextValue))
                                                    //    {
                                                    //        docTypeText = (docTypeSearch != null) ? docTypeSearch.TextValue : string.Empty;
                                                    //        zone = (docTypeSearch != null) ? docTypeSearch.Zone : Rectangle.Empty;
                                                    //    }

                                                    //    if (subDocTypeSearch != null)
                                                    //    {
                                                    //        if (!string.IsNullOrEmpty(subDocTypeSearch.TextValue))
                                                    //        {
                                                    //            docSubTypeTexts.Add(subDocTypeSearch.TextValue);
                                                    //            docSubTypeZones.Add(subDocTypeSearch.Zone);
                                                    //        }
                                                    //    }
                                                    //}

                                                    List<string> docTypeID = new List<string>();

                                                    if (!string.IsNullOrEmpty(docTypeText))
                                                    {
                                                        List<string> docIDs = SearchByTextInDB<string>(docTypeMapping, docTypeText);

                                                        if (docIDs != null && docIDs.Count > 0)
                                                        {
                                                            foreach (var docID in docIDs)
                                                            {
                                                                if (!string.IsNullOrEmpty(docID) && !docTypeID.Contains(docID))
                                                                {
                                                                    docTypeID.Add(docID);
                                                                }
                                                            }
                                                        }

                                                        if (recoDocType != null && recoDocType.Alternatives != null)
                                                        {
                                                            foreach (var alt in recoDocType.Alternatives)
                                                            {

                                                                if (alt.Value != null && !string.IsNullOrEmpty(alt.Value.ToString()))
                                                                {
                                                                    List<string> tempIds = SearchByTextInDB<string>(docTypeMapping, alt.Value.ToString());

                                                                    if (tempIds != null && tempIds.Count > 0)
                                                                    {
                                                                        foreach (var docID in tempIds)
                                                                        {
                                                                            if (!string.IsNullOrEmpty(docID) && !docTypeID.Contains(docID))
                                                                            {
                                                                                docTypeID.Add(docID);
                                                                            }
                                                                        }
                                                                    }
                                                                }
                                                            }
                                                        }
                                                    }

                                                    if (docSubTypeTexts != null && docSubTypeTexts.Count > 0)
                                                    {
                                                        for (int i = 0; i < docSubTypeTexts.Count; i++)
                                                        {
                                                            var txt = docSubTypeTexts[i];

                                                            List<Tuple<string, string>> newDocIDs = SearchByTextInDB<Tuple<string, string>>(subDocTypeMapping, txt);

                                                            if (newDocIDs == null || newDocIDs.Count == 0)
                                                            {
                                                                continue;
                                                            }

                                                            Tuple<string, string> newDocID = null;

                                                            foreach (var newDocIDTemp in newDocIDs)
                                                            {
                                                                foreach (var subID in subTypeIDs)
                                                                {
                                                                    if (CompareDocumentID(subID, newDocIDTemp))
                                                                    {
                                                                        newDocID = newDocIDTemp;
                                                                        break;
                                                                    }
                                                                }

                                                                if (newDocID == null)
                                                                {
                                                                    subTypeIDs.Add(newDocIDTemp);
                                                                    docSubTypeZonesFound.Add(docSubTypeZones[i]);

                                                                    if (docTypeID.Contains(newDocIDTemp.Item1))
                                                                    {
                                                                        validatedDocSubTypeZones.Add(docSubTypeZones[i]);
                                                                        validatedTypeIDs.Add(newDocIDTemp);
                                                                    }
                                                                }
                                                            }
                                                        }

                                                        foreach (var item in validatedTypeIDs)
                                                        {
                                                            if (documentSubTypesPostupcoviaAll.Contains(item.Item2))
                                                            {
                                                                // nastav dokumenty od postupcu
                                                                odPOstupcuState = true;

                                                                break;
                                                            }
                                                        }
                                                    }
                                                }
                                                catch (Exception ex)
                                                {
                                                    MainProperties.FormatMessageTextToLog(ex.ToString(), true, true, null, MainProperties.MainPropertiesGlobal.LogDirectory, Environment.UserName, false);
                                                }
                                            }

                                            if (odPOstupcuState)
                                            {
                                                break;
                                            }
                                        }
                                    }
                                }


                                break;
                            }
                        }
                    }
                }

                if (postupcaGlobal)
                {
                    odPOstupcuState = true;
                }

                ComboBoxItemViewModel odPostupcuCheck = indexer["OdPostupcuCheck", null] as ComboBoxItemViewModel;

                if (odPostupcuCheck != null)
                {
                    indexer.ControlItems.Remove(odPostupcuCheck);
                }

                CreateCheckBoxOdPostupcu(indexer, odPOstupcuState);

                if (odPOstupcuState)
                {
                    ParentItemViewModel pItem = indexer["OdPostupcuCheck", null];

                    if (pItem != null)
                    {
                        pItem.IndexerControl = indexer;
                    }

                    PostupcaModified(indexer["OdPostupcuCheck", null]);
                }

                ComboBoxItemViewModel odPostupcuCheck2 = indexer["OdPostupcuCheck", null] as ComboBoxItemViewModel;

                if (odPostupcuCheck2 != null)
                {
                    odPostupcuCheck2.Items.SelectionChanged -= Items_PostupcaSelectionChanged;
                    odPostupcuCheck2.Items.SelectionChanged += Items_PostupcaSelectionChanged;
                }

                if (indexer.Name != "Invoices" && indexer.Name != "Refundacie" && indexer.Name != "RefundacieSP")
                {
                    ComboBoxItemViewModel odPostupcuCheck4 = indexer["OdPostupcuCheck", null] as ComboBoxItemViewModel;

                    if (odPostupcuCheck4 != null && odPostupcuCheck4.Items != null && odPostupcuCheck4.Items.SelectedItem != null && odPostupcuCheck4.Items.SelectedItem.Id == "1")
                    {
                        errorMessage.AppendLine("Povinná verifikácia: Špeciálne spracovanie  - ZOUNEK od Postupcu");
                    }
                }

                DateTimeItemViewModel datumVydaniaBest = indexer["DatumVydania", null] as DateTimeItemViewModel;
                DateTimeItemViewModel datumVydania = indexer["DatumVydaniaTemp", null] as DateTimeItemViewModel;

                if (datumVydaniaBest != null && (datumVydaniaBest.Date == null || !datumVydaniaBest.Date.HasValue))
                {
                    if (datumVydania != null && datumVydania.Date != null && datumVydania.Date.HasValue)
                    {
                        datumVydaniaBest.Zone = datumVydania.Zone;
                        datumVydaniaBest.PageFileNameWithoutExtension = datumVydania.PageFileNameWithoutExtension;
                        datumVydaniaBest.Date = datumVydania.Date;
                    }
                }

                // UBL e-faktúra: upozornenia (neznáma sadzba DPH, nesprávny odberateľ) do zoznamu chýb pod indexerom
                if (indexer.Name == "Invoices")
                {
                    AppendUblWarnings(indexer, errorMessage);
                }

                if (indexer.Name == "Invoices" /*|| indexer.Name == "Refundacie"*/)
                {
                    //bool ignore = false;

                    //CheckBoxItemViewModel ignoreRZ = indexer["IgnoreRZExport", null] as CheckBoxItemViewModel;

                    //if (ignoreRZ != null && ignoreRZ.IsChecked)
                    //{
                    //    ignore = true;
                    //}

                    //if (!ignore)
                    {
                        errorMessage.Insert(0, "Skontrolujte všetky polia danej faktúry!\n");
                    }
                }

                vizualnaKontrola.ErrorMessageProperty = errorMessage.ToString().Trim();

                vizualnaKontrola.TreeViewItems.Childs.Clear();

                vizualnaKontrola.TreeViewItems.Childs.Add(new HierarchicalItem()
                {
                    ID = "",
                    DisplayValue = "Potrebná vizuálna kontrola",
                    IsSelected = !string.IsNullOrEmpty(vizualnaKontrola.ErrorMessageProperty)
                });

                vizualnaKontrola.TreeViewItems.Childs.Add(new HierarchicalItem()
                {
                    ID = "1",
                    DisplayValue = "Skontrolované systémom / Vizuálna kontrola",
                    IsSelected = string.IsNullOrEmpty(vizualnaKontrola.ErrorMessageProperty)
                });

                if (string.IsNullOrEmpty(vizualnaKontrola.ErrorMessageProperty))
                {
                    vizualnaKontrola.ErrorMessageProperty = "Vizuálne skontrolujte polia!";
                }

                vizualnaKontrola.TreeViewItems = vizualnaKontrola.TreeViewItems;

                //CreateOdberatelAddressItem(indexer);

                CreateDodavatelAddressItem(indexer);

                if (indexer.Name == "RefundacieSP")
                {
                    UpdateDodavatelRefundacieSP(indexer);
                }

                if (indexer.Name == "Invoices" && indexer["InvoiceButtons", null] == null)
                {
                    LineItemViewModel btns = new LineItemViewModel()
                    {
                        Label = string.Empty,
                        FieldName = "InvoiceButtons",
                        ColumnSpacing = 10
                    };

                    btns.Columns.Add(new ButtonItemViewModel()
                    {
                        ButtonImageDataBase64String = @"iVBORw0KGgoAAAANSUhEUgAAACAAAAAgCAYAAABzenr0AAAAAXNSR0IArs4c6QAAASBJREFUWEft1rEuBVEQBuDv9p5Eq9GpJRQSpVCLUkGjp/AICpVGIkGp8QBaD6DxAh6ASfYkY92z18qNbc5JttnMnPn/f/6Z3ZmJz2zi+hqApkBToCkwpMA27tOiOsVFZXFdYx9vWMd7FxfvXwfyqotoBY+4xMPXs4Y77OClByKAHmMLR1jFQZdzhj181DZuTYEoeIXNHpvbDlC+LwDsdkVPEoBgPy/+G5YagMyqoK/J2VcgCjxhIfsIHAMgs+sr2vfA+W/YLxNABhTtC/aHuMEGnjuP/PDCGAUWOjo5P3ofp3ijmrsME85jH87PE1FtXw3AmDHMALLz83SMViAuDdRhpnKGFlHElN6XuS8k/uSBf/tTax+jpkBToCnQFJhcgU+XvkwhaO1g7AAAAABJRU5ErkJggg==",
                        ButtonLabel = "Prepočítať sumy podľa DPH 0 %",
                        FieldName = "InvoiceButtons_0"
                    });

                    btns.Columns.Add(new ButtonItemViewModel()
                    {
                        ButtonImageDataBase64String = @"iVBORw0KGgoAAAANSUhEUgAAACAAAAAgCAYAAABzenr0AAAAAXNSR0IArs4c6QAAASVJREFUWEft1iFOxEAUh/HfehQOwQWwGBRcAFAIBAFNkAgwKAx4LkBCsgYFJBgMeCwHwHABgoaXTJNJYbrths2aqWxnOl+/938vHZnzNZrz+SpANVANVANdBrZwlw2qL6zj9Y/hdY19vGMNH2lN3H/DZWngdQGcpE3Fzel5gB5jE0dYwQFWcYY9fE4DEPS3Py+6nzCuA2AnHRrQDUCv/SUDC7jBeUF5ztQ2EM+e+nx9LCwBLOERi1hOp5121LKdgYue9ooAUb8X7GYl6KU0q/0hxtjAc8rIrywMmQN5fbti0YDGmiYbxW4YChAv7eqKPPl5RxThSwARrKusp/uGMi9T3h1TGWgPou0JLdnu+4B++M8MzOTvbUgGKkA1UA1UA9XATAx8AxpLQCFZCeU6AAAAAElFTkSuQmCC",
                        ButtonLabel = "Prepočítať sumy podľa DPH 5 %",
                        FieldName = "InvoiceButtons_10"
                    });

                    btns.Columns.Add(new ButtonItemViewModel()
                    {
                        ButtonImageDataBase64String = @"iVBORw0KGgoAAAANSUhEUgAAACAAAAAgCAYAAABzenr0AAAAAXNSR0IArs4c6QAAAXRJREFUWEftla9KhUEQxX+3ij6AxQewajAJgkVQQTAoiD6ANoMWuwab1aBFm6CCRRBMFqsPYPEFLmbvgZ3LOOx+WOQrs3Dh8u38Oefsmd0BPa9Bz/1JAKlAKpAKeAXmgFdgolxOx8BZ+T8NvAEzlb14lx0Bp8A3sAi8lwB9nwX2fIIBsAYHwMPoZ2C2gBfgEXgqgGKsr6e8S2BllDMPHAKrwBRwA2wDXzUAay54WAKugA+ngs9r7QnACbADLLma+yXZFB3XaplwMrCOLO+ADSev7UcFNgEdZZW9kloApMhtOEPFi/kucB3P0iGMHlhusW8BUPN7YL34ofZgCojWL0NVAuUXYy9jCvwnsGBeiAoY+q7m6iOQF75Q41lXPa1n5w35YTwNHsBfmxsAc7iZNmLw7P1EeHMODYAfO42hX2bIc3ckXRNiucZezvfTUVXAzBVZ2GUUL6IuE6qGZ29zbz06PdA4yv/7nI9RKpAKpAKpQO8K/ADKXFQhjV8wewAAAABJRU5ErkJggg==",
                        ButtonLabel = "Prepočítať sumy podľa DPH 23 %",
                        FieldName = "InvoiceButtons_20"
                    });

                    //btns.Columns.Add(new ButtonItemViewModel()
                    //{
                    //    ButtonImageDataBase64String = @"iVBORw0KGgoAAAANSUhEUgAAACAAAAAgCAYAAABzenr0AAAAyklEQVR42tWWSQKAIAwD4f+PjhcPiA1N2ZSelJo6dhFy+thycQ3HrxhuDQotWnGyIU7OWgTA1a8GcC0CgIaujslivfRqDyDZsOo6y5SbAebrAbAytQ2A3h8DUKdwtAnNEnxivwVA5Yega5UCTMcC1fPvNRWLYX3IQxftegWgtRHJAOFAveAzS6CshUpQ+lkTwnnG/VGpYxjdlmU7BmCZHQXADizqSE4BiLxoG4Dl6zqUjgCU/tDEjPRAd9qPzsAve2DrFFj6bQBL7ALT/nghnIA8zgAAAABJRU5ErkJggg==",
                    //    ButtonLabel = "Hľadať podľa EX značky",
                    //    FieldName = "InvoiceButtons_Search_BY_EX"
                    //});

                    btns.Columns.Add(new ButtonItemViewModel()
                    {
                        ButtonImageDataBase64String = @"iVBORw0KGgoAAAANSUhEUgAAACAAAAAgCAYAAABzenr0AAAC60lEQVR42u3Ve0hTURwH8O/+0pr5R2KWgSQZSU+oKCMiwaIUtbQ/8tnclqHielkhFeKrskx7LBy10kTMsKSSHiJEBUVqsijDlCxERFN0+Fql293p7DJ1t5zXy1Ur8Afbvef8zuOzc8+5k0BgFBYW5tFLvLWokclkCULHsA0JX4M7yT4jExrmbsCg01LExsayOa1WC4eBRkj11cPNNWFZVYJAvIDbx9aTkKTr7P2lgqdQqVQwGAxsWSqVQq1W45Dcny3fz9mPiOwa3jEFAYqOrCM7wmPws7MOL5pm4WObAye/wn0Qvl4/4DhvJSpKbiE6t3ZyAQUH1pAACvje8QEgxM4oEsx2W4UnFCC/optcgDZ+NQmIjIGh/T0HUN6+ETV6b3vdNKVpvhPaC7yAvH3LSWCkAv1t7ziAlE8KnE3cBJOZgDEDDP0y0byZ3p/LZzelpuy0Hy+CF3BZ5k2CouToa9VxAKkNSmQkrMWXjl4Mmcz0Q2CkmMVuznB0mIMz116ziAfnt4+L4AXkhC8hQdFy9LTUcgBpjUpkJ/mguaMfg4x5FMEQeM13pqtCcOGGDo8vBUpEAbJ2e5JgmQL65rccQHqjAuqTW9DS1YchI8GQDcJkXYnMq1WozAsRB8gI9iA7Y+To/lpD5x8FZDTIoc3chtbuAXZyow3CSBGeFHAq+yWe39wjDpDi7052yRXoaqrmAuplKMoNRJveArAs/SjCSBEers44mlaJV8XR4gAntrqREIUSnZ/fcOrT66JQqgnFtx4DTCbCQViuC12ckJj8CNX3lOIAx31dSahS+Ud9wt1FeJgfhs5eA/vMTdYNOIxYQAHKg2XQlceJAyRtdrH99xuJSmkqKor3wmw5+9bzzwy/E2iBYYCIuBLUVajEAezFMr+LY8J+C039s8Pi3gNTHTOAiQDIOH2JnXHs1YsCSATkpg0wVn7Ck08WwLaNkHEFA/j6Cfrl/+UK/JN7YFpPwVh9pwUwpTED+OuAX8LQdjB3YFZBAAAAAElFTkSuQmCC",
                        ButtonLabel = "Pridať EX značky z 'Clipboard-u'",
                        FieldName = "InvoiceButtons_AddEXByClipboard"
                    });

                    btns.Columns.Add(new ButtonItemViewModel()
                    {
                        ButtonImageDataBase64String = @"iVBORw0KGgoAAAANSUhEUgAAACAAAAAgCAYAAABzenr0AAAAfElEQVR42u3VwQ6AIAwDUPn/j54XT2YrdcCCobuoUcxbh7Fd+bLn2AbeMbRYgLMARj73ubHfABDqjD0gwJaAKSWAAFsBDNxbDrDOdTmgrFgASgj9qrsjZvcAA0DnYUOZjrMAL6kyQLie/QqimU8DeBG903EjXDWCshJAgBu5NjohuLp/cAAAAABJRU5ErkJggg==",
                        ButtonLabel = "Pridať predvolenú hodnotu do stĺpca Suma s DPH",
                        FieldName = "InvoiceButtons_DefaultAmount"
                    });

                    btns.Columns.Add(new ButtonItemViewModel()
                    {
                        ButtonImageDataBase64String = @"iVBORw0KGgoAAAANSUhEUgAAACAAAAAgCAYAAABzenr0AAAAm0lEQVR42u3Vyw2AIAwAULudO3l2J7fDiJBoQNLSD2Dg4AXaPrVVWBovGAHgNLGlpL7wut/1jw0wMbKAWDyugDABJMW1EBPQbQ94wHVpOQUvSDgr/k2oSSSKqE0ihuAkEEFw74CNGOJvOAFdAFwh/qsRUQ1KBQBhzwyQ20ePpxTgeYaUm9MDlNfxnyfQZQ+YTkEu3gSgtiagOeAEXZ47IfduQBcAAAAASUVORK5CYII=",
                        ButtonLabel = "Hľadať podľa EX značky",
                        FieldName = "InvoiceButtons_Search_BY_EX"
                    });

                    btns.InsertRow(0, btns.AddNewLine());
                    btns.HideHeader(btns.GetLine(0));

                    btns.UpdateTableLineWithDefaults(btns.GetLine(0));
                    btns.UpdateLineAndRowIndex();

                    ParentItemViewModel invoiceItems = indexer["InvoiceLineItems", string.Empty];

                    if (invoiceItems != null)
                    {
                        indexer.ControlItems.Insert(indexer.ControlItems.IndexOf(invoiceItems), btns);
                    }
                }

                DocumentType_SelectionChanged(null, null);

                return returnValueFromInvoices;
            }
            catch (Exception ex)
            {
                MainProperties.FormatMessageTextToLog(docInfo.BatchName + ": " + ex.ToString(), true, true, null, MainProperties.MainPropertiesGlobal.LogDirectory, Environment.UserName, false);
                throw;
            }
        }

        private void Items_PostupcaSelectionChanged(object sender, EventArgs e)
        {
            if (lastIndexer == null)
            {
                return;
            }

            ComboBoxItemViewModel odPostupcuCheck = lastIndexer["OdPostupcuCheck", null] as ComboBoxItemViewModel;

            if (odPostupcuCheck != null)
            {
                odPostupcuCheck.IndexerControl = lastIndexer;

                PostupcaModified(odPostupcuCheck);
            }
        }

        List<DataRow> GetDocumentTypes(IndexerViewModel indexer)
        {
            ComboBoxItemViewModel odPostupcuCheck = indexer["OdPostupcuCheck", null] as ComboBoxItemViewModel;

            if (odPostupcuCheck != null)
            {
                if (odPostupcuCheck != null && odPostupcuCheck.Items != null && odPostupcuCheck.Items.SelectedItem != null && odPostupcuCheck.Items.SelectedItem.Id == "1")
                {
                    return documentTypesPostupcovia;
                }
                else
                {
                    return documentTypes;
                }
            }

            return documentTypes;
        }

        //internal static List<DataRow> GetDocumentTypes(ExportObject exportObject)
        //{
        //    BoolItem odPostupcuCheck = exportObject["OdPostupcuCheck"] as BoolItem;

        //    if (odPostupcuCheck != null)
        //    {
        //        if (odPostupcuCheck.Value)
        //        {
        //            return documentTypesPostupcovia;
        //        }
        //        else
        //        {
        //            return documentTypes;
        //        }
        //    }

        //    return documentTypes;
        //}

        List<DataRow> GetSubDocumentTypes(IndexerViewModel indexer)
        {
            ComboBoxItemViewModel odPostupcuCheck = indexer["OdPostupcuCheck", null] as ComboBoxItemViewModel;

            if (odPostupcuCheck != null)
            {
                if (odPostupcuCheck != null && odPostupcuCheck.Items != null && odPostupcuCheck.Items.SelectedItem != null && odPostupcuCheck.Items.SelectedItem.Id == "1")
                {
                    return documentSubTypesPostupcovia;
                }
                else
                {
                    return documentSubTypes;
                }
            }

            return documentSubTypes;
        }

        internal static List<DataRow> GetSubDocumentTypes(ExportObject exportObject)
        {
            SelectedItems odPostupcuCheck = exportObject["OdPostupcuCheck"] as SelectedItems;

            if (odPostupcuCheck != null)
            {
                if (odPostupcuCheck.Values != null && odPostupcuCheck.Values.Count > 0 && odPostupcuCheck.Values[0].Id == "1")
                {
                    return documentSubTypesPostupcovia;
                }
                else
                {
                    return documentSubTypes;
                }
            }

            return documentSubTypes;
        }

        private static void CreateCheckBoxOdPostupcu(IndexerViewModel indexer, bool initialState = false)
        {
            if (indexer.Name != "Invoices" && indexer.Name != "Refundacie" && indexer.Name != "RefundacieSP")
            {
                ComboBoxItemViewModel odPostupcuCheck = indexer["OdPostupcuCheck", null] as ComboBoxItemViewModel;

                ParentItemViewModel poznamka = indexer["Poznamka", null];

                if (poznamka != null)
                {
                    if (odPostupcuCheck == null)
                    {
                        odPostupcuCheck = new ComboBoxItemViewModel()
                        {
                            FieldName = "OdPostupcuCheck",
                            Label = "Špeciálne spracovanie  - ZOUNEK od Postupcu",
                            Exportable = true
                        };

                        odPostupcuCheck.Items.Add(new DataValueItem()
                        {
                            Id = "0",
                            IsSelected = !initialState,
                            Text = "Nie"
                        });

                        odPostupcuCheck.Items.Add(new DataValueItem()
                        {
                            Id = "1",
                            IsSelected = initialState,
                            Text = "Áno"
                        });

                        if (indexer["OdPostupcuCheck", null] != null)
                        {
                            indexer.ControlItems.Remove(indexer["OdPostupcuCheck", null]);
                        }

                        indexer.ControlItems.Insert(indexer.ControlItems.IndexOf(poznamka) + 1, odPostupcuCheck);
                    }
                }
            }
        }

        public static DataRow GetCSVColumns(string batchName, string csvFilePath, ref List<DataRow> csvData)
        {
            DataRow header = null;

            CultureInfo skCulture = CultureInfo.GetCultureInfo("sk-SK");

            Encoding skCodePage = Encoding.GetEncoding(skCulture.TextInfo.ANSICodePage);

            List<string> csvLines = new List<string>(File.ReadAllLines(csvFilePath, skCodePage));

            int rowID = 1;

            foreach (var line in csvLines)
            {
                if (!string.IsNullOrEmpty(line))
                {
                    string[] parts = line.Split(new string[] { ";" }, StringSplitOptions.None);

                    if (parts.Length <= 0)
                    {
                        continue;
                    }

                    if (header == null)
                    {
                        header = new DataRow();

                        foreach (var column in parts)
                        {
                            if (column == null || column.Trim().Length == 0)
                            {
                                throw new Exception("Názov stĺpca v hlavičke je prázdny! " + batchName);
                            }

                            header.Columns.Add(column.Trim());
                            header.Cells.Add("");
                            header.ID = "HEADER";
                        }
                    }
                    else
                    {
                        if (parts.Length != header.Columns.Count)
                        {
                            throw new Exception("Počet buniek sa nerovná počtu stĺpcov! " + batchName + ", číslo riadku" + rowID.ToString());
                        }

                        DataRow lineData = new DataRow()
                        {
                            ID = rowID.ToString()
                        };

                        rowID++;

                        lineData.Columns.AddRange(header.Columns);

                        foreach (var cell in parts)
                        {
                            lineData.Cells.Add(cell == null ? "" : cell.Trim());
                        }

                        csvData.Add(lineData);
                    }
                }
            }

            return header;
        }

        private void CreateAndSetInvoiceDocType(IndexerViewModel indexer)
        {
            ComboBoxItemViewModel invoiceDocTypeItm = indexer["InvoiceDocTypeLkp", null] as ComboBoxItemViewModel;

            if (invoiceDocTypeItm != null)
            {
                invoiceDocTypeItm.Items.Clear();

                foreach (var invDocType in invoiceDocTypes)
                {
                    invoiceDocTypeItm.Items.Add(new DataValueItem()
                    {
                        Id = invDocType.ID,
                        Text = invDocType["Label"]
                    });
                }
            }
        }

        private static void CreateOdberatelAddressItem(IndexerViewModel indexer)
        {
            ParentItemViewModel addressFromOCR = indexer["AdresaOdberatela", null];

            LineItemViewModel address = indexer["AdresaOdberatelaTable", null] as LineItemViewModel;

            if (addressFromOCR != null && address == null)
            {
                addressFromOCR.Hidden = true;

                address = new LineItemViewModel()
                {
                    Label = "Adresa odberateľa",
                    FieldName = "AdresaOdberatelaTable",
                    IsTable = false,
                    Margin = "5",
                    TableIsFixed = true,
                    ColumnSpacing = 2
                };

                TextBoxItemViewModel ulica = new TextBoxItemViewModel()
                {
                    FieldName = "UlicaOdberatela",
                    Label = "Ulica",
                    MinimalWidth = 40,
                    MaxWidth = 40,
                    AllwaysColumnAutoWidth = true,
                    Required = true
                };

                TextBoxItemViewModel psc = new TextBoxItemViewModel()
                {
                    FieldName = "PSCOdberatela",
                    Label = "PSČ",
                    MinimalWidth = 20,
                    MaxWidth = 20,
                    AllwaysColumnAutoWidth = true,
                    Required = true
                };

                TextBoxItemViewModel mesto = new TextBoxItemViewModel()
                {
                    FieldName = "MestoOdberatela",
                    Label = "Mesto",
                    MaxWidth = 40,
                    MinimalWidth = 40,
                    AllwaysColumnAutoWidth = true,
                    Required = true
                };

                address.Columns.Add(ulica);
                address.Columns.Add(psc);
                address.Columns.Add(mesto);

                address.InsertRow(0, address.AddNewLine());
                address.ShowHeader(address.GetLine(0));

                address.UpdateTableLineWithDefaults(address.GetLine(0));
                address.UpdateLineAndRowIndex();

                SelectableItemCollection<ParentItemViewModel> row = address.GetLine(0);

                ulica = row[0] as TextBoxItemViewModel;
                psc = row[1] as TextBoxItemViewModel;
                mesto = row[2] as TextBoxItemViewModel;

                if (addressFromOCR.RecognizedValue != null && addressFromOCR.RecognizedValue.AddressCandidates != null && addressFromOCR.RecognizedValue.AddressCandidates.Count > 0)
                {
                    string street = string.Empty;
                    Rectangle streerArea = Rectangle.Empty;

                    string houseNumber = string.Empty;
                    Rectangle houseNumberArea = Rectangle.Empty;

                    if (addressFromOCR.RecognizedValue.AddressCandidates[0].Street != null)
                    {
                        street = string.IsNullOrEmpty(addressFromOCR.RecognizedValue.AddressCandidates[0].Street.Value) ? string.Empty : addressFromOCR.RecognizedValue.AddressCandidates[0].Street.Value;
                        streerArea = addressFromOCR.RecognizedValue.AddressCandidates[0].Street.Area;
                    }

                    if (addressFromOCR.RecognizedValue.AddressCandidates[0].HouseNumber != null)
                    {
                        houseNumber = string.IsNullOrEmpty(addressFromOCR.RecognizedValue.AddressCandidates[0].HouseNumber.Value) ? string.Empty : addressFromOCR.RecognizedValue.AddressCandidates[0].HouseNumber.Value;
                        houseNumberArea = addressFromOCR.RecognizedValue.AddressCandidates[0].HouseNumber.Area;
                    }


                    if (!streerArea.IsEmpty && !houseNumberArea.IsEmpty)
                    {
                        ulica.Zone = Rectangle.Union(streerArea, houseNumberArea);
                    }
                    else
                    {
                        if (!streerArea.IsEmpty)
                        {
                            ulica.Zone = streerArea;
                        }
                        else
                        {
                            if (!houseNumberArea.IsEmpty)
                            {
                                ulica.Zone = houseNumberArea;
                            }
                        }
                    }

                    ulica.TextValue = (street + " " + houseNumber).Trim();
                    ulica.PageFileNameWithoutExtension = addressFromOCR.PageFileNameWithoutExtension;

                    if (addressFromOCR.RecognizedValue.AddressCandidates[0].PostalCode != null)
                    {
                        if (!addressFromOCR.RecognizedValue.AddressCandidates[0].PostalCode.Area.IsEmpty)
                        {
                            psc.Zone = addressFromOCR.RecognizedValue.AddressCandidates[0].PostalCode.Area;
                        }

                        psc.TextValue = addressFromOCR.RecognizedValue.AddressCandidates[0].PostalCode.Value;
                        psc.PageFileNameWithoutExtension = addressFromOCR.PageFileNameWithoutExtension;
                    }

                    if (addressFromOCR.RecognizedValue.AddressCandidates[0].Municipality != null)
                    {
                        if (!addressFromOCR.RecognizedValue.AddressCandidates[0].Municipality.Area.IsEmpty)
                        {
                            mesto.Zone = addressFromOCR.RecognizedValue.AddressCandidates[0].Municipality.Area;
                        }
                        mesto.TextValue = addressFromOCR.RecognizedValue.AddressCandidates[0].Municipality.Value;
                        mesto.PageFileNameWithoutExtension = addressFromOCR.PageFileNameWithoutExtension;
                    }
                }
                else
                {
                    if (addressFromOCR != null && addressFromOCR.RecognizedValue != null && !string.IsNullOrEmpty(addressFromOCR.RecognizedValue.TextValue))
                    {
                        string addressText = TextSupport.RemoveDiacritics(addressFromOCR.RecognizedValue.TextValue.ToLower(), false);

                        if (addressText.Contains("cintorinska"))
                        {
                            ulica.TextValue = "Cintorínska";
                            ulica.Zone = addressFromOCR.RecognizedValue.Zone;
                            ulica.PageFileNameWithoutExtension = addressFromOCR.PageFileNameWithoutExtension;
                        }

                        if (addressText.Contains("21"))
                        {
                            ulica.TextValue += " 21";
                        }

                        if (addressText.Contains("bratislava"))
                        {
                            mesto.TextValue = "Bratislava";
                            mesto.Zone = addressFromOCR.RecognizedValue.Zone;
                            mesto.PageFileNameWithoutExtension = addressFromOCR.PageFileNameWithoutExtension;
                        }

                        if (addressText.Replace(" ", "").Contains("81499"))
                        {
                            psc.TextValue = "814 99";
                            psc.Zone = addressFromOCR.RecognizedValue.Zone;
                            psc.PageFileNameWithoutExtension = addressFromOCR.PageFileNameWithoutExtension;
                        }
                    }
                }

                indexer.ControlItems.Insert(indexer.ControlItems.IndexOf(addressFromOCR), address);
            }
        }


        private static void CreateDodavatelAddressItem(IndexerViewModel indexer)
        {
            ParentItemViewModel addressFromOCR = indexer["AdresaDodavatelaOCR", null];
            LineItemViewModel address = indexer["AdresaDodavatela", null] as LineItemViewModel;

            if (addressFromOCR != null && address == null)
            {
                address = new LineItemViewModel()
                {
                    Label = "Adresa dodávateľa",
                    FieldName = "AdresaDodavatela",
                    IsTable = false,
                    Margin = "5",
                    TableIsFixed = true,
                    ColumnSpacing = 2
                };

                TextBoxItemViewModel ulica = new TextBoxItemViewModel()
                {
                    FieldName = "Ulica",
                    Label = "Ulica",
                    MinimalWidth = 40,
                    MaxWidth = 40,
                    AllwaysColumnAutoWidth = true,
                    Required = true
                };

                TextBoxItemViewModel psc = new TextBoxItemViewModel()
                {
                    FieldName = "PSC",
                    Label = "PSČ",
                    MinimalWidth = 20,
                    MaxWidth = 20,
                    AllwaysColumnAutoWidth = true,
                    Required = true
                };

                TextBoxItemViewModel mesto = new TextBoxItemViewModel()
                {
                    FieldName = "Mesto",
                    Label = "Mesto",
                    MaxWidth = 40,
                    MinimalWidth = 40,
                    AllwaysColumnAutoWidth = true,
                    Required = true
                };

                TextBoxItemViewModel stat = new TextBoxItemViewModel()
                {
                    FieldName = "Stat",
                    Label = "Štát",
                    MaxWidth = 30,
                    MinimalWidth = 30,
                    AllwaysColumnAutoWidth = true
                };

                address.Columns.Add(ulica);
                address.Columns.Add(psc);
                address.Columns.Add(mesto);
                address.Columns.Add(stat);

                address.InsertRow(0, address.AddNewLine());
                address.ShowHeader(address.GetLine(0));

                address.UpdateTableLineWithDefaults(address.GetLine(0));
                address.UpdateLineAndRowIndex();

                SelectableItemCollection<ParentItemViewModel> row = address.GetLine(0);

                ulica = row[0] as TextBoxItemViewModel;
                psc = row[1] as TextBoxItemViewModel;
                mesto = row[2] as TextBoxItemViewModel;
                stat = row[3] as TextBoxItemViewModel;

                if (addressFromOCR.RecognizedValue != null && addressFromOCR.RecognizedValue.AddressCandidates != null && addressFromOCR.RecognizedValue.AddressCandidates.Count > 0)
                {
                    string street = string.Empty;
                    Rectangle streerArea = Rectangle.Empty;

                    string houseNumber = string.Empty;
                    Rectangle houseNumberArea = Rectangle.Empty;

                    if (addressFromOCR.RecognizedValue.AddressCandidates[0].Street != null)
                    {
                        street = string.IsNullOrEmpty(addressFromOCR.RecognizedValue.AddressCandidates[0].Street.Value) ? string.Empty : addressFromOCR.RecognizedValue.AddressCandidates[0].Street.Value;
                        streerArea = addressFromOCR.RecognizedValue.AddressCandidates[0].Street.Area;
                    }

                    if (addressFromOCR.RecognizedValue.AddressCandidates[0].HouseNumber != null)
                    {
                        houseNumber = string.IsNullOrEmpty(addressFromOCR.RecognizedValue.AddressCandidates[0].HouseNumber.Value) ? string.Empty : addressFromOCR.RecognizedValue.AddressCandidates[0].HouseNumber.Value;
                        houseNumberArea = addressFromOCR.RecognizedValue.AddressCandidates[0].HouseNumber.Area;
                    }


                    if (!streerArea.IsEmpty && !houseNumberArea.IsEmpty)
                    {
                        ulica.Zone = Rectangle.Union(streerArea, houseNumberArea);
                    }
                    else
                    {
                        if (!streerArea.IsEmpty)
                        {
                            ulica.Zone = streerArea;
                        }
                        else
                        {
                            if (!houseNumberArea.IsEmpty)
                            {
                                ulica.Zone = houseNumberArea;
                            }
                        }
                    }

                    ulica.TextValue = (street + " " + houseNumber).Trim();
                    ulica.PageFileNameWithoutExtension = addressFromOCR.PageFileNameWithoutExtension;

                    if (addressFromOCR.RecognizedValue.AddressCandidates[0].PostalCode != null)
                    {
                        if (!addressFromOCR.RecognizedValue.AddressCandidates[0].PostalCode.Area.IsEmpty)
                        {
                            psc.Zone = addressFromOCR.RecognizedValue.AddressCandidates[0].PostalCode.Area;
                        }

                        psc.TextValue = addressFromOCR.RecognizedValue.AddressCandidates[0].PostalCode.Value;
                        psc.PageFileNameWithoutExtension = addressFromOCR.PageFileNameWithoutExtension;
                    }

                    if (addressFromOCR.RecognizedValue.AddressCandidates[0].Municipality != null)
                    {
                        if (!addressFromOCR.RecognizedValue.AddressCandidates[0].Municipality.Area.IsEmpty)
                        {
                            mesto.Zone = addressFromOCR.RecognizedValue.AddressCandidates[0].Municipality.Area;
                        }
                        mesto.TextValue = addressFromOCR.RecognizedValue.AddressCandidates[0].Municipality.Value;
                        mesto.PageFileNameWithoutExtension = addressFromOCR.PageFileNameWithoutExtension;
                    }

                    if (addressFromOCR.RecognizedValue.AddressCandidates[0].Country != null &&
                         !addressFromOCR.RecognizedValue.AddressCandidates[0].Country.Area.IsEmpty)
                    {
                        stat.Zone = addressFromOCR.RecognizedValue.AddressCandidates[0].Country.Area;
                        stat.TextValue = addressFromOCR.RecognizedValue.AddressCandidates[0].Country.Value;
                        stat.PageFileNameWithoutExtension = addressFromOCR.PageFileNameWithoutExtension;
                    }
                }

                indexer.ControlItems.Insert(indexer.ControlItems.IndexOf(addressFromOCR), address);
            }
        }

        private void DocumentType_SelectionChanged(object sender, EventArgs e)
        {
            try
            {
                if (lastIndexer == null)
                {
                    return;
                }

                HierarchicalComboBoxItemViewModel exekutor = lastIndexer["ExekutorLookup", null] as HierarchicalComboBoxItemViewModel;

                HierarchicalComboBoxItemViewModel docTypeMain = lastIndexer["DocumentType", null] as HierarchicalComboBoxItemViewModel;

                bool hasError = false;

                if (exekutor != null && docTypeMain != null &&
                    exekutor.TreeViewItems != null &&
                     (exekutor.TreeViewItems.SelectedItems == null ||
                       exekutor.TreeViewItems.SelectedItems.Count == 0 ||
                       exekutor.TreeViewItems.SelectedItems[0] == null ||
                       string.IsNullOrEmpty(exekutor.TreeViewItems.SelectedItems[0].ID)))
                {
                    if (docTypeMain.TreeViewItems == null ||
                        docTypeMain.TreeViewItems.SelectedItems == null ||
                        docTypeMain.TreeViewItems.SelectedItems.Count != 1 ||
                        docTypeMain.TreeViewItems.SelectedItems[0] == null)
                    {
                        int docTypeID = -1;

                        if (docTypeMain.TreeViewItems.SelectedItems != null &&
                            docTypeMain.TreeViewItems.SelectedItems.Count > 0 &&
                            docTypeMain.TreeViewItems.SelectedItems[0] != null &&
                            !int.TryParse(docTypeMain.TreeViewItems.SelectedItems[0].ID, out docTypeID))
                        {
                            docTypeID = -1;
                        }

                        if (docTypeID == -1 || ExekucieBatchPlugin.ConfigurationDataStatic.IDPovinnyExekutor.Contains(docTypeID))
                        {
                            exekutor.Required = true;

                            exekutor.ErrorMessageProperty = "Pre zadaný typ dokladu je pole Exekútor povinné!";

                            exekutor.TreeViewItems = exekutor.TreeViewItems;

                            hasError = true;
                        }
                    }
                }

                if (!hasError)
                {
                    if (exekutor != null)
                    {
                        exekutor.Required = false;
                        exekutor.ErrorMessageProperty = "";
                        //exekutor.DisplayErrorMessage = "";

                        exekutor.TreeViewItems = exekutor.TreeViewItems;
                    }
                }

                if (docTypeMain != null &&
                    docTypeMain.TreeViewItems != null &&
                    docTypeMain.TreeViewItems.SelectedItems != null &&
                    docTypeMain.TreeViewItems.SelectedItems.Count == 1 &&
                    !string.IsNullOrEmpty(docTypeMain.TreeViewItems.SelectedItems[0].ID))
                {
                    int docId = -1;

                    if (int.TryParse(docTypeMain.TreeViewItems.SelectedItems[0].ID, out docId))
                    {
                        TextBoxItemViewModel zamestnavatel = lastIndexer["NazovZamestnavatela", null] as TextBoxItemViewModel;

                        if (zamestnavatel != null && ExekucieBatchPlugin.ConfigurationDataStatic != null)
                        {
                            if (ExekucieBatchPlugin.ConfigurationDataStatic.IDDocTypesToKeepZamestnavatel.Contains(docId))
                            {
                                if (string.IsNullOrEmpty(zamestnavatel.TextValue) && zamestnavatel.RecognizedValue != null)
                                {
                                    zamestnavatel.TextValue = zamestnavatel.RecognizedValue.TextValue;
                                    zamestnavatel.Zone = zamestnavatel.RecognizedValue.Zone;
                                }
                            }
                            else
                            {
                                zamestnavatel.TextValue = string.Empty;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                GScanEnterprise.Assets.Dialogs.MyMessageBox.Show(ex.ToString(), "Spracovanie XLS pre fakturu", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information, System.Windows.MessageBoxResult.OK, System.Windows.MessageBoxOptions.DefaultDesktopOnly, true);
            }
        }

        private void AppendComboDlznikEventsForInvoice(IndexerViewModel indexer)
        {
            LineItemViewModel invoiceItems = indexer["InvoiceLineItems", string.Empty] as LineItemViewModel;

            if (invoiceItems != null)
            {
                int rwCount = invoiceItems.RowsCount;

                for (int i = 0; i < rwCount; i++)
                {
                    SelectableItemCollection<ParentItemViewModel> row = invoiceItems.GetLine(i);

                    foreach (var item in row)
                    {
                        if (item.FieldName == "MappedDlznikCol")
                        {
                            ComboBoxItemViewModel mappedDlznik = item as ComboBoxItemViewModel;

                            mappedDlznik.Items.SelectionChanged -= DlznikCombo_SelectionChanged;
                            mappedDlznik.Items.SelectionChanged += DlznikCombo_SelectionChanged;
                        }
                    }
                }
            }
        }

        private void MapExToDlzniziByDodavatelID(IndexerViewModel indexer)
        {
            LineItemViewModel invoiceItems = indexer["InvoiceLineItems", string.Empty] as LineItemViewModel;

            ComboBoxItemViewModel dodavatel = indexer["MappedDodavatel", null] as ComboBoxItemViewModel;

            string exekutorIDByDodavatel = GetExekutorIDByDodavatelID(dodavatel);

            if (invoiceItems != null)
            {
                for (int i = 0; i < invoiceItems.RowsCount; i++)
                {
                    TextBoxItemViewModel exItem = null;
                    ComboBoxItemViewModel mappedPovinny = null;
                    TextBoxItemViewModel serachByName = null;

                    SelectableItemCollection<ParentItemViewModel> row = invoiceItems.GetLine(i);

                    foreach (var col in row)
                    {
                        if (col.FieldName == "ExCol")
                        {
                            exItem = col as TextBoxItemViewModel;
                        }
                        if (col.FieldName == "MappedDlznikCol")
                        {
                            mappedPovinny = col as ComboBoxItemViewModel;
                        }
                        if (col.FieldName == "SearchTextDlznikCol")
                        {
                            serachByName = col as TextBoxItemViewModel;
                        }
                    }

                    if (exItem != null && mappedPovinny != null && serachByName != null)
                    {
                        string ex = exItem.TextValue.Trim().Replace(" ", "").ToUpper();

                        if (!string.IsNullOrEmpty(ex))
                        {
                            List<DataRow> dlznici = GetDlzniciByEX(exekutorIDByDodavatel, ex);

                            if (dlznici != null)
                            {
                                SetDlznik(mappedPovinny, serachByName, dlznici, false);
                            }
                        }
                    }
                }
            }
        }

        private static string SetExekutorAndUrad(IndexerViewModel indexer, DataRow poleVecData)
        {
            string exekutorId = string.Empty;

            string errorString = string.Empty;

            TextBoxItemViewModel exekutorItem = indexer["Exekutor", null] as TextBoxItemViewModel;

            TextBoxItemViewModel spisovaZnackaEx = indexer["SpisovaZnackaEX", null] as TextBoxItemViewModel;

            TextBoxItemViewModel exekutorICO = indexer["ExekutorICO", null] as TextBoxItemViewModel;

            List<string> exICOs = new List<string>();

            if (poleVecData != null && !string.IsNullOrEmpty(poleVecData["ICO"]))
            {
                exICOs.Add(poleVecData["ICO"]);
            }

            if (exekutorICO != null && exekutorICO.TextValue.Replace(" ", "").Trim().Length > 0)
            {
                string icoTemp = exekutorICO.TextValue.Replace(" ", "").Trim().ToUpper();

                if (!string.IsNullOrEmpty(icoTemp) && !exICOs.Contains(icoTemp))
                {
                    exICOs.Add(icoTemp);
                }

                if (exekutorICO.RecognizedValue != null && exekutorICO.RecognizedValue.Alternatives != null)
                {
                    foreach (var alt in exekutorICO.RecognizedValue.Alternatives)
                    {
                        if (alt.Value is string)
                        {
                            string tempVal = alt.Value.ToString().Replace(" ", "").Trim().ToUpper();

                            if (!string.IsNullOrEmpty(tempVal) && !exICOs.Contains(tempVal))
                            {
                                exICOs.Add(tempVal);
                            }
                        }
                    }
                }
            }

            List<DataRow> exekutoriFound = null;

            if (spisovaZnackaEx != null && !string.IsNullOrEmpty(spisovaZnackaEx.TextValue))
            {
                exekutoriFound = BatchPlugin.AdvanceFind(spisovaZnackaEx.TextValue.Replace(" ", "").Trim().ToUpper(), SearchTypeAdvanceFind.ExekutorIDByEx);
            }

            List<string> valuesToSearch = new List<string>();

            if (exekutorItem != null && string.IsNullOrEmpty(exekutorItem.Tag1))
            {
                Dictionary<string, DataRow> rowsByICO = new Dictionary<string, DBLookups.DataRow>();

                foreach (var rw in exekutori)
                {
                    if (!string.IsNullOrEmpty(rw["s_ico"]))
                    {
                        string tempICO = rw["s_ico"].Replace(" ", "").Trim().ToUpper();

                        foreach (var ico in exICOs)
                        {
                            if (ico == tempICO && !rowsByICO.ContainsKey(ico))
                            {
                                rowsByICO.Add(ico, rw);
                            }
                        }
                    }
                }

                if (rowsByICO != null && rowsByICO.Count == 1)
                {
                    exekutorItem.Tag1 = rowsByICO.Values.First<DataRow>().ID;

                    exekutorId = exekutorItem.Tag1;
                }
                else
                {
                    if (exekutoriFound != null && exekutoriFound.Count == 1)
                    {
                        exekutorItem.Tag1 = exekutoriFound[0].ID;

                        exekutorId = exekutorItem.Tag1;
                    }
                    else
                    {
                        if (!string.IsNullOrEmpty(exekutorItem.TextValue))
                        {
                            valuesToSearch.Add(exekutorItem.TextValue);

                            if (exekutorItem.RecognizedValue != null && exekutorItem.RecognizedValue.Alternatives != null && exekutorItem.RecognizedValue.Alternatives.Count > 0)
                            {
                                foreach (var txt in exekutorItem.RecognizedValue.Alternatives)
                                {
                                    if (txt.Value != null && txt.Value.ToString().Length > 0)
                                    {
                                        valuesToSearch.Add(txt.Value.ToString());
                                    }
                                }
                            }

                            foreach (var txtValue in valuesToSearch)
                            {
                                List<DataRow> rows = null;

                                string[] parts = txtValue.Replace('@', ' ').Replace("###", "@").Split('@');

                                foreach (var txtValuePart in parts)
                                {
                                    rows = BatchPlugin.AdvanceFind(txtValuePart, SearchTypeAdvanceFind.Exekutori);

                                    if (rows != null && rows.Count > 0)
                                    {
                                        List<DataRow> validatedExZn = new List<DataRow>();
                                        List<DataRow> validatedICO = new List<DataRow>();

                                        foreach (var ico in exICOs)
                                        {
                                            foreach (var row in rows)
                                            {
                                                if (!string.IsNullOrEmpty(row["s_ico"]) &&
                                                    row["s_ico"].Replace(" ", "").Trim().ToUpper() == ico)
                                                {
                                                    validatedICO.Add(row);
                                                }
                                            }
                                        }

                                        if (exekutoriFound != null)
                                        {
                                            foreach (var exek in exekutoriFound)
                                            {
                                                foreach (var row in rows)
                                                {
                                                    if (exek.ID == row.ID)
                                                    {
                                                        validatedExZn.Add(row);
                                                    }
                                                }
                                            }
                                        }

                                        if (validatedExZn.Count == 1 || validatedICO.Count == 1)
                                        {
                                            if (validatedICO.Count == 1)
                                            {
                                                exekutorItem.Tag1 = validatedICO[0]["nl_partner_id"];
                                                exekutorId = exekutorItem.Tag1;
                                                break;
                                            }

                                            if (validatedExZn.Count == 1)
                                            {
                                                exekutorItem.Tag1 = validatedExZn[0]["nl_partner_id"];
                                                exekutorId = exekutorItem.Tag1;
                                                break;
                                            }
                                        }
                                        else
                                        {
                                            errorString = "Exekútor nebol overený na základe IČO-a alebo spisovej značky EX!";
                                        }

                                        //exekutorItem.TextValue = row["SUBJ_Text"];
                                        exekutorItem.Tag1 = rows[0]["nl_partner_id"];

                                        exekutorId = exekutorItem.Tag1;

                                        break;
                                    }
                                }

                                if (rows != null)
                                {
                                    break;
                                }
                            }
                        }
                    }
                }
            }

            string exekutorUradID = string.Empty;

            if (!string.IsNullOrEmpty(exekutorId))
            {
                foreach (var exekutor in exekutori)
                {
                    if (exekutor.ID == exekutorId)
                    {
                        if (!string.IsNullOrEmpty(exekutor["ni_exekutorsky_urad_id"]))
                        {
                            exekutorUradID = exekutor["ni_exekutorsky_urad_id"];
                        }

                        break;
                    }
                }
            }

            TextBoxItemViewModel exUradItem = indexer["ExekutorksyUrad", null] as TextBoxItemViewModel;

            if (exUradItem != null && string.IsNullOrEmpty(exUradItem.Tag1))
            {
                if (!string.IsNullOrEmpty(exekutorUradID))
                {
                    exUradItem.Tag1 = exekutorUradID;
                }
                else
                {
                    if (!string.IsNullOrEmpty(exUradItem.TextValue))
                    {
                        string textToSearch = TextSupport.RemoveDiacritics(exUradItem.TextValue.ToLower(), false);

                        int ret = PhrasesBrowser.CheckStringDifference("exekutorsky urad", textToSearch, 2);

                        if (ret >= 0 && ret <= 2)
                        {
                            textToSearch = string.Empty;
                        }

                        List<DataRow> rows = BatchPlugin.AdvanceFind(textToSearch, SearchTypeAdvanceFind.ExekutorskyUrad);

                        if (rows != null && rows.Count > 0)
                        {
                            exUradItem.Tag1 = rows[0]["SUBJ_ID"];

                            errorString += " Exekútorský úrad nebol overený pomocou exekútora!";
                            errorString = errorString.Trim();
                        }
                    }
                }
            }

            return errorString;
        }

        private void SearchBy_SelectionChanged(object sender, EventArgs e)
        {
            Dispatcher.CurrentDispatcher.Invoke(new Action(() =>
            {
                SelectableItemCollection<DataValueItem> searchByItems = sender as SelectableItemCollection<DataValueItem>;

                if (lastIndexer != null && searchByItems.SelectedItem != null && searchByItems.SelectedItem.Id == "EX")
                {
                    LineItemViewModel searchLine = lastIndexer["TableDlznikSearch", string.Empty] as LineItemViewModel;

                    if (searchLine != null)
                    {
                        TextBoxItemViewModel searchByText = searchLine[0, "SearchTextDlznik"] as TextBoxItemViewModel;

                        if (searchByText != null)
                        {
                            TextBoxItemViewModel spisovaZnacka = lastIndexer["SpisovaZnackaEX", string.Empty] as TextBoxItemViewModel;
                            if (spisovaZnacka != null)
                            {
                                searchByText.Zone = spisovaZnacka.Zone;
                                searchByText.TextValue = spisovaZnacka.TextValue;

                                this.SearchDlznikBtn_ButtonPressed(null, null);
                            }
                        }
                    }
                }

            }), DispatcherPriority.ApplicationIdle);
        }

        /// <summary>
        /// Predvyplní indexer "Invoices" z UBL e-faktúry (metadáta "UBLInvoiceData" z ImporterXZEP).
        /// Hodnoty z XML majú prednosť pred OCR. Prevedie sa iba raz – pri opätovnom otvorení dokumentu
        /// sa už neprepisujú opravy operátora (príznak v skrytom poli "UBLSource").
        /// </summary>
        private static void TryTransformUblInvoiceFromXml(IndexerViewModel indexer, ScanObjectInputMetadata metadata)
        {
            try
            {
                if (metadata == null || metadata["UBLInvoiceData"] == null || metadata["UBLInvoiceData"].Value == null)
                {
                    return;
                }

                string ublXmlStr = metadata["UBLInvoiceData"].Value.ToString();

                if (string.IsNullOrEmpty(ublXmlStr))
                {
                    return;
                }

                TextBoxItemViewModel ublSource = GetOrCreateHiddenText(indexer, "UBLSource");

                if (ublSource.TextValue == "1")
                {
                    // už prevedené pri predchádzajúcom otvorení
                    return;
                }

                XmlDocument xmlDoc = new XmlDocument();
                xmlDoc.LoadXml(ublXmlStr);

                UBLInvoiceData d = ObjectSerializer.ObjectSerializer.Load<UBLInvoiceData>(xmlDoc);

                if (d == null)
                {
                    return;
                }

                CheckBoxItemViewModel fromXml = indexer["XMLSource", null] as CheckBoxItemViewModel;

                if (fromXml != null)
                {
                    fromXml.IsChecked = true;
                }

                // --- hlavička
                SetUblText(indexer, "Invoicenumber", d.CisloFaktury);
                SetUblText(indexer, "VariabileSymbol", d.VariabilnySymbol);
                SetUblText(indexer, "IBAN", d.IBAN);

                SetUblText(indexer, "ICODodavatel", d.Dodavatel.ICO);
                SetUblText(indexer, "DICDodavatel", d.Dodavatel.DIC);
                SetUblText(indexer, "ICDPHDodavatel", d.Dodavatel.ICDPH);

                // odberateľ musí byť Slovenská konsolidačná – nezhodné polia ostanú prázdne, operátor dostane upozornenie
                GetOrCreateHiddenText(indexer, "UBLOdberatelWarning").TextValue = SetUblOdberatel(indexer, d.Odberatel);

                // názov dodávateľa – len ak ho OCR nenašlo (pole slúži aj na dohľadanie v SearchDodavatel)
                SetUblDodavatelName(indexer, d.Dodavatel.Nazov);

                // adresa dodávateľa – tabuľka AdresaDodavatela sa inak vytvára až neskôr z OCR (CreateDodavatelAddressItem)
                SetUblDodavatelAddress(indexer, d.Dodavatel);

                DateTime? vatDateValue = d.DatumDodania ?? d.DatumVystavenia;

                DateTimeItemViewModel vatDate = indexer["VATDate", null] as DateTimeItemViewModel;

                if (vatDate != null && vatDateValue.HasValue)
                {
                    vatDate.Date = vatDateValue;
                }

                // dátum vystavenia / splatnosti – názvy polí sa hľadajú podľa FieldName / Label profilu
                SetUblDate(indexer, d.DatumVystavenia, "dátum vystavenia", "vystaven", "issue", "invoicedate");
                SetUblDate(indexer, d.DatumSplatnosti, "dátum splatnosti", "splatn", "duedate", "due", "maturity");

                SetUblText(indexer, "TotalSum", UblAmount(d.SumaSDPH));
                SetUblText(indexer, "DPH", UblAmount(d.SumaDPH));

                // --- základy a DPH podľa sadzieb (zvýšená / znížená podľa konfigurácie – ZvysenaDanString / ZnizenaDanString, 0 %)
                decimal znizenaDan = ExekucieBatchPlugin.ConfigurationDataStatic.GetZnizenaDan(vatDateValue);
                decimal zvysenaDan = ExekucieBatchPlugin.ConfigurationDataStatic.GetZvysenaDan(vatDateValue);

                UBLVatBreakdown vatBreakdown = UBLVatBreakdown.Compute(d, zvysenaDan, znizenaDan);

                foreach (var rate in vatBreakdown.UnknownRates)
                {
                    MainProperties.FormatMessageTextToLog("UBL faktúra " + d.CisloFaktury + ": neznáma sadzba DPH " + UblRate(rate) + " %", true, true, null, MainProperties.MainPropertiesGlobal.LogDirectory, Environment.UserName, false);
                }

                // sadzby mimo konfigurácie (napr. 19 %) – uložené v skrytom poli, operátor dostane upozornenie pri otvorení dokumentu
                GetOrCreateHiddenText(indexer, "UBLUnknownVatRates").TextValue = string.Join(";", vatBreakdown.UnknownRates.Select(r => UblRate(r)));

                SetUblText(indexer, "ZakladZaD", UblAmount(vatBreakdown.ZakladZaD));
                SetUblText(indexer, "DPH_ZaD", UblAmount(vatBreakdown.DphZaD));
                SetUblText(indexer, "ZakladZnD", UblAmount(vatBreakdown.ZakladZnD));
                SetUblText(indexer, "DPH_ZnD", UblAmount(vatBreakdown.DphZnD));
                SetUblText(indexer, "ZakladBez", UblAmount(vatBreakdown.ZakladBez));

                // --- rekapitulácia DPH (VATSummary)
                LineItemViewModel vatSummary = indexer["VATSummary", string.Empty] as LineItemViewModel;

                if (vatSummary != null && d.RekapitulaciaDPH.Count > 0)
                {
                    ResetUblTable(vatSummary, d.RekapitulaciaDPH.Count);

                    for (int i = 0; i < d.RekapitulaciaDPH.Count; i++)
                    {
                        UBLTaxSubtotal t = d.RekapitulaciaDPH[i];
                        SelectableItemCollection<ParentItemViewModel> row = vatSummary.GetLine(i);

                        SetUblCell(row, "SumWithoutVAT", UblAmount(t.Zaklad));
                        SetUblCell(row, "VATRate", UblRate(t.Sadzba));
                        SetUblCell(row, "VATAmount", UblAmount(t.DPH));
                        SetUblCell(row, "PartialAmount", UblAmount(t.Zaklad + t.DPH));
                    }

                    vatSummary.UpdateLineAndRowIndex();
                }

                // --- riadky faktúry (InvoiceLineItems) – jeden riadok za každú položku UBL
                LineItemViewModel invoiceItems = indexer["InvoiceLineItems", string.Empty] as LineItemViewModel;

                // spisová značka EX / ER z poznámky hlavičky – exekútori ju uvádzajú tam, nie v položkách.
                // Použije sa iba, ak je v hlavičke jediná (pri viacerých konaniach na faktúre by sa nedala priradiť položkám).
                string headerText = (d.Poznamka + " " + d.PlatobnePodmienky).Trim();
                List<string> headerEx = FindUblSpisoveZnacky(headerText, true);
                List<string> headerEr = FindUblSpisoveZnacky(headerText, false);
                string headerExSingle = headerEx.Count == 1 ? headerEx[0] : string.Empty;
                string headerErSingle = headerEr.Count == 1 ? headerEr[0] : string.Empty;
                string firstEx = string.Empty;
                string firstEr = string.Empty;

                // povinný z poznámky hlavičky („… voči pov. Meno Priezvisko, nar. 1987“)
                string povinny = FindUblPovinny(headerText);

                if (invoiceItems != null && d.Polozky.Count > 0)
                {
                    ResetUblTable(invoiceItems, d.Polozky.Count);

                    for (int i = 0; i < d.Polozky.Count; i++)
                    {
                        UBLInvoiceLine line = d.Polozky[i];
                        SelectableItemCollection<ParentItemViewModel> row = invoiceItems.GetLine(i);

                        decimal vat = Math.Round(line.SumaBezDPH * line.SadzbaDPH / 100m, 2, MidpointRounding.AwayFromZero);

                        SetUblCell(row, "WithoutVATCol", UblAmount(line.SumaBezDPH));
                        SetUblCell(row, "VATRateCol", UblRate(line.SadzbaDPH));
                        SetUblCell(row, "VAT", UblAmount(vat));
                        SetUblCell(row, "SumWithVATCol", UblAmount(line.SumaBezDPH + vat));

                        // spisová značka EX / ER z názvu alebo popisu položky, inak z poznámky hlavičky
                        string lineText = (line.Nazov + " " + line.Popis).Trim();

                        List<string> lineEx = FindUblSpisoveZnacky(lineText, true);
                        string ex = lineEx.Count > 0 ? lineEx[0] : headerExSingle;

                        if (!string.IsNullOrEmpty(ex))
                        {
                            SetUblCell(row, "ExCol", ex);

                            if (firstEx.Length == 0)
                            {
                                firstEx = ex;
                            }
                        }

                        // meno povinného z hlavičky do stĺpca „Hľadať text“ – len pre riadky, ktoré nemajú vlastnú EX značku
                        // (povinný z hlavičky patrí ku konaniu z hlavičky). Pri dohľadaní podľa EX (MapExToDlzniziByDodavatelID)
                        // sa podľa neho vyberie správny dlžník a operátor ho vidí aj pri ručnom hľadaní.
                        if (!string.IsNullOrEmpty(povinny) && lineEx.Count == 0)
                        {
                            SetUblCellIfEmpty(row, "SearchTextDlznikCol", povinny);
                        }

                        List<string> lineEr = FindUblSpisoveZnacky(lineText, false);
                        string er = lineEr.Count > 0 ? lineEr[0] : headerErSingle;

                        if (!string.IsNullOrEmpty(er))
                        {
                            SetUblCell(row, "ErCol", er);

                            if (firstEr.Length == 0)
                            {
                                firstEr = er;
                            }
                        }
                    }

                    invoiceItems.UpdateLineAndRowIndex();
                }

                // skryté polia spisovej značky (podľa nich sa pri exporte a kontrole určuje, či faktúra patrí ku konaniu)
                if (firstEx.Length == 0)
                {
                    firstEx = headerExSingle;
                }

                if (firstEr.Length == 0)
                {
                    firstEr = headerErSingle;
                }

                SetUblTextIfEmpty(indexer, "SpisovaZnackaEX", firstEx);
                SetUblTextIfEmpty(indexer, "SpisovaZnackaEREk", firstEr);

                if (headerEx.Count > 1 || headerEr.Count > 1)
                {
                    GetOrCreateHiddenText(indexer, "UBLSpisoveZnackyWarning").TextValue =
                        "V poznámke faktúry je viac spisových značiek (" + string.Join(", ", headerEx.Concat(headerEr)) + ") – priraďte ich k položkám ručne!";
                }

                // meno dlžníka – podľa neho a podľa EX sa potom v OnLoad dohľadá dlžník (SearchDlznik, MapExToDlzniziByDodavatelID)
                if (!string.IsNullOrEmpty(povinny))
                {
                    SetUblTextIfEmpty(indexer, "NazovDlznika", povinny);
                }

                // poznámka: poznámka hlavičky a platobné podmienky (každý riadok zvlášť),
                // potom každá položka na samostatnom riadku – názov a popis oddelené medzerou (ako text položiek z OCR šablóny)
                TextBoxItemViewModel poznamka = indexer["Poznamka", null] as TextBoxItemViewModel;

                if (poznamka != null && string.IsNullOrWhiteSpace(poznamka.TextValue))
                {
                    List<string> lines = new List<string>();

                    foreach (string text in new string[] { d.Poznamka, d.PlatobnePodmienky })
                    {
                        foreach (string l in (text ?? string.Empty).Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                        {
                            string t = l.Trim().TrimEnd(';').Trim();

                            if (t.Length > 0 && !lines.Contains(t))
                            {
                                lines.Add(t);
                            }
                        }
                    }

                    lines.AddRange(d.Polozky
                        .Select(p =>
                        {
                            string nazov = (p.Nazov ?? string.Empty).Trim();
                            string popis = (p.Popis ?? string.Empty).Trim();
                            return (popis == nazov ? nazov : nazov + " " + popis).Trim();
                        })
                        .Where(n => n.Length > 0));

                    poznamka.TextValue = string.Join(Environment.NewLine, lines);
                }

                ublSource.TextValue = "1";
            }
            catch (Exception ex)
            {
                MainProperties.FormatMessageTextToLog("UBL faktúra: " + ex.ToString(), true, true, null, MainProperties.MainPropertiesGlobal.LogDirectory, Environment.UserName, false);
            }
        }

        /// <summary>Nastaví počet riadkov tabuľky na rowsCount (prvý riadok sa ponechá, ostatné sa zmažú / pridajú).</summary>
        /// <summary>
        /// Ak dokument pochádza z UBL e-faktúry (metadáta "UBLInvoiceData") a ešte nebol prevedený,
        /// prepne indexer na profil "Invoices" (rovnako ako sa XML upovedomenie prepína na "upovedomenie").
        /// </summary>
        private static void TrySwitchToInvoicesProfileForUbl(IndexerViewModel indexer, DocumentInfo docInfo, FullBatchInfo batchInfo)
        {
            try
            {
                if (indexer.Name == "Invoices" || currentConfiguration == null || currentConfiguration.Profiles == null)
                {
                    return;
                }

                // už prevedené pri predchádzajúcom otvorení (operátor mohol profil zmeniť ručne)
                TextBoxItemViewModel ublSource = indexer["UBLSource", null] as TextBoxItemViewModel;

                if (ublSource != null && ublSource.TextValue == "1")
                {
                    return;
                }

                if (docInfo == null || docInfo.Pages == null || docInfo.Pages.Count == 0 || docInfo.Pages[0].ExtendedNode == null)
                {
                    return;
                }

                XmlNode extData = docInfo.Pages[0].ExtendedNode;

                if (extData.Attributes["InputMetadata"] == null || string.IsNullOrEmpty(extData.Attributes["InputMetadata"].Value))
                {
                    return;
                }

                XmlDocument xmlDoc = new XmlDocument();
                xmlDoc.LoadXml(extData.Attributes["InputMetadata"].Value);

                ScanObjectInputMetadata metadata = ObjectSerializer.ObjectSerializer.Load<ScanObjectInputMetadata>(xmlDoc);

                if (metadata == null || metadata["UBLInvoiceData"] == null || metadata["UBLInvoiceData"].Value == null ||
                    string.IsNullOrEmpty(metadata["UBLInvoiceData"].Value.ToString()))
                {
                    return;
                }

                foreach (var profile in currentConfiguration.Profiles)
                {
                    if (profile.Name == "Invoices")
                    {
                        indexer.ControlItems.Clear();

                        IndexerViewModel profileToCopy = ObjectSerializer.ObjectSerializer.DeepClone<IndexerViewModel>(profile);

                        indexer.ControlItems.AddRange(profileToCopy.ControlItems);

                        indexer.Name = profile.Name;
                        indexer.GuidID = profile.GuidID;
                        indexer.Header = profile.Header;

                        if (batchInfo != null)
                        {
                            DocumentObject.UpdateDefaultValuesForProfile(indexer, new List<StickyObject>(), docInfo, currentConfiguration, docInfo.BatchName, batchInfo.BatchTypeFileName);
                        }

                        return;
                    }
                }

                MainProperties.FormatMessageTextToLog("UBL faktúra: v konfigurácii chýba profil 'Invoices'", true, true, null, MainProperties.MainPropertiesGlobal.LogDirectory, Environment.UserName, false);
            }
            catch (Exception ex)
            {
                MainProperties.FormatMessageTextToLog("UBL faktúra (prepnutie profilu): " + ex.ToString(), true, true, null, MainProperties.MainPropertiesGlobal.LogDirectory, Environment.UserName, false);
            }
        }

        private static TextBoxItemViewModel GetOrCreateHiddenText(IndexerViewModel indexer, string fieldName)
        {
            TextBoxItemViewModel item = indexer[fieldName, null] as TextBoxItemViewModel;

            if (item == null)
            {
                item = new TextBoxItemViewModel()
                {
                    FieldName = fieldName,
                    Label = fieldName,
                    Hidden = true,
                    MinimalWidth = 40,
                    MaxWidth = 40,
                    MaxLength = 1024,
                    AllwaysColumnAutoWidth = true
                };

                indexer.ControlItems.Add(item);
            }

            return item;
        }

        /// <summary>
        /// Upozornenia z UBL e-faktúry do zoznamu chýb pod indexerom (vizuálna kontrola):
        /// - sadzba DPH, ktorá nie je v konfigurácii (nedostane sa do polí podľa sadzieb ani do exportu),
        /// - odberateľ nezodpovedá Slovenskej konsolidačnej (nezhodné polia ostali prázdne).
        /// Texty sú uložené v skrytých poliach, takže sa zobrazia aj pri ďalšom otvorení dokumentu.
        /// </summary>
        private static void AppendUblWarnings(IndexerViewModel indexer, StringBuilder errorMessage)
        {
            try
            {
                TextBoxItemViewModel unknownRates = indexer["UBLUnknownVatRates", null] as TextBoxItemViewModel;

                if (unknownRates != null && !string.IsNullOrEmpty(unknownRates.TextValue))
                {
                    string rates = string.Join(" %, ", unknownRates.TextValue.Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries)) + " %";

                    errorMessage.AppendLine("Sadzba DPH " + rates + " nie je nastavená v konfigurácii – jej základ a DPH nie sú v poliach podľa sadzieb ani v exporte!");
                }

                TextBoxItemViewModel spisoveZnackyWarning = indexer["UBLSpisoveZnackyWarning", null] as TextBoxItemViewModel;

                if (spisoveZnackyWarning != null && !string.IsNullOrEmpty(spisoveZnackyWarning.TextValue))
                {
                    errorMessage.AppendLine(spisoveZnackyWarning.TextValue);
                }

                TextBoxItemViewModel odberatelWarning = indexer["UBLOdberatelWarning", null] as TextBoxItemViewModel;

                if (odberatelWarning != null && !string.IsNullOrEmpty(odberatelWarning.TextValue))
                {
                    foreach (string line in odberatelWarning.TextValue.Split(new char[] { '\n' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        errorMessage.AppendLine("Odberateľ – " + line.Trim() + "!");
                    }
                }
            }
            catch (Exception ex)
            {
                MainProperties.FormatMessageTextToLog("UBL faktúra: " + ex.ToString(), true, true, null, MainProperties.MainPropertiesGlobal.LogDirectory, Environment.UserName, false);
            }
        }

        private const string UblOdberatelNazov = "slovenska konsolidacna";
        private const string UblOdberatelICO = "35776005";
        private const string UblOdberatelDIC = "2021483585";
        private const string UblOdberatelICDPH = "SK2021483585";
        private const string UblOdberatelUlica = "Cintorínska 21";
        private const string UblOdberatelPSC = "814 99";
        private const string UblOdberatelMesto = "Bratislava";

        /// <summary>
        /// Odberateľ z e-faktúry: meno (MenoOdberatelaOCR), IČO, DIČ, IČ DPH sa vyplnia len ak zodpovedajú Slovenskej konsolidačnej
        /// (názov bez ohľadu na diakritiku a veľkosť písmen). Nezhodné polia ostanú prázdne. Vráti text nezhôd (prázdny = OK).
        /// </summary>
        private static string SetUblOdberatel(IndexerViewModel indexer, UBLParty odberatel)
        {
            List<string> errors = new List<string>();

            string nazov = (odberatel == null || odberatel.Nazov == null) ? string.Empty : odberatel.Nazov.Trim();
            string nazovNorm = System.Text.RegularExpressions.Regex.Replace(TextSupport.RemoveDiacritics(nazov.ToLower(), false), @"\s+", " ");

            TextBoxItemViewModel nameItem = FindUblOdberatelNameItem(indexer);

            if (nazovNorm.Contains(UblOdberatelNazov))
            {
                if (nameItem != null)
                {
                    nameItem.TextValue = nazov;
                }
            }
            else
            {
                errors.Add("Názov: " + (string.IsNullOrEmpty(nazov) ? "chýba" : "\"" + nazov + "\"") + " (očakáva sa Slovenská konsolidačná)");

                if (nameItem != null)
                {
                    nameItem.TextValue = string.Empty;
                }
            }

            string ico = OnlyDigits(odberatel == null ? null : odberatel.ICO);
            string dic = OnlyDigits(odberatel == null ? null : odberatel.DIC);
            string icdph = (odberatel == null || odberatel.ICDPH == null) ? string.Empty : odberatel.ICDPH.Replace(" ", "").Trim().ToUpper();

            SetUblCheckedText(indexer, "ICOOdberatela", "IČO", ico, UblOdberatelICO, errors);
            SetUblCheckedText(indexer, "DICOdberatela", "DIČ", dic, UblOdberatelDIC, errors);
            SetUblCheckedText(indexer, "ICDPHOdberatela", "IČ DPH", icdph, UblOdberatelICDPH, errors);

            SetUblOdberatelAddress(indexer, odberatel, errors);

            return string.Join("\n", errors);
        }

        /// <summary>
        /// Adresa odberateľa (tabuľka AdresaOdberatelaTable): vyplní sa len ak zodpovedá adrese Cintorínska 21, 814 99 Bratislava
        /// (bez ohľadu na diakritiku, veľkosť písmen a medzery). Nezhodné časti ostanú prázdne.
        /// </summary>
        private static void SetUblOdberatelAddress(IndexerViewModel indexer, UBLParty odberatel, List<string> errors)
        {
            string ulica = (odberatel == null || odberatel.Ulica == null) ? string.Empty : odberatel.Ulica.Trim();
            string psc = (odberatel == null || odberatel.PSC == null) ? string.Empty : odberatel.PSC.Trim();
            string mesto = (odberatel == null || odberatel.Mesto == null) ? string.Empty : odberatel.Mesto.Trim();

            bool ulicaOk = NormalizeUblText(ulica) == NormalizeUblText(UblOdberatelUlica);
            bool pscOk = OnlyDigits(psc) == OnlyDigits(UblOdberatelPSC);
            // mesto môže byť s mestskou časťou / číslom pošty („Bratislava 1 - Staré Mesto“, „Bratislava I“) – PSČ sa kontroluje samostatne
            bool mestoOk = NormalizeUblText(mesto).StartsWith(NormalizeUblText(UblOdberatelMesto));

            if (!ulicaOk)
            {
                errors.Add("Ulica: " + (string.IsNullOrEmpty(ulica) ? "chýba" : "\"" + ulica + "\"") + " (očakáva sa " + UblOdberatelUlica + ")");
            }

            if (!pscOk)
            {
                errors.Add("PSČ: " + (string.IsNullOrEmpty(psc) ? "chýba" : psc) + " (očakáva sa " + UblOdberatelPSC + ")");
            }

            if (!mestoOk)
            {
                errors.Add("Mesto: " + (string.IsNullOrEmpty(mesto) ? "chýba" : "\"" + mesto + "\"") + " (očakáva sa " + UblOdberatelMesto + ")");
            }

            CreateOdberatelAddressItem(indexer);

            LineItemViewModel address = indexer["AdresaOdberatelaTable", null] as LineItemViewModel;

            if (address == null || address.RowsCount <= 0)
            {
                MainProperties.FormatMessageTextToLog("UBL faktúra: v profile chýba adresa odberateľa (AdresaOdberatelaTable / AdresaOdberatela), adresa nebola vyplnená.", true, true, null, MainProperties.MainPropertiesGlobal.LogDirectory, Environment.UserName, false);
                return;
            }

            SelectableItemCollection<ParentItemViewModel> row = address.GetLine(0);

            if (row == null)
            {
                return;
            }

            SetUblCell(row, "UlicaOdberatela", ulicaOk ? UblOdberatelUlica : string.Empty);
            SetUblCell(row, "PSCOdberatela", pscOk ? UblOdberatelPSC : string.Empty);
            SetUblCell(row, "MestoOdberatela", mestoOk ? UblOdberatelMesto : string.Empty);
        }

        private static string NormalizeUblText(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            return new string(TextSupport.RemoveDiacritics(value.ToLower(), false).Where(char.IsLetterOrDigit).ToArray());
        }

        private static void SetUblCheckedText(IndexerViewModel indexer, string fieldName, string description, string value, string expected, List<string> errors)
        {
            bool ok = value == expected;

            if (!ok)
            {
                errors.Add(description + ": " + (string.IsNullOrEmpty(value) ? "chýba" : value) + " (očakáva sa " + expected + ")");
            }

            TextBoxItemViewModel item = indexer[fieldName, null] as TextBoxItemViewModel;

            if (item != null)
            {
                item.TextValue = ok ? value : string.Empty;
            }
        }

        private static TextBoxItemViewModel FindUblOdberatelNameItem(IndexerViewModel indexer)
        {
            TextBoxItemViewModel nameItem = indexer["MenoOdberatelaOCR", null] as TextBoxItemViewModel;

            if (nameItem == null)
            {
                nameItem = indexer.ControlItems.OfType<TextBoxItemViewModel>()
                    .FirstOrDefault(i => TextSupport.RemoveDiacritics((i.Label ?? string.Empty).ToLower(), false).Contains("meno odberat"));
            }

            if (nameItem == null)
            {
                string fields = string.Join(", ", indexer.ControlItems.OfType<TextBoxItemViewModel>()
                    .Where(i => TextSupport.RemoveDiacritics(((i.FieldName ?? string.Empty) + " " + (i.Label ?? string.Empty)).ToLower(), false).Contains("odberat"))
                    .Select(i => i.FieldName + " (" + i.Label + ")"));

                MainProperties.FormatMessageTextToLog("UBL faktúra: nenájdené pole pre meno odberateľa. Polia odberateľa: " + fields, true, true, null, MainProperties.MainPropertiesGlobal.LogDirectory, Environment.UserName, false);
            }

            return nameItem;
        }

        private static string OnlyDigits(string value)
        {
            return string.IsNullOrEmpty(value) ? string.Empty : new string(value.Where(char.IsDigit).ToArray());
        }

        private static void ResetUblTable(LineItemViewModel table, int rowsCount)
        {
            if (table.RowsCount == 0)
            {
                table.InsertRow(0, table.AddNewLine());
            }

            while (table.RowsCount > 1)
            {
                table.DeleteLine(1);
            }

            table.UpdateTableLineWithDefaults(table.GetLine(0));

            while (table.RowsCount < rowsCount)
            {
                table.InsertRow(table.RowsCount, table.AddNewLine());
            }

            table.UpdateLineAndRowIndex();
        }

        /// <summary>Nastaví text poľa, len ak pole existuje a je prázdne (nič neprepíše).</summary>
        private static void SetUblTextIfEmpty(IndexerViewModel indexer, string fieldName, string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return;
            }

            TextBoxItemViewModel item = indexer[fieldName, null] as TextBoxItemViewModel;

            if (item != null && string.IsNullOrWhiteSpace(item.TextValue))
            {
                item.TextValue = value;
            }
        }

        /// <summary>
        /// Všetky rôzne spisové značky EX (ex = true) alebo ER v texte – rovnaké regulárne výrazy ako pri OCR / upovedomení.
        /// Text sa delí na časti podľa oddeľovačov, aby sa našlo aj viac značiek. Výsledok je bez medzier, veľkými písmenami
        /// (rovnaký tvar, aký dostane stĺpec ExCol / ErCol pri OCR).
        /// </summary>
        private static List<string> FindUblSpisoveZnacky(string text, bool ex)
        {
            List<string> ret = new List<string>();

            foreach (string p in (text ?? string.Empty).Split(new char[] { ';', ',', '\r', '\n', '(', ')' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string part = p;

                // ValidateSpisovaZnacka* vráti iba jednu (najdlhšiu) značku -> nájdenú odstrániť a hľadať ďalej
                for (int guard = 0; guard < 20; guard++)
                {
                    string found = ex ? ImporterXZEP.ValidateSpisovaZnackaEX(part) : ImporterXZEP.ValidateSpisovaZnackaER(part);

                    if (string.IsNullOrEmpty(found))
                    {
                        break;
                    }

                    part = part.Replace(found, " ");

                    found = found.Replace(" ", string.Empty).ToUpper();

                    if (!ret.Contains(found))
                    {
                        ret.Add(found);
                    }
                }
            }

            return ret;
        }

        /// <summary>
        /// Meno povinného z textu exekútora, napr. „… voči pov. Meno Priezvisko, nar. 1987“ alebo „povinný: Meno Priezvisko“.
        /// Vráti prázdny reťazec, ak sa nenájde.
        /// </summary>
        private static string FindUblPovinny(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            System.Text.RegularExpressions.Match m = System.Text.RegularExpressions.Regex.Match(
                text,
                @"\bpov(?:\.|inn[ýyáa]\b|inn(?:ého|eho|ej|ému|emu|ou|ým|ym)\b)\s*:?\s*(?<meno>[^,;\r\n]+?)\s*(?=,|;|\r|\n|$|\s+nar\.|\s+r\.\s*č|\s+IČO)",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);

            if (!m.Success)
            {
                return string.Empty;
            }

            string meno = m.Groups["meno"].Value.Trim().TrimEnd('.', '-').Trim();

            if (meno.Length < 3 || meno.Length > 100 || !meno.Any(char.IsLetter))
            {
                return string.Empty;
            }

            return meno;
        }

        private static void SetUblText(IndexerViewModel indexer, string fieldName, string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return;
            }

            TextBoxItemViewModel item = indexer[fieldName, null] as TextBoxItemViewModel;

            if (item != null)
            {
                item.TextValue = value;
            }
        }

        /// <summary>
        /// Nastaví dátum do prvého poľa (DateTime alebo TextBox), ktorého FieldName alebo Label obsahuje niektoré z kľúčových slov.
        /// VATDate sa preskakuje (nastavuje sa samostatne). Ak sa pole nenájde, do logu sa zapíšu dátumové polia profilu.
        /// </summary>
        private static void SetUblDate(IndexerViewModel indexer, DateTime? value, string description, params string[] keywords)
        {
            if (!value.HasValue)
            {
                return;
            }

            foreach (var item in indexer.ControlItems)
            {
                if (item == null || item.FieldName == "VATDate" || !(item is DateTimeItemViewModel || item is TextBoxItemViewModel))
                {
                    continue;
                }

                string name = ((item.FieldName ?? string.Empty) + " " + (item.Label ?? string.Empty)).ToLower();

                if (!keywords.Any(k => name.Contains(k)))
                {
                    continue;
                }

                if (item is DateTimeItemViewModel)
                {
                    ((DateTimeItemViewModel)item).Date = value;
                }
                else
                {
                    ((TextBoxItemViewModel)item).TextValue = value.Value.ToString("dd.MM.yyyy");
                }

                return;
            }

            string dateFields = string.Join(", ", indexer.ControlItems.OfType<DateTimeItemViewModel>().Select(i => i.FieldName + " (" + i.Label + ")"));

            MainProperties.FormatMessageTextToLog("UBL faktúra: nenájdené pole pre " + description + ". Dátumové polia profilu: " + dateFields, true, true, null, MainProperties.MainPropertiesGlobal.LogDirectory, Environment.UserName, false);
        }

        /// <summary>
        /// Názov dodávateľa z e-faktúry do poľa "Meno dodávateľa (OCR)" (FieldName "Exekutor", príp. podľa popisu poľa).
        /// </summary>
        private static void SetUblDodavatelName(IndexerViewModel indexer, string nazov)
        {
            if (string.IsNullOrWhiteSpace(nazov))
            {
                return;
            }

            // "Exekutor" slúži na dohľadanie dodávateľa v SearchDodavatel (podľa mena)
            TextBoxItemViewModel exekutorItem = indexer["Exekutor", null] as TextBoxItemViewModel;

            if (exekutorItem != null && string.IsNullOrWhiteSpace(exekutorItem.TextValue))
            {
                exekutorItem.TextValue = nazov.Trim();
            }

            TextBoxItemViewModel nameItem = indexer["MenoDodavatelaOCR", null] as TextBoxItemViewModel;

            if (nameItem == null)
            {
                nameItem = indexer.ControlItems.OfType<TextBoxItemViewModel>()
                    .FirstOrDefault(i => (i.Label ?? string.Empty).ToLower().Contains("meno dodáv"));
            }

            if (nameItem == null)
            {
                string fields = string.Join(", ", indexer.ControlItems.OfType<TextBoxItemViewModel>()
                    .Where(i => ((i.FieldName ?? string.Empty) + " " + (i.Label ?? string.Empty)).ToLower().Contains("dodav"))
                    .Select(i => i.FieldName + " (" + i.Label + ")"));

                MainProperties.FormatMessageTextToLog("UBL faktúra: nenájdené pole pre meno dodávateľa. Polia dodávateľa: " + fields, true, true, null, MainProperties.MainPropertiesGlobal.LogDirectory, Environment.UserName, false);
                return;
            }

            if (string.IsNullOrWhiteSpace(nameItem.TextValue))
            {
                nameItem.TextValue = nazov.Trim();
            }
        }

        /// <summary>
        /// Adresa dodávateľa z e-faktúry do tabuľky AdresaDodavatela (Ulica, PSC, Mesto, Stat).
        /// </summary>
        private static void SetUblDodavatelAddress(IndexerViewModel indexer, UBLParty dodavatel)
        {
            if (dodavatel == null)
            {
                return;
            }

            CreateDodavatelAddressItem(indexer);

            LineItemViewModel address = indexer["AdresaDodavatela", null] as LineItemViewModel;

            if (address == null || address.RowsCount <= 0)
            {
                MainProperties.FormatMessageTextToLog("UBL faktúra: v profile chýba adresa dodávateľa (AdresaDodavatela / AdresaDodavatelaOCR), adresa nebola vyplnená.", true, true, null, MainProperties.MainPropertiesGlobal.LogDirectory, Environment.UserName, false);
                return;
            }

            SelectableItemCollection<ParentItemViewModel> row = address.GetLine(0);

            if (row == null)
            {
                return;
            }

            SetUblCellIfValue(row, "Ulica", dodavatel.Ulica);
            SetUblCellIfValue(row, "PSC", dodavatel.PSC);
            SetUblCellIfValue(row, "Mesto", dodavatel.Mesto);
            SetUblCellIfValue(row, "Stat", dodavatel.Krajina);
        }

        private static void SetUblCellIfValue(SelectableItemCollection<ParentItemViewModel> row, string fieldName, string value)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                SetUblCell(row, fieldName, value.Trim());
            }
        }

        private static void SetUblCellIfEmpty(SelectableItemCollection<ParentItemViewModel> row, string fieldName, string value)
        {
            foreach (var cell in row)
            {
                if (cell != null && cell.FieldName == fieldName && cell is TextBoxItemViewModel)
                {
                    if (string.IsNullOrWhiteSpace(((TextBoxItemViewModel)cell).TextValue))
                    {
                        ((TextBoxItemViewModel)cell).TextValue = value;
                    }

                    return;
                }
            }
        }

        private static void SetUblCell(SelectableItemCollection<ParentItemViewModel> row, string fieldName, string value)
        {
            foreach (var cell in row)
            {
                if (cell != null && cell.FieldName == fieldName && cell is TextBoxItemViewModel)
                {
                    ((TextBoxItemViewModel)cell).TextValue = value;
                    return;
                }
            }
        }

        private static string UblAmount(decimal value)
        {
            return value.ToString("0.00");
        }

        private static string UblRate(decimal value)
        {
            return value.ToString("0.##");
        }

        private static void TryTransformUpovedomenieFromXml(IndexerViewModel indexer, ScanObjectInputMetadata metadata)
        {
            try
            {
                if (metadata["UPXMLData"] != null && metadata["UPXMLData"].Value != null)
                {
                    string upovedomenieXmlStr = metadata["UPXMLData"].Value.ToString();

                    if (!string.IsNullOrEmpty(upovedomenieXmlStr))
                    {
                        TextBoxItemViewModel isPriorityItem = indexer["IsPriorityDoc", null] as TextBoxItemViewModel;

                        if (isPriorityItem != null)
                        {
                            isPriorityItem.TextValue = bool.TrueString;
                        }

                        XmlDocument xmlDoc = new XmlDocument();

                        xmlDoc.LoadXml(upovedomenieXmlStr);

                        UPXMLData upXMLData = ObjectSerializer.ObjectSerializer.Load<UPXMLData>(xmlDoc);

                        CheckBoxItemViewModel fromXml = indexer["XMLSource", null] as CheckBoxItemViewModel;

                        if (fromXml != null)
                        {
                            fromXml.IsChecked = true;
                        }

                        Gradient.OCR.Data.FreeText.FulltextData fulltext = new Gradient.OCR.Data.FreeText.FulltextData();

                        RecognizedWord fxWord = new RecognizedWord()
                        {
                            Text = upXMLData.DovodZastaveniaString,
                            RecognizedChars = new List<RecognizedChar>()
                        };

                        for (int ii = 0; ii < fxWord.Text.Length; ii++)
                        {
                            fxWord.RecognizedChars.Add(new RecognizedChar()
                            {
                                Zone = Rectangle.Empty
                            });
                        }

                        fulltext.RecognizedWords.Add(fxWord);

                        StringBuilder dovodZastaveniaSearchPhrases = new StringBuilder();

                        foreach (var item in dovodZastaveniaFxMapping)
                        {
                            foreach (var phrase in item.Value)
                            {
                                if (string.IsNullOrEmpty(phrase))
                                {
                                    continue;
                                }

                                dovodZastaveniaSearchPhrases.Append(phrase);
                                dovodZastaveniaSearchPhrases.Append('|');
                            }
                        }

                        string dovodZastaveniaSearchPhrasesStr = dovodZastaveniaSearchPhrases.ToString().Trim('|').Trim();

                        if (!string.IsNullOrEmpty(dovodZastaveniaSearchPhrasesStr))
                        {
                            PhrasesBrowser browser = new PhrasesBrowser();
                            browser.MultilineEnabled = false;
                            browser.InitializeBrowser(fulltext, new List<string>());

                            List<FoundPhrase> foundPhrases = browser.SearchTextPhrases(dovodZastaveniaSearchPhrasesStr, (decimal)0.3, true);

                            if (foundPhrases != null && foundPhrases.Count > 0)
                            {
                                TextBoxItemViewModel dovodZastaveniaTxt = indexer["DovodZastavenia", string.Empty] as TextBoxItemViewModel;
                                if (dovodZastaveniaTxt != null)
                                {
                                    dovodZastaveniaTxt.TextValue = foundPhrases[0].SerchedText.ToLower();
                                }
                            }
                        }

                        TextBoxItemViewModel typDokumentu = indexer["TypDokumentuID", string.Empty] as TextBoxItemViewModel;
                        if (typDokumentu != null &&
                            docTypeMapping.ContainsKey(ExekucieBatchPlugin.ConfigurationDataStatic.IdUpovedomenie.ToString()))
                        {
                            List<string> val = docTypeMapping[ExekucieBatchPlugin.ConfigurationDataStatic.IdUpovedomenie.ToString()];
                            if (val != null && val.Count > 0)
                            {
                                typDokumentu.TextValue = val[0];

                                typDokumentu.RecognizedValue = new ResultItem()
                                {
                                    Value = typDokumentu.TextValue
                                };
                            }
                        }
                        typDokumentu = indexer["TypDokumentuSubID", string.Empty] as TextBoxItemViewModel;
                        Tuple<string, string> subDocID = new Tuple<string, string>(
                                    ExekucieBatchPlugin.ConfigurationDataStatic.IdUpovedomenie.ToString(),
                                    ExekucieBatchPlugin.ConfigurationDataStatic.IdUpovedomenieOZastaveniStarejExekucie.ToString());
                        if (typDokumentu != null &&
                            subDocTypeMapping.ContainsKey(subDocID))
                        {
                            List<string> val = subDocTypeMapping[subDocID];
                            if (val != null && val.Count > 0)
                            {
                                typDokumentu.TextValue = val[0];

                                typDokumentu.RecognizedValue = new ResultItem()
                                {
                                    Value = typDokumentu.TextValue
                                };
                            }
                        }

                        TextBoxItemViewModel spisovaZnacka = indexer["SpisovaZnackaEX", string.Empty] as TextBoxItemViewModel;
                        if (spisovaZnacka != null)
                        {
                            //indexer.ControlItems.Remove(spisovaZnackaEX);
                            spisovaZnacka.TextValue = upXMLData.SpisovaZnacka.Replace(" ", "").Trim().ToUpper();
                        }

                        spisovaZnacka = indexer["SpisovaZnackaEREk", string.Empty] as TextBoxItemViewModel;
                        if (spisovaZnacka != null)
                        {
                            //indexer.ControlItems.Remove(spisovaZnackaEREk);
                            spisovaZnacka.TextValue = upXMLData.ZnackaER;
                        }

                        TextBoxItemViewModel exekutorSearch = indexer["Exekutor", null] as TextBoxItemViewModel;

                        string exekutoUradID = string.Empty;

                        if (exekutorSearch != null)
                        {
                            bool icoExist = string.IsNullOrEmpty(upXMLData.ExekutorICO) ? false : true;
                            bool icdphExist = string.IsNullOrEmpty(upXMLData.ExekutorICDPH) ? false : true;

                            bool found = false;

                            foreach (var exekutor in exekutori)
                            {
                                if ((icoExist && upXMLData.ExekutorICO == exekutor["s_ico"]) ||
                                     (icdphExist && upXMLData.ExekutorICDPH == exekutor["s_ic_dph"]))
                                {
                                    found = true;
                                    exekutorSearch.Tag1 = exekutor.ID;
                                    exekutorSearch.TextValue = exekutor["s_partner_nazov"];

                                    exekutoUradID = exekutor["ni_exekutorsky_urad_id"];

                                    break;
                                }
                            }

                            if (!found)
                            {
                                exekutorSearch.TextValue = upXMLData.ExekutorMeno;
                            }
                        }

                        TextBoxItemViewModel exUradItem = indexer["ExekutorksyUrad", null] as TextBoxItemViewModel;

                        if (exUradItem != null && !string.IsNullOrEmpty(exekutoUradID))
                        {
                            exUradItem.Tag1 = exekutoUradID;
                        }

                        if (exUradItem != null && !string.IsNullOrEmpty(upXMLData.ExekutorSidlo))
                        {
                            exUradItem.TextValue = "Exekútorský úrad " + upXMLData.ExekutorSidlo;
                        }

                        TextBoxItemViewModel sudItem = indexer["Sud", null] as TextBoxItemViewModel;

                        if (sudItem != null && !string.IsNullOrEmpty(upXMLData.Vydal))
                        {
                            sudItem.TextValue = upXMLData.Vydal;
                        }

                        TextBoxItemViewModel menoDlznikaItem = indexer["NazovDlznika", null] as TextBoxItemViewModel;
                        DateTimeItemViewModel datumnarodeniaItem = indexer["DatumNarodenia", null] as DateTimeItemViewModel;
                        TextBoxItemViewModel rodneCisloItem = indexer["RodneCislo", null] as TextBoxItemViewModel;
                        TextBoxItemViewModel icoItem = indexer["ICO", null] as TextBoxItemViewModel;

                        if (menoDlznikaItem != null && datumnarodeniaItem != null && rodneCisloItem != null && icoItem != null && upXMLData.PovinnyMeno != null && upXMLData.PovinnyMeno.Count == 1)
                        {
                            menoDlznikaItem.TextValue = upXMLData.PovinnyMeno[0];
                            datumnarodeniaItem.Date = upXMLData.PovinnyDatumNarodenia[0].HasValue && upXMLData.PovinnyDatumNarodenia[0].Value > new DateTime(1900, 1, 1) && upXMLData.PovinnyDatumNarodenia[0].Value < DateTime.Now ? upXMLData.PovinnyDatumNarodenia[0] : null;
                            rodneCisloItem.TextValue = upXMLData.PovinnyRC[0];
                            icoItem.TextValue = upXMLData.PovinnyICO[0];
                        }

                        DateTimeItemViewModel doruceneSudnemuExekutorovi = indexer["DoruceneSudnemuExekutorovi", null] as DateTimeItemViewModel;

                        if (doruceneSudnemuExekutorovi != null)
                        {
                            doruceneSudnemuExekutorovi.Date = upXMLData.DoruceneDna;
                        }

                        DateTimeItemViewModel datumVydania = indexer["DatumVydania", null] as DateTimeItemViewModel;

                        if (datumVydania != null)
                        {
                            datumVydania.Date = upXMLData.DatumVydania;
                        }

                        TextBoxItemViewModel ucetExekutora = indexer["UcetExekutora", null] as TextBoxItemViewModel;
                        TextBoxItemViewModel ucetExekutoraBanka = indexer["VedenyVBanke", null] as TextBoxItemViewModel;
                        TextBoxItemViewModel variabilnySymbol = indexer["VariabilnySymbol", null] as TextBoxItemViewModel;

                        if (ucetExekutora != null)
                        {
                            ucetExekutora.TextValue = upXMLData.ExekutorUcet;
                        }
                        if (ucetExekutoraBanka != null)
                        {
                            ucetExekutoraBanka.TextValue = upXMLData.ExekutorBanka;
                        }
                        if (variabilnySymbol != null)
                        {
                            variabilnySymbol.TextValue = upXMLData.TrovyExekutoraVariabilnySymbol;
                        }

                        TextBoxItemViewModel trovyStarejExekucie = indexer["TrovyStarejExekucie", null] as TextBoxItemViewModel;
                        if (trovyStarejExekucie != null)
                        {
                            trovyStarejExekucie.TextValue = upXMLData.TrovyExekutoraSpolu.ToString(CultureInfo.InvariantCulture);
                        }

                        TextBoxItemViewModel vyskaVymozenejPohladavky = indexer["VyskaVymozenejPohladavky", null] as TextBoxItemViewModel;
                        if (vyskaVymozenejPohladavky != null)
                        {
                            vyskaVymozenejPohladavky.TextValue = upXMLData.VymozeneOpravnenemuPohladavka.ToString(CultureInfo.InvariantCulture);
                        }

                        TextBoxItemViewModel vyskaVymozenychTrov = indexer["VyskaVymozenychTrov", null] as TextBoxItemViewModel;
                        if (vyskaVymozenychTrov != null)
                        {
                            vyskaVymozenychTrov.TextValue = upXMLData.VymozeneOpravnenemuTrovy.ToString(CultureInfo.InvariantCulture);
                        }



                        TextBoxItemViewModel odmena = indexer["Odmena", null] as TextBoxItemViewModel;
                        if (odmena != null)
                        {
                            odmena.TextValue = upXMLData.VymozeneTrovyExekutoraOdmena.ToString(CultureInfo.InvariantCulture);
                        }

                        TextBoxItemViewModel nahradaHotovychVydavkov = indexer["NahradaHotovychVydavkov", null] as TextBoxItemViewModel;
                        if (nahradaHotovychVydavkov != null)
                        {
                            nahradaHotovychVydavkov.TextValue = upXMLData.VymozeneTrovyExekutoraNahradaHotovychVydavkov.ToString(CultureInfo.InvariantCulture);
                        }

                        TextBoxItemViewModel nahradaZaStratuCasu = indexer["NahradaZaStratuCasu", null] as TextBoxItemViewModel;
                        if (nahradaZaStratuCasu != null)
                        {
                            nahradaZaStratuCasu.TextValue = upXMLData.VymozeneTrovyExekutoraNahradaStratyCasu.ToString(CultureInfo.InvariantCulture);
                        }

                        TextBoxItemViewModel dph = indexer["DPH", null] as TextBoxItemViewModel;
                        if (dph != null)
                        {
                            dph.TextValue = upXMLData.VymozeneTrovyExekutoraDPH.ToString(CultureInfo.InvariantCulture);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MainProperties.FormatMessageTextToLog(ex.ToString(), true, true, null, MainProperties.MainPropertiesGlobal.LogDirectory, Environment.UserName, false);
            }
        }

        private void LineItems_CollectionChanged(object sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
        }

        private string UpdateRefundacieItemsMVSR(FullBatchInfo batchInfo, DocumentInfo docInfo, IndexerViewModel indexer)
        {
            LineItemViewModel vatSummary = indexer["VATSummary", string.Empty] as LineItemViewModel;
            if (vatSummary != null)
            {
                indexer.ControlItems.Remove(vatSummary);

                if (vatSummary.Cells != null && vatSummary.Cells.Count > 0)
                {
                    vatSummary.Cells[0].Required = true;
                    //vatSummary.Cells[0].Label = "Suma bez DPH";
                }

                if (vatSummary.Columns != null && vatSummary.Columns.Count > 3)
                {
                    vatSummary.Columns[0].Label = "Suma bez DPH";
                    vatSummary.Columns[1].Label = "%";
                    vatSummary.Columns[2].Label = "DPH";
                    vatSummary.Columns[3].Label = "Suma s DPH";
                }
            }

            ComboBoxItemViewModel mappedDlznik = indexer["MappedDlznik", string.Empty] as ComboBoxItemViewModel;
            if (mappedDlznik != null)
            {
                indexer.ControlItems.Remove(mappedDlznik);
            }

            ComboBoxItemViewModel fopo = indexer["Fopo", string.Empty] as ComboBoxItemViewModel;
            if (fopo != null)
            {
                indexer.ControlItems.Remove(fopo);
            }

            DateTimeItemViewModel dlznikDatumNarodenia = indexer["DlznikDatumNarodenia", string.Empty] as DateTimeItemViewModel;
            if (dlznikDatumNarodenia != null)
            {
                //indexer.ControlItems.Remove(dlznikDatumNarodenia);
                dlznikDatumNarodenia.Hidden = true;
            }

            TextBoxItemViewModel spisovaZnackaEX = indexer["SpisovaZnackaEX", string.Empty] as TextBoxItemViewModel;
            if (spisovaZnackaEX != null)
            {
                //indexer.ControlItems.Remove(spisovaZnackaEX);
                spisovaZnackaEX.Hidden = true;
            }

            TextBoxItemViewModel spisovaZnackaEREk = indexer["SpisovaZnackaEREk", string.Empty] as TextBoxItemViewModel;
            if (spisovaZnackaEREk != null)
            {
                //indexer.ControlItems.Remove(spisovaZnackaEREk);
                spisovaZnackaEREk.Hidden = true;
            }

            // insert invoice table
            LineItemViewModel invoiceItems = indexer["InvoiceLineItems", string.Empty] as LineItemViewModel;

            TextBoxItemViewModel totalSum = indexer["TotalSum", string.Empty] as TextBoxItemViewModel;

            if (totalSum != null && invoiceItems == null)
            {
                DataRow refundacieHeader = null;
                List<DataRow> refundacieCsvData = null;

                string csvFilePath = Path.Combine(batchInfo.BatchesPath, batchInfo.BatchName, "ImportInfoFolder", "Refundacie.csv");

                if (File.Exists(csvFilePath))
                {
                    refundacieCsvData = new List<DataRow>();

                    refundacieHeader = GetCSVColumns(batchInfo.BatchName, csvFilePath, ref refundacieCsvData);
                }
                else
                {
                    throw new Exception("CSV súbor k refundácii nebol nájdený!");
                }

                invoiceItems = new LineItemViewModel()
                {
                    Label = "Položky faktúry",
                    FieldName = "InvoiceLineItems",
                    IsTable = true,
                    Margin = "0",
                    TableIsFixed = false,
                    ColumnSpacing = 2,
                    MaxRows = 2000,
                    TableSingleClickType = TableSingleClickType.Cell
                };

                TextBoxItemViewModel ex = new TextBoxItemViewModel()
                {
                    FieldName = "ExCol",
                    Label = "Sp. zn. (EX)",
                    MinimalWidth = 40,
                    MaxWidth = 40,
                    Required = true,
                    RegularExpression = @"^[0-9]{1,4}[Ee][Xx][ ]{0,1}[0-9]{1,7}[ ]{0,1}[/][ ]{0,1}[0-9]{2,4}[ ]{0,1}[\-][ ]{0,1}[0-9]{1,3}$|^[Ee][Xx][ ]{0,1}[0-9]{1,7}[ ]{0,1}[/][ ]{0,1}[0-9]{2,4}[ ]{0,1}[\-][ ]{0,1}[0-9]{1,3}$|^[0-9]{1,4}[Ee][Xx][ ]{0,1}[0-9]{1,7}[ ]{0,1}[/][ ]{0,1}[0-9]{2,4}$|^[Ee][Xx][ ]{0,1}[0-9]{1,7}[ ]{0,1}[/][ ]{0,1}[0-9]{2,4}$|^[0-9]{1,4}[ ]{0,1}[Cc][Bb][Ii][ ]{0,1}[/]{0,1}[ ]{0,1}[0-9]{1,7}[ ]{0,1}[/][ ]{0,1}[0-9]{2,4}$|^[0-9]{1,4}[ ]{0,1}[Dd][Kk][ ]{0,1}[/]{0,1}[ ]{0,1}[0-9]{1,7}[ ]{0,1}[/][ ]{0,1}[0-9]{2,4}$|^[0-9]{1,4}[ ]{0,1}[Kk][ ]{0,1}[/]{0,1}[ ]{0,1}[0-9]{1,7}[ ]{0,1}[/][ ]{0,1}[0-9]{2,4}$|^[0-9]{1,4}[ ]{0,1}[Dd][ ]{0,1}[/]{0,1}[ ]{0,1}[0-9]{1,7}[ ]{0,1}[/][ ]{0,1}[0-9]{2,4}$|^$",
                };

                TextBoxItemViewModel attachmentColl = new TextBoxItemViewModel()
                {
                    FieldName = "AttachmentNameCol",
                    Label = "Názov prílohy",
                    MinimalWidth = 20,
                    MaxWidth = 20,
                    Required = true
                };

                //TextBoxItemViewModel er = new TextBoxItemViewModel()
                //{
                //    FieldName = "ErCol",
                //    Label = "Sp. zn. (ER, Ek)",
                //    MinimalWidth = 20,
                //    MaxWidth = 20,
                //    RegularExpression = @"^[0-9]{1,4}[ ]{0,1}[Ee][ ]{0,1}[RrKk][ ]{0,1}[/][ ]{0,1}[0-9]{1,5}[ ]{0,1}[/][ ]{0,1}[0-9]{1,4}[ ]{0,1}[\-][ ]{0,1}[0-9]{1,4}$|^[0-9]{1,4}[ ]{0,1}[Ee][ ]{0,1}[RrKk][ ]{0,1}[/][ ]{0,1}[0-9]{1,5}[ ]{0,1}[/][ ]{0,1}[0-9]{1,4}$|^[0-9]{1,4}[ ]{0,1}[Ee][ ]{0,1}[RrKk][ ]{0,1}[0-9]{1,5}[ ]{0,1}[/][ ]{0,1}[0-9]{1,4}[ ]{0,1}[\-][ ]{0,1}[0-9]{1,4}$|^[0-9]{1,4}[ ]{0,1}[Ee][ ]{0,1}[RrKk][ ]{0,1}[0-9]{1,5}[ ]{0,1}[/][ ]{0,1}[0-9]{1,4}$|^[Ee][ ]{0,1}[RrKk][ ]{0,1}[/][ ]{0,1}[0-9]{1,5}[ ]{0,1}[/][ ]{0,1}[0-9]{1,4}[ ]{0,1}[\-][ ]{0,1}[0-9]{1,4}$|^[Ee][ ]{0,1}[RrKk][ ]{0,1}[/][ ]{0,1}[0-9]{1,5}[ ]{0,1}[/][ ]{0,1}[0-9]{1,4}$|^[Ee][ ]{0,1}[RrKk][ ]{0,1}[0-9]{1,5}[ ]{0,1}[/][ ]{0,1}[0-9]{1,4}[ ]{0,1}[\-][ ]{0,1}[0-9]{1,4}$|^[Ee][ ]{0,1}[RrKk][ ]{0,1}[0-9]{1,5}[ ]{0,1}[/][ ]{0,1}[0-9]{1,4}$|^[0-9]{3,5}\*[0-9]{5,7}$|^$",
                //};

                ComboBoxItemViewModel searchBy = new ComboBoxItemViewModel()
                {
                    Label = "Hľadať",
                    FieldName = "SearchByDlznikCol",
                    MinimalWidth = 20,
                    MaxWidth = 20,
                    ConnectionStringType = ConnectionStringType.None
                };

                TextBoxItemViewModel dlznikText = new TextBoxItemViewModel()
                {
                    FieldName = "SearchTextDlznikCol",
                    Label = "Hľadať text",
                    MinimalWidth = 20,
                    MaxWidth = 20
                };

                ComboBoxItemViewModel mappedDlznikCol = new ComboBoxItemViewModel()
                {
                    Label = "Dlžník",
                    FieldName = "MappedDlznikCol",
                    MinimalWidth = 20,
                    MaxWidth = 20,
                    ConnectionStringType = ConnectionStringType.None
                };

                ComboBoxItemViewModel dlznikDruhCol = new ComboBoxItemViewModel()
                {
                    Label = "Druh osoby",
                    FieldName = "DlznikDruhCol",
                    MinimalWidth = 20,
                    MaxWidth = 20,
                    ConnectionStringType = ConnectionStringType.None
                };

                DateTimeItemViewModel dlznikDatumNarodeniaCol = new DateTimeItemViewModel()
                {
                    Label = "Dlžník datum narodenia",
                    Hidden = true,
                    FieldName = "DlznikDatumNarodeniaCol",
                    MinimalWidth = 20,
                    MaxWidth = 20
                };

                TextBoxItemViewModel idZmluvyCol = new TextBoxItemViewModel()
                {
                    FieldName = "IdZmluvyCol",
                    Label = "ID Zmluvy",
                    MinimalWidth = 20,
                    MaxWidth = 20,
                    Required = false
                };

                TextBoxItemViewModel idVarkyCol = new TextBoxItemViewModel()
                {
                    FieldName = "IdVarkyCol",
                    Label = "Číslo identifikátora várky",
                    MinimalWidth = 20,
                    MaxWidth = 20,
                    Required = true
                };

                ComboBoxItemViewModel exekutorCol = new ComboBoxItemViewModel()
                {
                    FieldName = "ExekutorCol",
                    Label = "Exekútor",
                    MinimalWidth = 20,
                    MaxWidth = 20,
                    Required = true
                };

                TextBoxItemViewModel idpuCol = new TextBoxItemViewModel()
                {
                    FieldName = "IdpuCol",
                    Label = "IDPU",
                    MinimalWidth = 20,
                    MaxWidth = 20,
                    Required = false
                };

                //TextBoxItemViewModel withoutVAT = new TextBoxItemViewModel()
                //{
                //    FieldName = "WithoutVATCol",
                //    Label = "Bez DPH",
                //    MinimalWidth = 20,
                //    MaxWidth = 20,
                //    IsNumericField = true,
                //    Decimals = 3
                //};

                //TextBoxItemViewModel vat = new TextBoxItemViewModel()
                //{
                //    FieldName = "VATRateCol",
                //    Label = "Sadzba DPH",
                //    MinimalWidth = 20,
                //    MaxWidth = 20,
                //    IsNumericField = true,
                //    Decimals = 3
                //};

                //TextBoxItemViewModel vatAmount = new TextBoxItemViewModel()
                //{
                //    FieldName = "VAT",
                //    Label = "DPH",
                //    MinimalWidth = 20,
                //    MaxWidth = 20,
                //    IsNumericField = true,
                //    Decimals = 3
                //};

                TextBoxItemViewModel sumWithVAT = new TextBoxItemViewModel()
                {
                    FieldName = "SumWithVATCol",
                    Label = "Suma s DPH",
                    MinimalWidth = 20,
                    MaxWidth = 20,
                    IsNumericField = true,
                    Required = true,
                    Decimals = 3
                };

                DateTimeItemViewModel datumVarkyCol = new DateTimeItemViewModel()
                {
                    FieldName = "DatumVarkyCol",
                    Label = "Dátum várky",
                    Required = true
                };

                searchBy.Items.Add(new DataValueItem() { Id = "Name", Text = "Podľa mena", IsSelected = true });
                searchBy.Items.Add(new DataValueItem() { Id = "RC", Text = "Podľa rodného čísla" });
                searchBy.Items.Add(new DataValueItem() { Id = "BirthDate", Text = "Podľa dátumu narodenia" });
                searchBy.Items.Add(new DataValueItem() { Id = "ICO", Text = "Podľa IČO" });

                UpdateDruhOsoby(dlznikDruhCol);

                invoiceItems.Columns.Add(ex);
                invoiceItems.Columns.Add(attachmentColl);
                //invoiceItems.Columns.Add(er);
                invoiceItems.Columns.Add(searchBy);
                invoiceItems.Columns.Add(dlznikText);
                invoiceItems.Columns.Add(mappedDlznikCol);
                invoiceItems.Columns.Add(dlznikDruhCol);
                invoiceItems.Columns.Add(dlznikDatumNarodeniaCol);

                invoiceItems.Columns.Add(idZmluvyCol);
                invoiceItems.Columns.Add(idVarkyCol);
                invoiceItems.Columns.Add(exekutorCol);
                invoiceItems.Columns.Add(idpuCol);

                //invoiceItems.Columns.Add(withoutVAT);
                //invoiceItems.Columns.Add(vat);
                //invoiceItems.Columns.Add(vatAmount);
                invoiceItems.Columns.Add(sumWithVAT);

                invoiceItems.Columns.Add(datumVarkyCol);

                invoiceItems.InsertRow(0, invoiceItems.AddNewLine());
                //invoiceItems.ShowHeader(invoiceItems.GetLine(0));

                invoiceItems.UpdateTableLineWithDefaults(invoiceItems.GetLine(0));
                invoiceItems.UpdateLineAndRowIndex();

                LineItemViewModel tableDlznikSearch = indexer["TableDlznikSearch", string.Empty] as LineItemViewModel;

                if (tableDlznikSearch != null)
                {
                    indexer.ControlItems.Remove(tableDlznikSearch);
                    indexer.ControlItems.Insert(indexer.ControlItems.IndexOf(totalSum), invoiceItems);

                    TextBoxItemViewModel oznacenieDodavky = indexer["OznacenieDodavky", null] as TextBoxItemViewModel;
                    if (oznacenieDodavky != null)
                    {
                        string[] words = oznacenieDodavky.TextValue.Split(' ');
                        StringBuilder ret = new StringBuilder();

                        string currentLine = string.Empty;

                        foreach (var word in words)
                        {
                            if (currentLine.Length > 0 && currentLine.Length + word.Length > 50)
                            {
                                ret.AppendLine(currentLine);
                                currentLine = string.Empty;
                            }

                            if (word.Length > 0)
                            {
                                currentLine += word + " ";
                            }
                        }

                        if (currentLine.Length > 0)
                        {
                            ret.AppendLine(currentLine);
                        }

                        oznacenieDodavky.TextValue = ret.ToString().Trim();
                    }
                }

                int lastInserted = 0;

                if (refundacieCsvData.Count > 0)
                {
                    int rowsCount = invoiceItems.RowsCount;

                    for (int i = 0; i < rowsCount; i++)
                    {
                        invoiceItems.DeleteLine(0);
                    }

                    foreach (var refundaciaItem in refundacieCsvData)
                    {
                        invoiceItems.InsertRow(lastInserted, invoiceItems.AddNewLine());
                        SelectableItemCollection<ParentItemViewModel> newRow = invoiceItems.GetLine(lastInserted);

                        TextBoxItemViewModel exCell = null;
                        TextBoxItemViewModel attachmentCell = null;
                        ComboBoxItemViewModel mappedPovinnyCell = null;
                        DateTimeItemViewModel povinnyDatumNarodeniaCell = null;
                        ComboBoxItemViewModel dlznikDruhCell = null;
                        TextBoxItemViewModel serachByCell = null;
                        ComboBoxItemViewModel searchByDlznikCell = null;
                        ComboBoxItemViewModel exekutorCell = null;

                        TextBoxItemViewModel idZmluvyCell = null;
                        TextBoxItemViewModel idVarkyCell = null;
                        TextBoxItemViewModel idpuCell = null;

                        TextBoxItemViewModel sumWithVATCell = null;

                        DateTimeItemViewModel datumvarkyCell = null;

                        foreach (var cell in newRow)
                        {
                            if (cell.FieldName == "ExCol")
                            {
                                exCell = cell as TextBoxItemViewModel;
                            }
                            if (cell.FieldName == "MappedDlznikCol")
                            {
                                mappedPovinnyCell = cell as ComboBoxItemViewModel;
                            }
                            if (cell.FieldName == "SearchTextDlznikCol")
                            {
                                serachByCell = cell as TextBoxItemViewModel;
                            }

                            if (cell.FieldName == "DlznikDruhCol")
                            {
                                dlznikDruhCell = cell as ComboBoxItemViewModel;
                            }

                            if (cell.FieldName == "SearchByDlznikCol")
                            {
                                searchByDlznikCell = cell as ComboBoxItemViewModel;
                            }

                            if (cell.FieldName == "ExekutorCol")
                            {
                                exekutorCell = cell as ComboBoxItemViewModel;
                            }

                            if (cell.FieldName == "IdZmluvyCol")
                            {
                                idZmluvyCell = cell as TextBoxItemViewModel;
                            }

                            if (cell.FieldName == "IdVarkyCol")
                            {
                                idVarkyCell = cell as TextBoxItemViewModel;
                            }

                            if (cell.FieldName == "IdpuCol")
                            {
                                idpuCell = cell as TextBoxItemViewModel;
                            }

                            if (cell.FieldName == "SumWithVATCol")
                            {
                                sumWithVATCell = cell as TextBoxItemViewModel;
                            }

                            if (cell.FieldName == "DatumVarkyCol")
                            {
                                datumvarkyCell = cell as DateTimeItemViewModel;
                            }

                            if (cell.FieldName == "DlznikDatumNarodeniaCol")
                            {
                                povinnyDatumNarodeniaCell = cell as DateTimeItemViewModel;
                            }

                            if (cell.FieldName == "AttachmentNameCol")
                            {
                                attachmentCell = cell as TextBoxItemViewModel;
                            }
                        }

                        if (exCell != null)
                        {
                            exCell.TextValue = refundaciaItem["EX_normalizacia"].Replace(" ", "");
                        }

                        if (attachmentCell != null)
                        {
                            attachmentCell.TextValue = refundaciaItem["CR_VS"].Replace(" ", "").TrimStart('0');
                        }

                        if (idZmluvyCell != null)
                        {
                            idZmluvyCell.TextValue = refundaciaItem["ID_SRS_Zmluva"].Replace(" ", "");
                        }

                        if (idVarkyCell != null)
                        {
                            idVarkyCell.TextValue = refundaciaItem["IDENTIFIKATOR"].Replace(" ", "");
                        }

                        if (idpuCell != null)
                        {
                            idpuCell.TextValue = refundaciaItem["IDPU"].Replace(" ", "");
                        }

                        if (sumWithVATCell != null)
                        {
                            string amountStr = refundaciaItem["AMT"].Replace(" ", "");
                            decimal amount = 0;

                            if (decimal.TryParse(amountStr.Replace(',', '.'), NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out amount))
                            {
                                sumWithVATCell.TextValue = amount.ToString("0.00");
                            }
                        }

                        if (datumvarkyCell != null)
                        {
                            string datumVarky = refundaciaItem["DATE_FILE"].Replace(" ", "");

                            string[] dateParts = datumVarky.Split('.');

                            if (dateParts != null)
                            {
                                int day = -1;
                                int month = -1;
                                int year = -1;

                                if (dateParts.Length == 3 && int.TryParse(dateParts[0], out day) && int.TryParse(dateParts[1], out month) && int.TryParse(dateParts[2], out year))
                                {
                                    try
                                    {
                                        DateTime date = new DateTime(year, month, day);
                                        datumvarkyCell.Date = date;
                                    }
                                    catch
                                    {
                                    }
                                }
                            }
                        }

                        if (exekutorCell != null)
                        {
                            DataValueItem selectedExekutor = new DataValueItem()
                            {
                                Id = string.Empty,
                                Text = "---"
                            };

                            exekutorCell.Items.Clear();

                            exekutorCell.Items.Add(selectedExekutor);

                            string exekutorID = refundaciaItem["ID_Exekutora"].Trim();

                            foreach (var exekutorRow in exekutori)
                            {
                                /*bool selected = (!string.IsNullOrEmpty(exekutorSearch.Tag1) && exekutorRow.ID == exekutorSearch.Tag1);*/

                                DataValueItem item = new DataValueItem()
                                {
                                    Id = exekutorRow.ID,
                                    Text = exekutorRow["s_partner_nazov"]
                                };

                                if (!string.IsNullOrEmpty(exekutorID) && exekutorRow.ID == exekutorID)
                                {
                                    selectedExekutor = item;
                                }

                                exekutorCell.Items.Add(item);
                            }

                            if (selectedExekutor != null)
                            {
                                exekutorCell.Items.SelectedItem = selectedExekutor;
                            }
                        }

                        string dlznikID = refundaciaItem["ID_povinny"].Trim();

                        if (mappedPovinnyCell != null && serachByCell != null && dlznikDruhCell != null && searchByDlznikCell != null)
                        {
                            List<DataRow> dlznici = null;

                            if (!string.IsNullOrEmpty(dlznikID))
                            {
                                dlznici = new List<DataRow>() { BatchPlugin.GetPovinnyByID(dlznikID) };
                            }

                            if (dlznici != null)
                            {
                                SetDlznik(mappedPovinnyCell, serachByCell, dlznici, true);
                            }

                            if (refundaciaItem["ICO_povinny"].Trim().Length > 0)
                            {

                                searchByDlznikCell.Items.CanSendChangeSelectionEvent = false;
                                searchByDlznikCell.Items.SelectedItem = searchByDlznikCell.Items[4];
                                searchByDlznikCell.Items.CanSendChangeSelectionEvent = true;
                                serachByCell.TextValue = refundaciaItem["ICO_povinny"].Trim();
                                serachByCell.Tag2 = serachByCell.TextValue;
                                serachByCell.Tag3 = refundaciaItem["RC_povinny"].Trim();
                            }
                            else
                            {
                                if (refundaciaItem["RC_povinny"].Trim().Length > 0)
                                {
                                    searchByDlznikCell.Items.CanSendChangeSelectionEvent = false;
                                    searchByDlznikCell.Items.SelectedItem = searchByDlznikCell.Items[2];
                                    searchByDlznikCell.Items.CanSendChangeSelectionEvent = true;
                                    serachByCell.TextValue = refundaciaItem["RC_povinny"].Trim();
                                    serachByCell.Tag3 = serachByCell.TextValue;
                                    serachByCell.Tag2 = refundaciaItem["ICO_povinny"].Trim();
                                }
                            }

                            if (dlznici != null && dlznici.Count == 1 && dlznici[0] != null && dlznici[0]["fopo"] != null)
                            {
                                string povinnyDruhOsoby = dlznici[0]["fopo"].ToUpper();

                                foreach (var druh in dlznikDruhCell.Items)
                                {
                                    if (string.IsNullOrEmpty(druh.Id))
                                    {
                                        continue;
                                    }

                                    if (druh.Id == povinnyDruhOsoby)
                                    {
                                        dlznikDruhCell.Items.CanSendChangeSelectionEvent = false;
                                        dlznikDruhCell.Items.ClearSelectedItems();
                                        dlznikDruhCell.Items.CanSendChangeSelectionEvent = true;

                                        druh.IsSelected = true;

                                        break;
                                    }
                                }
                            }
                        }

                        SetDatumNarodenia(indexer, mappedPovinnyCell, povinnyDatumNarodeniaCell);

                        lastInserted++;
                    }
                }

                invoiceItems.UpdateTableLineWithDefaults(invoiceItems.GetLine(0));
                invoiceItems.UpdateLineAndRowIndex();
            }

            return string.Empty;
        }

        private string UpdateRefundacieItemsSP(FullBatchInfo batchInfo, DocumentInfo docInfo, IndexerViewModel indexer)
        {
            LineItemViewModel vatSummary = indexer["VATSummary", string.Empty] as LineItemViewModel;
            if (vatSummary != null)
            {
                indexer.ControlItems.Remove(vatSummary);

                if (vatSummary.Cells != null && vatSummary.Cells.Count > 0)
                {
                    vatSummary.Cells[0].Required = true;
                    //vatSummary.Cells[0].Label = "Suma bez DPH";
                }

                if (vatSummary.Columns != null && vatSummary.Columns.Count > 3)
                {
                    vatSummary.Columns[0].Label = "Suma bez DPH";
                    vatSummary.Columns[1].Label = "%";
                    vatSummary.Columns[2].Label = "DPH";
                    vatSummary.Columns[3].Label = "Suma s DPH";
                }
            }

            ComboBoxItemViewModel mappedDlznik = indexer["MappedDlznik", string.Empty] as ComboBoxItemViewModel;
            if (mappedDlznik != null)
            {
                indexer.ControlItems.Remove(mappedDlznik);
            }

            ComboBoxItemViewModel fopo = indexer["Fopo", string.Empty] as ComboBoxItemViewModel;
            if (fopo != null)
            {
                indexer.ControlItems.Remove(fopo);
            }

            DateTimeItemViewModel dlznikDatumNarodenia = indexer["DlznikDatumNarodenia", string.Empty] as DateTimeItemViewModel;
            if (dlznikDatumNarodenia != null)
            {
                //indexer.ControlItems.Remove(dlznikDatumNarodenia);
                dlznikDatumNarodenia.Hidden = true;
            }

            TextBoxItemViewModel spisovaZnackaEX = indexer["SpisovaZnackaEX", string.Empty] as TextBoxItemViewModel;
            if (spisovaZnackaEX != null)
            {
                //indexer.ControlItems.Remove(spisovaZnackaEX);
                spisovaZnackaEX.Hidden = true;
            }

            TextBoxItemViewModel spisovaZnackaEREk = indexer["SpisovaZnackaEREk", string.Empty] as TextBoxItemViewModel;
            if (spisovaZnackaEREk != null)
            {
                //indexer.ControlItems.Remove(spisovaZnackaEREk);
                spisovaZnackaEREk.Hidden = true;
            }

            // insert invoice table
            LineItemViewModel invoiceItems = indexer["InvoiceLineItems", string.Empty] as LineItemViewModel;

            TextBoxItemViewModel totalSum = indexer["TotalSum", string.Empty] as TextBoxItemViewModel;

            if (totalSum != null && invoiceItems == null)
            {
                DataRow refundacieHeader = null;
                List<DataRow> refundacieCsvData = null;

                string csvFilePath = Path.Combine(batchInfo.BatchesPath, batchInfo.BatchName, "ImportInfoFolder", "Refundacie.csv");

                if (File.Exists(csvFilePath))
                {
                    refundacieCsvData = new List<DataRow>();

                    refundacieHeader = GetCSVColumns(batchInfo.BatchName, csvFilePath, ref refundacieCsvData);
                }
                else
                {
                    throw new Exception("CSV súbor k refundácii nebol nájdený!");
                }

                invoiceItems = new LineItemViewModel()
                {
                    Label = "Položky faktúry",
                    FieldName = "InvoiceLineItems",
                    IsTable = true,
                    Margin = "0",
                    TableIsFixed = false,
                    ColumnSpacing = 2,
                    MaxRows = 2000,
                    TableSingleClickType = TableSingleClickType.Cell
                };

                TextBoxItemViewModel ex = new TextBoxItemViewModel()
                {
                    FieldName = "ExCol",
                    Label = "Sp. zn. (EX)",
                    MinimalWidth = 40,
                    MaxWidth = 40,
                    Required = true,
                    RegularExpression = @"^[0-9]{1,4}[Ee][Xx][ ]{0,1}[0-9]{1,7}[ ]{0,1}[/][ ]{0,1}[0-9]{2,4}[ ]{0,1}[\-][ ]{0,1}[0-9]{1,3}$|^[Ee][Xx][ ]{0,1}[0-9]{1,7}[ ]{0,1}[/][ ]{0,1}[0-9]{2,4}[ ]{0,1}[\-][ ]{0,1}[0-9]{1,3}$|^[0-9]{1,4}[Ee][Xx][ ]{0,1}[0-9]{1,7}[ ]{0,1}[/][ ]{0,1}[0-9]{2,4}$|^[Ee][Xx][ ]{0,1}[0-9]{1,7}[ ]{0,1}[/][ ]{0,1}[0-9]{2,4}$|^[0-9]{1,4}[ ]{0,1}[Cc][Bb][Ii][ ]{0,1}[/]{0,1}[ ]{0,1}[0-9]{1,7}[ ]{0,1}[/][ ]{0,1}[0-9]{2,4}$|^[0-9]{1,4}[ ]{0,1}[Dd][Kk][ ]{0,1}[/]{0,1}[ ]{0,1}[0-9]{1,7}[ ]{0,1}[/][ ]{0,1}[0-9]{2,4}$|^[0-9]{1,4}[ ]{0,1}[Kk][ ]{0,1}[/]{0,1}[ ]{0,1}[0-9]{1,7}[ ]{0,1}[/][ ]{0,1}[0-9]{2,4}$|^[0-9]{1,4}[ ]{0,1}[Dd][ ]{0,1}[/]{0,1}[ ]{0,1}[0-9]{1,7}[ ]{0,1}[/][ ]{0,1}[0-9]{2,4}$|^$",
                };

                TextBoxItemViewModel attachmentColl = new TextBoxItemViewModel()
                {
                    FieldName = "AttachmentNameCol",
                    Label = "Názov prílohy",
                    MinimalWidth = 20,
                    MaxWidth = 20,
                    Required = true
                };

                //TextBoxItemViewModel er = new TextBoxItemViewModel()
                //{
                //    FieldName = "ErCol",
                //    Label = "Sp. zn. (ER, Ek)",
                //    MinimalWidth = 20,
                //    MaxWidth = 20,
                //    RegularExpression = @"^[0-9]{1,4}[ ]{0,1}[Ee][ ]{0,1}[RrKk][ ]{0,1}[/][ ]{0,1}[0-9]{1,5}[ ]{0,1}[/][ ]{0,1}[0-9]{1,4}[ ]{0,1}[\-][ ]{0,1}[0-9]{1,4}$|^[0-9]{1,4}[ ]{0,1}[Ee][ ]{0,1}[RrKk][ ]{0,1}[/][ ]{0,1}[0-9]{1,5}[ ]{0,1}[/][ ]{0,1}[0-9]{1,4}$|^[0-9]{1,4}[ ]{0,1}[Ee][ ]{0,1}[RrKk][ ]{0,1}[0-9]{1,5}[ ]{0,1}[/][ ]{0,1}[0-9]{1,4}[ ]{0,1}[\-][ ]{0,1}[0-9]{1,4}$|^[0-9]{1,4}[ ]{0,1}[Ee][ ]{0,1}[RrKk][ ]{0,1}[0-9]{1,5}[ ]{0,1}[/][ ]{0,1}[0-9]{1,4}$|^[Ee][ ]{0,1}[RrKk][ ]{0,1}[/][ ]{0,1}[0-9]{1,5}[ ]{0,1}[/][ ]{0,1}[0-9]{1,4}[ ]{0,1}[\-][ ]{0,1}[0-9]{1,4}$|^[Ee][ ]{0,1}[RrKk][ ]{0,1}[/][ ]{0,1}[0-9]{1,5}[ ]{0,1}[/][ ]{0,1}[0-9]{1,4}$|^[Ee][ ]{0,1}[RrKk][ ]{0,1}[0-9]{1,5}[ ]{0,1}[/][ ]{0,1}[0-9]{1,4}[ ]{0,1}[\-][ ]{0,1}[0-9]{1,4}$|^[Ee][ ]{0,1}[RrKk][ ]{0,1}[0-9]{1,5}[ ]{0,1}[/][ ]{0,1}[0-9]{1,4}$|^[0-9]{3,5}\*[0-9]{5,7}$|^$",
                //};

                ComboBoxItemViewModel searchBy = new ComboBoxItemViewModel()
                {
                    Label = "Hľadať",
                    FieldName = "SearchByDlznikCol",
                    MinimalWidth = 20,
                    MaxWidth = 20,
                    ConnectionStringType = ConnectionStringType.None
                };

                TextBoxItemViewModel dlznikText = new TextBoxItemViewModel()
                {
                    FieldName = "SearchTextDlznikCol",
                    Label = "Hľadať text",
                    MinimalWidth = 20,
                    MaxWidth = 20
                };

                ComboBoxItemViewModel mappedDlznikCol = new ComboBoxItemViewModel()
                {
                    Label = "Dlžník",
                    FieldName = "MappedDlznikCol",
                    MinimalWidth = 20,
                    MaxWidth = 20,
                    ConnectionStringType = ConnectionStringType.None
                };

                ComboBoxItemViewModel dlznikDruhCol = new ComboBoxItemViewModel()
                {
                    Label = "Druh osoby",
                    FieldName = "DlznikDruhCol",
                    MinimalWidth = 20,
                    MaxWidth = 20,
                    ConnectionStringType = ConnectionStringType.None
                };

                DateTimeItemViewModel dlznikDatumNarodeniaCol = new DateTimeItemViewModel()
                {
                    Label = "Dlžník datum narodenia",
                    Hidden = true,
                    FieldName = "DlznikDatumNarodeniaCol",
                    MinimalWidth = 20,
                    MaxWidth = 20
                };

                TextBoxItemViewModel idZmluvyCol = new TextBoxItemViewModel()
                {
                    FieldName = "IdZmluvyCol",
                    Label = "ID Zmluvy",
                    MinimalWidth = 20,
                    MaxWidth = 20,
                    Required = false
                };

                TextBoxItemViewModel idVarkyCol = new TextBoxItemViewModel()
                {
                    FieldName = "IdVarkyCol",
                    Label = "Číslo identifikátora várky",
                    MinimalWidth = 20,
                    MaxWidth = 20,
                    Required = true
                };

                ComboBoxItemViewModel exekutorCol = new ComboBoxItemViewModel()
                {
                    FieldName = "ExekutorCol",
                    Label = "Exekútor",
                    MinimalWidth = 20,
                    MaxWidth = 20,
                    Required = true
                };

                TextBoxItemViewModel idpuCol = new TextBoxItemViewModel()
                {
                    FieldName = "IdpuCol",
                    Label = "IDPU",
                    MinimalWidth = 20,
                    MaxWidth = 20,
                    Required = false
                };

                //TextBoxItemViewModel withoutVAT = new TextBoxItemViewModel()
                //{
                //    FieldName = "WithoutVATCol",
                //    Label = "Bez DPH",
                //    MinimalWidth = 20,
                //    MaxWidth = 20,
                //    IsNumericField = true,
                //    Decimals = 3
                //};

                //TextBoxItemViewModel vat = new TextBoxItemViewModel()
                //{
                //    FieldName = "VATRateCol",
                //    Label = "Sadzba DPH",
                //    MinimalWidth = 20,
                //    MaxWidth = 20,
                //    IsNumericField = true,
                //    Decimals = 3
                //};

                //TextBoxItemViewModel vatAmount = new TextBoxItemViewModel()
                //{
                //    FieldName = "VAT",
                //    Label = "DPH",
                //    MinimalWidth = 20,
                //    MaxWidth = 20,
                //    IsNumericField = true,
                //    Decimals = 3
                //};

                TextBoxItemViewModel sumWithVAT = new TextBoxItemViewModel()
                {
                    FieldName = "SumWithVATCol",
                    Label = "Suma s DPH",
                    MinimalWidth = 20,
                    MaxWidth = 20,
                    IsNumericField = true,
                    Required = true,
                    Decimals = 3
                };

                DateTimeItemViewModel datumVarkyCol = new DateTimeItemViewModel()
                {
                    FieldName = "DatumVarkyCol",
                    Label = "Dátum várky",
                    Required = true
                };

                searchBy.Items.Add(new DataValueItem() { Id = "Name", Text = "Podľa mena", IsSelected = true });
                searchBy.Items.Add(new DataValueItem() { Id = "RC", Text = "Podľa rodného čísla" });
                searchBy.Items.Add(new DataValueItem() { Id = "BirthDate", Text = "Podľa dátumu narodenia" });
                searchBy.Items.Add(new DataValueItem() { Id = "ICO", Text = "Podľa IČO" });

                UpdateDruhOsoby(dlznikDruhCol);

                invoiceItems.Columns.Add(ex);
                invoiceItems.Columns.Add(attachmentColl);
                //invoiceItems.Columns.Add(er);
                invoiceItems.Columns.Add(searchBy);
                invoiceItems.Columns.Add(dlznikText);
                invoiceItems.Columns.Add(mappedDlznikCol);
                invoiceItems.Columns.Add(dlznikDruhCol);
                invoiceItems.Columns.Add(dlznikDatumNarodeniaCol);

                invoiceItems.Columns.Add(idZmluvyCol);
                invoiceItems.Columns.Add(idVarkyCol);
                invoiceItems.Columns.Add(exekutorCol);
                invoiceItems.Columns.Add(idpuCol);

                //invoiceItems.Columns.Add(withoutVAT);
                //invoiceItems.Columns.Add(vat);
                //invoiceItems.Columns.Add(vatAmount);
                invoiceItems.Columns.Add(sumWithVAT);

                invoiceItems.Columns.Add(datumVarkyCol);

                invoiceItems.InsertRow(0, invoiceItems.AddNewLine());
                //invoiceItems.ShowHeader(invoiceItems.GetLine(0));

                invoiceItems.UpdateTableLineWithDefaults(invoiceItems.GetLine(0));
                invoiceItems.UpdateLineAndRowIndex();

                LineItemViewModel tableDlznikSearch = indexer["TableDlznikSearch", string.Empty] as LineItemViewModel;

                if (tableDlznikSearch != null)
                {
                    indexer.ControlItems.Remove(tableDlznikSearch);
                    indexer.ControlItems.Insert(indexer.ControlItems.IndexOf(totalSum), invoiceItems);

                    TextBoxItemViewModel oznacenieDodavky = indexer["OznacenieDodavky", null] as TextBoxItemViewModel;
                    if (oznacenieDodavky != null)
                    {
                        string[] words = oznacenieDodavky.TextValue.Split(' ');
                        StringBuilder ret = new StringBuilder();

                        string currentLine = string.Empty;

                        foreach (var word in words)
                        {
                            if (currentLine.Length > 0 && currentLine.Length + word.Length > 50)
                            {
                                ret.AppendLine(currentLine);
                                currentLine = string.Empty;
                            }

                            if (word.Length > 0)
                            {
                                currentLine += word + " ";
                            }
                        }

                        if (currentLine.Length > 0)
                        {
                            ret.AppendLine(currentLine);
                        }

                        oznacenieDodavky.TextValue = ret.ToString().Trim();
                    }
                }

                int lastInserted = 0;

                if (refundacieCsvData.Count > 0)
                {
                    int rowsCount = invoiceItems.RowsCount;

                    for (int i = 0; i < rowsCount; i++)
                    {
                        invoiceItems.DeleteLine(0);
                    }

                    foreach (var refundaciaItem in refundacieCsvData)
                    {
                        string pobocka = refundaciaItem["IDENTIFIKATOR"].ToUpper();
                        string crVS = refundaciaItem["CR_VS"].Replace(" ", "").Replace("/", "").Replace("\\", "").TrimStart('0');

                        if (string.IsNullOrEmpty(pobocka) && string.IsNullOrEmpty(crVS) && refundacieCsvData.IndexOf(refundaciaItem) == refundacieCsvData.Count - 1)
                        {
                            string totalSumString = refundaciaItem["AMT"].Replace(" ", "").Trim().Replace(",", ".");

                            decimal amount = 0;

                            if (decimal.TryParse(totalSumString, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out amount))
                            {
                                if (totalSum != null)
                                {
                                    totalSum.TextValue = totalSumString.Replace(".", ",");
                                }
                            }

                            continue;
                        }

                        invoiceItems.InsertRow(lastInserted, invoiceItems.AddNewLine());
                        SelectableItemCollection<ParentItemViewModel> newRow = invoiceItems.GetLine(lastInserted);

                        TextBoxItemViewModel exCell = null;
                        TextBoxItemViewModel attachmentCell = null;
                        ComboBoxItemViewModel mappedPovinnyCell = null;
                        DateTimeItemViewModel povinnyDatumNarodeniaCell = null;
                        ComboBoxItemViewModel dlznikDruhCell = null;
                        TextBoxItemViewModel serachByCell = null;
                        ComboBoxItemViewModel searchByDlznikCell = null;
                        ComboBoxItemViewModel exekutorCell = null;

                        TextBoxItemViewModel idZmluvyCell = null;
                        TextBoxItemViewModel idVarkyCell = null;
                        TextBoxItemViewModel idpuCell = null;

                        TextBoxItemViewModel sumWithVATCell = null;

                        DateTimeItemViewModel datumvarkyCell = null;

                        foreach (var cell in newRow)
                        {
                            if (cell.FieldName == "ExCol")
                            {
                                exCell = cell as TextBoxItemViewModel;
                            }
                            if (cell.FieldName == "MappedDlznikCol")
                            {
                                mappedPovinnyCell = cell as ComboBoxItemViewModel;
                            }
                            if (cell.FieldName == "SearchTextDlznikCol")
                            {
                                serachByCell = cell as TextBoxItemViewModel;
                            }

                            if (cell.FieldName == "DlznikDruhCol")
                            {
                                dlznikDruhCell = cell as ComboBoxItemViewModel;
                            }

                            if (cell.FieldName == "SearchByDlznikCol")
                            {
                                searchByDlznikCell = cell as ComboBoxItemViewModel;
                            }

                            if (cell.FieldName == "ExekutorCol")
                            {
                                exekutorCell = cell as ComboBoxItemViewModel;
                            }

                            if (cell.FieldName == "IdZmluvyCol")
                            {
                                idZmluvyCell = cell as TextBoxItemViewModel;
                            }

                            if (cell.FieldName == "IdVarkyCol")
                            {
                                idVarkyCell = cell as TextBoxItemViewModel;
                            }

                            if (cell.FieldName == "IdpuCol")
                            {
                                idpuCell = cell as TextBoxItemViewModel;
                            }

                            if (cell.FieldName == "SumWithVATCol")
                            {
                                sumWithVATCell = cell as TextBoxItemViewModel;
                            }

                            if (cell.FieldName == "DatumVarkyCol")
                            {
                                datumvarkyCell = cell as DateTimeItemViewModel;
                            }

                            if (cell.FieldName == "DlznikDatumNarodeniaCol")
                            {
                                povinnyDatumNarodeniaCell = cell as DateTimeItemViewModel;
                            }

                            if (cell.FieldName == "AttachmentNameCol")
                            {
                                attachmentCell = cell as TextBoxItemViewModel;
                            }
                        }

                        if (exCell != null)
                        {
                            exCell.TextValue = refundaciaItem["EX_normalizacia"].Replace(" ", "");
                        }

                        if (idZmluvyCell != null)
                        {
                            idZmluvyCell.TextValue = refundaciaItem["ID_SRS_Zmluva"].Replace(" ", "");
                        }

                        if (idVarkyCell != null)
                        {
                            idVarkyCell.TextValue = refundaciaItem["IDENTIFIKATOR"].Replace(" ", "");
                        }

                        if (idpuCell != null)
                        {
                            idpuCell.TextValue = refundaciaItem["IDPU"].Replace(" ", "");
                        }

                        if (sumWithVATCell != null)
                        {
                            string amountStr = refundaciaItem["AMT"].Replace(" ", "");
                            decimal amount = 0;

                            if (decimal.TryParse(amountStr.Replace(',', '.'), NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out amount))
                            {
                                sumWithVATCell.TextValue = amount.ToString("0.00");
                            }
                        }

                        if (attachmentCell != null)
                        {
                            attachmentCell.TextValue = "MergedPDFFiles\\" + pobocka + "_" + crVS;
                        }

                        if (datumvarkyCell != null)
                        {
                            string datumVarky = refundaciaItem["DATE_FILE"].Replace(" ", "");

                            string[] dateParts = datumVarky.Split('.');

                            if (dateParts != null)
                            {
                                int day = -1;
                                int month = -1;
                                int year = -1;

                                if (dateParts.Length == 3 && int.TryParse(dateParts[0], out day) && int.TryParse(dateParts[1], out month) && int.TryParse(dateParts[2], out year))
                                {
                                    try
                                    {
                                        DateTime date = new DateTime(year, month, day);
                                        datumvarkyCell.Date = date;
                                    }
                                    catch
                                    {
                                    }
                                }
                            }
                        }

                        if (exekutorCell != null)
                        {
                            DataValueItem selectedExekutor = new DataValueItem()
                            {
                                Id = string.Empty,
                                Text = "---"
                            };

                            exekutorCell.Items.Clear();

                            exekutorCell.Items.Add(selectedExekutor);

                            string exekutorID = refundaciaItem["ID_Exekutora"].Trim();

                            foreach (var exekutorRow in exekutori)
                            {
                                /*bool selected = (!string.IsNullOrEmpty(exekutorSearch.Tag1) && exekutorRow.ID == exekutorSearch.Tag1);*/

                                DataValueItem item = new DataValueItem()
                                {
                                    Id = exekutorRow.ID,
                                    Text = exekutorRow["s_partner_nazov"]
                                };

                                if (!string.IsNullOrEmpty(exekutorID) && exekutorRow.ID == exekutorID)
                                {
                                    selectedExekutor = item;
                                }

                                exekutorCell.Items.Add(item);
                            }

                            if (selectedExekutor != null)
                            {
                                exekutorCell.Items.SelectedItem = selectedExekutor;
                            }
                        }

                        string dlznikID = refundaciaItem["ID_povinny"].Trim();

                        if (mappedPovinnyCell != null && serachByCell != null && dlznikDruhCell != null && searchByDlznikCell != null)
                        {
                            List<DataRow> dlznici = null;

                            if (!string.IsNullOrEmpty(dlznikID))
                            {
                                dlznici = new List<DataRow>() { BatchPlugin.GetPovinnyByID(dlznikID) };
                            }

                            if (dlznici != null)
                            {
                                SetDlznik(mappedPovinnyCell, serachByCell, dlznici, true);
                            }

                            if (refundaciaItem["ICO_povinny"].Trim().Length > 0)
                            {

                                searchByDlznikCell.Items.CanSendChangeSelectionEvent = false;
                                searchByDlznikCell.Items.SelectedItem = searchByDlznikCell.Items[4];
                                searchByDlznikCell.Items.CanSendChangeSelectionEvent = true;
                                serachByCell.TextValue = refundaciaItem["ICO_povinny"].Trim();
                                serachByCell.Tag2 = serachByCell.TextValue;
                                serachByCell.Tag3 = refundaciaItem["RC_povinny"].Trim();
                            }
                            else
                            {
                                if (refundaciaItem["RC_povinny"].Trim().Length > 0)
                                {
                                    searchByDlznikCell.Items.CanSendChangeSelectionEvent = false;
                                    searchByDlznikCell.Items.SelectedItem = searchByDlznikCell.Items[2];
                                    searchByDlznikCell.Items.CanSendChangeSelectionEvent = true;
                                    serachByCell.TextValue = refundaciaItem["RC_povinny"].Trim();
                                    serachByCell.Tag3 = serachByCell.TextValue;
                                    serachByCell.Tag2 = refundaciaItem["ICO_povinny"].Trim();
                                }
                            }

                            if (dlznici != null && dlznici.Count == 1)
                            {
                                string povinnyDruhOsoby = dlznici[0]["fopo"].ToUpper();

                                foreach (var druh in dlznikDruhCell.Items)
                                {
                                    if (string.IsNullOrEmpty(druh.Id))
                                    {
                                        continue;
                                    }

                                    if (druh.Id == povinnyDruhOsoby)
                                    {
                                        dlznikDruhCell.Items.CanSendChangeSelectionEvent = false;
                                        dlznikDruhCell.Items.ClearSelectedItems();
                                        dlznikDruhCell.Items.CanSendChangeSelectionEvent = true;

                                        druh.IsSelected = true;

                                        break;
                                    }
                                }
                            }
                        }

                        SetDatumNarodenia(indexer, mappedPovinnyCell, povinnyDatumNarodeniaCell);

                        lastInserted++;
                    }
                }

                invoiceItems.UpdateTableLineWithDefaults(invoiceItems.GetLine(0));
                invoiceItems.UpdateLineAndRowIndex();
            }

            return string.Empty;
        }

        private static void UpdateDodavatelRefundacieSP(IndexerViewModel indexer)
        {
            ComboBoxItemViewModel dodavatelCombo = indexer["MappedDodavatel", null] as ComboBoxItemViewModel;

            if (dodavatelCombo != null && dodavatelCombo.Items != null && dodavatelCombo.Items.SelectedItem != null &&
                !string.IsNullOrEmpty(dodavatelCombo.Items.SelectedItem.Id) && !string.IsNullOrEmpty(dodavatelCombo.Items.SelectedItem.Tag))
            {
                XmlDocument doc = new XmlDocument();
                doc.LoadXml(dodavatelCombo.Items.SelectedItem.Tag);

                VendorData data = ObjectSerializer.ObjectSerializer.Load<VendorData>(doc);

                if (data.ICO == ExekucieBatchPlugin.ConfigurationDataStatic.ICOSocialnaPoistovna)
                {
                    TextBoxItemViewModel icoItem = indexer["ICODodavatel", null] as TextBoxItemViewModel;
                    TextBoxItemViewModel dicItem = indexer["DICDodavatel", null] as TextBoxItemViewModel;
                    TextBoxItemViewModel icdphItem = indexer["ICDPHDodavatel", null] as TextBoxItemViewModel;

                    if (icoItem != null)
                    {
                        icoItem.TextValue = data.ICO;
                    }

                    if (dicItem != null)
                    {
                        dicItem.TextValue = data.DIC;
                    }

                    if (icdphItem != null)
                    {
                        icdphItem.TextValue = data.ICDPH;
                    }

                    LineItemViewModel address = indexer["AdresaDodavatela", null] as LineItemViewModel;

                    if (address != null && address.RowsCount > 0)
                    {
                        SelectableItemCollection<ParentItemViewModel> row = address.GetLine(0);

                        if (row != null && row.Count > 3)
                        {
                            TextBoxItemViewModel ulica = row[0] as TextBoxItemViewModel;
                            TextBoxItemViewModel psc = row[1] as TextBoxItemViewModel;
                            TextBoxItemViewModel mesto = row[2] as TextBoxItemViewModel;
                            TextBoxItemViewModel stat = row[3] as TextBoxItemViewModel;

                            string fullAdrress = ExekucieBatchPlugin.ConfigurationDataStatic.AdresaSocialnaPoistovna;

                            string[] parts = fullAdrress.Split('|');

                            if (parts.Length == 3)
                            {
                                ulica.TextValue = parts[0];
                                mesto.TextValue = parts[2];
                                psc.TextValue = parts[1];
                                stat.TextValue = string.Empty;
                            }

                            if (parts.Length == 4)
                            {
                                ulica.TextValue = parts[0];
                                mesto.TextValue = parts[2];
                                psc.TextValue = parts[1];
                                stat.TextValue = parts[3];
                            }
                        }
                    }
                }
            }
        }

        private static string UpdateInvoiceItems(FullBatchInfo batchInfo, DocumentInfo docInfo, IndexerViewModel indexer)
        {
            LineItemViewModel vatSummary = indexer["VATSummary", string.Empty] as LineItemViewModel;
            if (vatSummary != null)
            {
                indexer.ControlItems.Remove(vatSummary);

                if (vatSummary.Cells != null && vatSummary.Cells.Count > 0)
                {
                    vatSummary.Cells[0].Required = true;
                    //vatSummary.Cells[0].Label = "Suma bez DPH";
                }

                if (vatSummary.Columns != null && vatSummary.Columns.Count > 3)
                {
                    vatSummary.Columns[0].Label = "Suma bez DPH";
                    vatSummary.Columns[1].Label = "%";
                    vatSummary.Columns[2].Label = "DPH";
                    vatSummary.Columns[3].Label = "Suma s DPH";
                }
            }

            TextBoxItemViewModel invNum = indexer["Invoicenumber", null] as TextBoxItemViewModel;

            if (invNum != null)
            {
                invNum.TextValue = invNum.TextValue.Trim(':').Trim();
            }

            ComboBoxItemViewModel mappedDlznik = indexer["MappedDlznik", string.Empty] as ComboBoxItemViewModel;
            if (mappedDlznik != null)
            {
                indexer.ControlItems.Remove(mappedDlznik);
            }

            ComboBoxItemViewModel fopo = indexer["Fopo", string.Empty] as ComboBoxItemViewModel;
            if (fopo != null)
            {
                indexer.ControlItems.Remove(fopo);
            }

            DateTimeItemViewModel dlznikDatumNarodenia = indexer["DlznikDatumNarodenia", string.Empty] as DateTimeItemViewModel;
            if (dlznikDatumNarodenia != null)
            {
                //indexer.ControlItems.Remove(dlznikDatumNarodenia);
                dlznikDatumNarodenia.Hidden = true;
            }

            TextBoxItemViewModel spisovaZnackaEX = indexer["SpisovaZnackaEX", string.Empty] as TextBoxItemViewModel;
            if (spisovaZnackaEX != null)
            {
                //indexer.ControlItems.Remove(spisovaZnackaEX);
                spisovaZnackaEX.Hidden = true;
            }

            TextBoxItemViewModel spisovaZnackaEREk = indexer["SpisovaZnackaEREk", string.Empty] as TextBoxItemViewModel;
            if (spisovaZnackaEREk != null)
            {
                //indexer.ControlItems.Remove(spisovaZnackaEREk);
                spisovaZnackaEREk.Hidden = true;
            }

            // insert invoice table
            LineItemViewModel invoiceItems = indexer["InvoiceLineItems", string.Empty] as LineItemViewModel;

            TextBoxItemViewModel totalSum = indexer["TotalSum", string.Empty] as TextBoxItemViewModel;

            if (totalSum != null && invoiceItems == null)
            {
                invoiceItems = new LineItemViewModel()
                {
                    Label = "Položky faktúry",
                    FieldName = "InvoiceLineItems",
                    IsTable = true,
                    Margin = "0",
                    TableIsFixed = false,
                    ColumnSpacing = 2,
                    MaxRows = 2000,
                    TableSingleClickType = TableSingleClickType.Cell
                };

                TextBoxItemViewModel ex = new TextBoxItemViewModel()
                {
                    FieldName = "ExCol",
                    Label = "Sp. zn. (EX)",
                    MinimalWidth = 40,
                    MaxWidth = 40,
                    RegularExpression = @"^[0-9]{1,4}[Ee][Xx][ ]{0,1}[0-9]{1,7}[ ]{0,1}[/][ ]{0,1}[0-9]{2,4}[ ]{0,1}[\-][ ]{0,1}[0-9]{1,3}$|^[Ee][Xx][ ]{0,1}[0-9]{1,7}[ ]{0,1}[/][ ]{0,1}[0-9]{2,4}[ ]{0,1}[\-][ ]{0,1}[0-9]{1,3}$|^[0-9]{1,4}[Ee][Xx][ ]{0,1}[0-9]{1,7}[ ]{0,1}[/][ ]{0,1}[0-9]{2,4}$|^[Ee][Xx][ ]{0,1}[0-9]{1,7}[ ]{0,1}[/][ ]{0,1}[0-9]{2,4}$|^[0-9]{1,4}[ ]{0,1}[Cc][Bb][Ii][ ]{0,1}[/]{0,1}[ ]{0,1}[0-9]{1,7}[ ]{0,1}[/][ ]{0,1}[0-9]{2,4}$|^[0-9]{1,4}[ ]{0,1}[Dd][Kk][ ]{0,1}[/]{0,1}[ ]{0,1}[0-9]{1,7}[ ]{0,1}[/][ ]{0,1}[0-9]{2,4}$|^[0-9]{1,4}[ ]{0,1}[Kk][ ]{0,1}[/]{0,1}[ ]{0,1}[0-9]{1,7}[ ]{0,1}[/][ ]{0,1}[0-9]{2,4}$|^[0-9]{1,4}[ ]{0,1}[Dd][ ]{0,1}[/]{0,1}[ ]{0,1}[0-9]{1,7}[ ]{0,1}[/][ ]{0,1}[0-9]{2,4}$|^$",
                };

                TextBoxItemViewModel er = new TextBoxItemViewModel()
                {
                    FieldName = "ErCol",
                    Label = "Sp. zn. (ER, Ek)",
                    MinimalWidth = 20,
                    MaxWidth = 20,
                    RegularExpression = @"^[0-9]{1,4}[ ]{0,1}[Ee][ ]{0,1}[RrKk][ ]{0,1}[/][ ]{0,1}[0-9]{1,5}[ ]{0,1}[/][ ]{0,1}[0-9]{1,4}[ ]{0,1}[\-][ ]{0,1}[0-9]{1,4}$|^[0-9]{1,4}[ ]{0,1}[Ee][ ]{0,1}[RrKk][ ]{0,1}[/][ ]{0,1}[0-9]{1,5}[ ]{0,1}[/][ ]{0,1}[0-9]{1,4}$|^[0-9]{1,4}[ ]{0,1}[Ee][ ]{0,1}[RrKk][ ]{0,1}[0-9]{1,5}[ ]{0,1}[/][ ]{0,1}[0-9]{1,4}[ ]{0,1}[\-][ ]{0,1}[0-9]{1,4}$|^[0-9]{1,4}[ ]{0,1}[Ee][ ]{0,1}[RrKk][ ]{0,1}[0-9]{1,5}[ ]{0,1}[/][ ]{0,1}[0-9]{1,4}$|^[Ee][ ]{0,1}[RrKk][ ]{0,1}[/][ ]{0,1}[0-9]{1,5}[ ]{0,1}[/][ ]{0,1}[0-9]{1,4}[ ]{0,1}[\-][ ]{0,1}[0-9]{1,4}$|^[Ee][ ]{0,1}[RrKk][ ]{0,1}[/][ ]{0,1}[0-9]{1,5}[ ]{0,1}[/][ ]{0,1}[0-9]{1,4}$|^[Ee][ ]{0,1}[RrKk][ ]{0,1}[0-9]{1,5}[ ]{0,1}[/][ ]{0,1}[0-9]{1,4}[ ]{0,1}[\-][ ]{0,1}[0-9]{1,4}$|^[Ee][ ]{0,1}[RrKk][ ]{0,1}[0-9]{1,5}[ ]{0,1}[/][ ]{0,1}[0-9]{1,4}$|^[0-9]{3,5}\*[0-9]{5,7}$|^$",
                };

                ComboBoxItemViewModel searchBy = new ComboBoxItemViewModel()
                {
                    Label = "Hľadať",
                    FieldName = "SearchByDlznikCol",
                    MinimalWidth = 20,
                    MaxWidth = 20,
                    ConnectionStringType = ConnectionStringType.None
                };

                TextBoxItemViewModel dlznikText = new TextBoxItemViewModel()
                {
                    FieldName = "SearchTextDlznikCol",
                    Label = "Hľadať text",
                    MinimalWidth = 20,
                    MaxWidth = 20
                };

                ComboBoxItemViewModel mappedDlznikCol = new ComboBoxItemViewModel()
                {
                    Label = "Dlžník",
                    FieldName = "MappedDlznikCol",
                    MinimalWidth = 20,
                    MaxWidth = 20,
                    ConnectionStringType = ConnectionStringType.None
                };

                ComboBoxItemViewModel dlznikDruhCol = new ComboBoxItemViewModel()
                {
                    Label = "Druh osoby",
                    FieldName = "DlznikDruhCol",
                    MinimalWidth = 20,
                    MaxWidth = 20,
                    ConnectionStringType = ConnectionStringType.None
                };

                DateTimeItemViewModel dlznikDatumNarodeniaCol = new DateTimeItemViewModel()
                {
                    Label = "Dlžník daumt narodenia",
                    Hidden = true,
                    FieldName = "DlznikDatumNarodeniaCol",
                    MinimalWidth = 20,
                    MaxWidth = 20
                };

                TextBoxItemViewModel withoutVAT = new TextBoxItemViewModel()
                {
                    FieldName = "WithoutVATCol",
                    Label = "Bez DPH",
                    MinimalWidth = 20,
                    MaxWidth = 20,
                    IsNumericField = true,
                    Decimals = 3
                };

                TextBoxItemViewModel vat = new TextBoxItemViewModel()
                {
                    FieldName = "VATRateCol",
                    Label = "Sadzba DPH",
                    MinimalWidth = 20,
                    MaxWidth = 20,
                    IsNumericField = true,
                    Decimals = 3
                };

                TextBoxItemViewModel vatAmount = new TextBoxItemViewModel()
                {
                    FieldName = "VAT",
                    Label = "DPH",
                    MinimalWidth = 20,
                    MaxWidth = 20,
                    IsNumericField = true,
                    Decimals = 3
                };

                TextBoxItemViewModel sumWithVAT = new TextBoxItemViewModel()
                {
                    FieldName = "SumWithVATCol",
                    Label = "Suma s DPH",
                    MinimalWidth = 20,
                    MaxWidth = 20,
                    IsNumericField = true,
                    Decimals = 3
                };

                searchBy.Items.Add(new DataValueItem() { Id = "Name", Text = "Podľa mena", IsSelected = true });
                searchBy.Items.Add(new DataValueItem() { Id = "RC", Text = "Podľa rodného čísla" });
                searchBy.Items.Add(new DataValueItem() { Id = "BirthDate", Text = "Podľa dátumu narodenia" });
                searchBy.Items.Add(new DataValueItem() { Id = "ICO", Text = "Podľa IČO" });

                UpdateDruhOsoby(dlznikDruhCol);

                invoiceItems.Columns.Add(ex);
                invoiceItems.Columns.Add(er);
                invoiceItems.Columns.Add(searchBy);
                invoiceItems.Columns.Add(dlznikText);
                invoiceItems.Columns.Add(mappedDlznikCol);
                invoiceItems.Columns.Add(dlznikDruhCol);
                invoiceItems.Columns.Add(dlznikDatumNarodeniaCol);

                invoiceItems.Columns.Add(withoutVAT);
                invoiceItems.Columns.Add(vat);
                invoiceItems.Columns.Add(vatAmount);
                invoiceItems.Columns.Add(sumWithVAT);

                invoiceItems.InsertRow(0, invoiceItems.AddNewLine());
                //invoiceItems.ShowHeader(invoiceItems.GetLine(0));

                invoiceItems.UpdateTableLineWithDefaults(invoiceItems.GetLine(0));
                invoiceItems.UpdateLineAndRowIndex();

                LineItemViewModel tableDlznikSearch = indexer["TableDlznikSearch", string.Empty] as LineItemViewModel;

                if (tableDlznikSearch != null)
                {
                    indexer.ControlItems.Remove(tableDlznikSearch);
                    indexer.ControlItems.Insert(indexer.ControlItems.IndexOf(totalSum), invoiceItems);

                    TextBoxItemViewModel oznacenieDodavky = indexer["OznacenieDodavky", null] as TextBoxItemViewModel;
                    if (oznacenieDodavky != null)
                    {
                        string[] words = oznacenieDodavky.TextValue.Split(' ');
                        StringBuilder ret = new StringBuilder();

                        string currentLine = string.Empty;

                        foreach (var word in words)
                        {
                            if (currentLine.Length > 0 && currentLine.Length + word.Length > 50)
                            {
                                ret.AppendLine(currentLine);
                                currentLine = string.Empty;
                            }

                            if (word.Length > 0)
                            {
                                currentLine += word + " ";
                            }
                        }

                        if (currentLine.Length > 0)
                        {
                            ret.AppendLine(currentLine);
                        }

                        oznacenieDodavky.TextValue = ret.ToString().Trim();
                    }
                }
            }

            if (vatSummary != null && invoiceItems != null)
            {
                bool exOrErIsEmpty = true;

                if ((spisovaZnackaEX != null && string.IsNullOrEmpty(spisovaZnackaEX.TextValue)))
                {
                    int indexOfDoc = -1;

                    for (int ii = 0; ii < batchInfo.Documents.Count; ii++)
                    {
                        if (batchInfo.Documents[ii].Name == docInfo.Name)
                        {
                            indexOfDoc = ii;
                        }
                    }

                    if (indexOfDoc > 0)
                    {
                        try
                        {
                            DocumentInfo firstDoc = batchInfo.Documents[0];

                            string xmlDataPath = DocumentObject.GetDataFilePath(firstDoc);

                            IndexerViewModel firstPageData = ObjectSerializer.ObjectSerializer.Load<IndexerViewModel>(xmlDataPath);

                            if (firstPageData != null)
                            {
                                TextBoxItemViewModel spisovaZnackaExFirst = firstPageData["SpisovaZnackaEX", null] as TextBoxItemViewModel;
                                TextBoxItemViewModel spisovaZnackaErFirst = firstPageData["SpisovaZnackaEREk", null] as TextBoxItemViewModel;

                                DateTimeItemViewModel datumnarodeniaItemFirst = firstPageData["DatumNarodenia", null] as DateTimeItemViewModel;
                                TextBoxItemViewModel rodneCisloItemFirst = firstPageData["RodneCislo", null] as TextBoxItemViewModel;
                                TextBoxItemViewModel icoItemFirst = firstPageData["ICO", null] as TextBoxItemViewModel;
                                TextBoxItemViewModel menoDlznikaItemFirst = firstPageData["NazovDlznika", null] as TextBoxItemViewModel;

                                DateTimeItemViewModel datumnarodeniaItem = indexer["DatumNarodenia", null] as DateTimeItemViewModel;
                                TextBoxItemViewModel rodneCisloItem = indexer["RodneCislo", null] as TextBoxItemViewModel;
                                TextBoxItemViewModel icoItem = indexer["ICO", null] as TextBoxItemViewModel;
                                TextBoxItemViewModel menoDlznikaItem = indexer["NazovDlznika", null] as TextBoxItemViewModel;

                                if (spisovaZnackaExFirst != null && !string.IsNullOrEmpty(spisovaZnackaExFirst.TextValue))
                                {
                                    spisovaZnackaEX.TextValue = spisovaZnackaExFirst.TextValue;
                                    spisovaZnackaEX.Zone = new Rectangle(0, 0, 20, 20);
                                }

                                if (spisovaZnackaEREk != null && string.IsNullOrEmpty(spisovaZnackaEREk.TextValue) &&
                                    spisovaZnackaErFirst != null && !string.IsNullOrEmpty(spisovaZnackaErFirst.TextValue))
                                {
                                    spisovaZnackaEREk.TextValue = spisovaZnackaErFirst.TextValue;
                                    spisovaZnackaEREk.Zone = new Rectangle(0, 0, 20, 20);
                                }

                                if (rodneCisloItem != null && string.IsNullOrEmpty(rodneCisloItem.TextValue) &&
                                    rodneCisloItemFirst != null && !string.IsNullOrEmpty(rodneCisloItemFirst.TextValue))
                                {
                                    rodneCisloItem.TextValue = rodneCisloItemFirst.TextValue;
                                    rodneCisloItem.Zone = new Rectangle(0, 0, 20, 20);
                                }

                                if (icoItem != null && string.IsNullOrEmpty(icoItem.TextValue) &&
                                    icoItemFirst != null && !string.IsNullOrEmpty(icoItemFirst.TextValue))
                                {
                                    icoItem.TextValue = icoItemFirst.TextValue;
                                    icoItem.Zone = new Rectangle(0, 0, 20, 20);
                                }

                                if (datumnarodeniaItem != null && !datumnarodeniaItem.Date.HasValue &&
                                    datumnarodeniaItemFirst != null && datumnarodeniaItemFirst.Date.HasValue)
                                {
                                    datumnarodeniaItem.Date = datumnarodeniaItemFirst.Date;
                                    datumnarodeniaItem.Zone = new Rectangle(0, 0, 20, 20);
                                }

                                if (menoDlznikaItem != null /*&& string.IsNullOrEmpty(menoDlznikaItem.TextValue)*/ &&
                                    menoDlznikaItemFirst != null && !string.IsNullOrEmpty(menoDlznikaItemFirst.TextValue))
                                {
                                    menoDlznikaItem.TextValue = menoDlznikaItemFirst.TextValue;
                                    menoDlznikaItem.Zone = menoDlznikaItem.Zone.IsEmpty ? new Rectangle(0, 0, 20, 20) : menoDlznikaItem.Zone;
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            MainProperties.FormatMessageTextToLog(ex.ToString(), true, true, null, MainProperties.MainPropertiesGlobal.LogDirectory, Environment.UserName, false);
                        }

                    }
                }

                if ((spisovaZnackaEX != null && !string.IsNullOrEmpty(spisovaZnackaEX.TextValue)) ||
                    (spisovaZnackaEREk != null && !string.IsNullOrEmpty(spisovaZnackaEREk.TextValue)))
                {
                    exOrErIsEmpty = false;
                }

                if (exOrErIsEmpty)
                {
                    MapInvoiceLineItemsFromVATSummaryTable(vatSummary, invoiceItems);

                    return "Nebola  nájdená žiadna spisová značka!";
                }
                else
                {
                    // map Ex Er
                    MapInvoiceLineItemsFromLineItems(docInfo, indexer, vatSummary, invoiceItems/*, spisovaZnackaEX, spisovaZnackaEREk*/);
                }
            }

            return string.Empty;
        }

        private static void MapInvoiceLineItemsFromLineItems(DocumentInfo docInfo, IndexerViewModel indexer, LineItemViewModel vatSummary, LineItemViewModel invoiceItems)
        {
            Dictionary<string, Tuple<PageInfo, ResultData, FulltextDataExtended>> pageMapping = new Dictionary<string, Tuple<PageInfo, ResultData, FulltextDataExtended>>();
            string recoPath = OCRObject.GetRecoResultDataFilePath(docInfo);

            if (File.Exists(recoPath))
            {
                List<OCRObject> ocrObjectsForDoc = null;

                ocrObjectsForDoc = OCRObject.LoadResultDataForDocument(recoPath);

                if (ocrObjectsForDoc != null && ocrObjectsForDoc.Count > 0)
                {
                    foreach (var pageInfo in docInfo.Pages)
                    {
                        try
                        {
                            if (pageInfo != null &&
                                pageInfo.ExtendedNode != null &&
                                pageInfo.ExtendedNode.Attributes["ProcessingObjectID"] != null)
                            {
                                string pageId = pageInfo.ExtendedNode.Attributes["ProcessingObjectID"].Value;

                                foreach (var ocrObject in ocrObjectsForDoc)
                                {
                                    if (ocrObject.ObjectID == pageId && ocrObject.ResultData != null)
                                    {
                                        FulltextDataExtended fxData = null;

                                        if (File.Exists(pageInfo.GetFulltextPath()))
                                        {
                                            fxData = ObjectSerializer.ObjectSerializer.Load<FulltextDataExtended>(pageInfo.GetFulltextPath());

                                            pageMapping.Add(pageId, new Tuple<PageInfo, ResultData, FulltextDataExtended>(pageInfo, ocrObject.ResultData, fxData));
                                            break;
                                        }
                                    }
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            MainProperties.FormatMessageTextToLog(ex.ToString(), true, true, null, MainProperties.MainPropertiesGlobal.LogDirectory, Environment.UserName, false);
                        }
                    }
                }
            }


            List<Tuple<string, Rectangle, string>> exAlternatives = new List<Tuple<string, Rectangle, string>>();
            List<Tuple<string, Rectangle, string>> erAlternatives = new List<Tuple<string, Rectangle, string>>();

            foreach (var pageKey in pageMapping.Keys)
            {
                Tuple<PageInfo, ResultData, FulltextDataExtended> pageValue = pageMapping[pageKey];

                GetRecoItemAlternatives("SpisovaZnackaEX", "SpisovaZnackaEX", indexer, pageKey, pageValue.Item2, exAlternatives, new List<string>() { "EX-", "EX_" }, new List<string>() { "EX", "EX" });

                GetRecoItemAlternatives("SpisovaZnackaEr", "SpisovaZnackaEREk", indexer, pageKey, pageValue.Item2, erAlternatives, new List<string>(), new List<string>());
            }

            RemoveDuplictiesInAlternatives(exAlternatives);
            RemoveDuplictiesInAlternatives(erAlternatives);

            /*
            if (ex != null && ex.RecognizedValue != null)
            {
                GetRecoItemAlternatives(exAlternatives);
            }

            if (er != null && er.RecognizedValue != null)
            {
                GetRecoItemAlternatives(erAlternatives);
            }*/

            List<Tuple<Rectangle, string, Rectangle, string, Rectangle, string>> lineAlternatives = new List<Tuple<Rectangle, string, Rectangle, string, Rectangle, string>>();

            bool oneLine = false;

            if (exAlternatives.Count <= 1 && erAlternatives.Count <= 1)
            {
                if (exAlternatives.Count == 1 && erAlternatives.Count == 1)
                {
                    lineAlternatives.Add(new Tuple<Rectangle, string, Rectangle, string, Rectangle, string>(Rectangle.Union(exAlternatives[0].Item2, erAlternatives[0].Item2), exAlternatives[0].Item1, exAlternatives[0].Item2, erAlternatives[0].Item1, erAlternatives[0].Item2, exAlternatives[0].Item3));
                    oneLine = true;
                }
                else
                {
                    if (exAlternatives.Count == 1 && erAlternatives.Count == 0)
                    {
                        lineAlternatives.Add(new Tuple<Rectangle, string, Rectangle, string, Rectangle, string>(exAlternatives[0].Item2, exAlternatives[0].Item1, exAlternatives[0].Item2, null, Rectangle.Empty, exAlternatives[0].Item3));
                        oneLine = true;
                    }
                    else
                    {
                        if (exAlternatives.Count == 0 && erAlternatives.Count == 1)
                        {
                            lineAlternatives.Add(new Tuple<Rectangle, string, Rectangle, string, Rectangle, string>(erAlternatives[0].Item2, null, Rectangle.Empty, erAlternatives[0].Item1, erAlternatives[0].Item2, erAlternatives[0].Item3));
                            oneLine = true;
                        }
                    }
                }

                erAlternatives.Clear();
            }
            else
            {
                foreach (var exAlt in exAlternatives)
                {
                    Rectangle lineZone = exAlt.Item2;

                    Tuple<string, Rectangle, string> foundAlt = null;

                    foreach (var erAlt in erAlternatives)
                    {
                        Rectangle erLineZone = erAlt.Item2;

                        if (exAlt.Item3 == erAlt.Item3/*musia byt z 1 strany*/ && !Rectangle.Intersect(lineZone, erLineZone).IsEmpty)
                        {
                            lineZone = Rectangle.Union(lineZone, erLineZone);
                            foundAlt = erAlt;
                            lineAlternatives.Add(new Tuple<Rectangle, string, Rectangle, string, Rectangle, string>(lineZone, exAlt.Item1, exAlt.Item2, erAlt.Item1, erAlt.Item2, exAlt.Item3));
                            break;
                        }
                    }

                    if (foundAlt != null)
                    {
                        erAlternatives.Remove(foundAlt);
                    }
                    else
                    {
                        lineAlternatives.Add(new Tuple<Rectangle, string, Rectangle, string, Rectangle, string>(exAlt.Item2, exAlt.Item1, exAlt.Item2, null, Rectangle.Empty, exAlt.Item3));
                    }
                }
            }

            foreach (var erAlt in erAlternatives)
            {
                lineAlternatives.Add(new Tuple<Rectangle, string, Rectangle, string, Rectangle, string>(erAlt.Item2, null, Rectangle.Empty, erAlt.Item1, erAlt.Item2, erAlt.Item3));
            }

            if (lineAlternatives.Count > 0)
            {
                lineAlternatives.Sort(delegate (Tuple<Rectangle, string, Rectangle, string, Rectangle, string> item1, Tuple<Rectangle, string, Rectangle, string, Rectangle, string> item2)
                {
                    return item1.Item1.Top.CompareTo(item2.Item1.Top);
                });
            }

            int rowsCount = invoiceItems.RowsCount;

            for (int i = 0; i < rowsCount; i++)
            {
                invoiceItems.DeleteLine(0);
            }

            int lastInserted = 0;
            int exColIndex = -1;
            int erColIndex = -1;
            Rectangle exColZone = Rectangle.Empty;
            Rectangle erColZone = Rectangle.Empty;

            foreach (var line in lineAlternatives)
            {
                Rectangle lineZone = line.Item1;
                invoiceItems.InsertRow(lastInserted, invoiceItems.AddNewLine());
                SelectableItemCollection<ParentItemViewModel> newRow = invoiceItems.GetLine(lastInserted);
                lastInserted++;

                string imageFileName = string.Empty;

                if (pageMapping.ContainsKey(line.Item6))
                {
                    imageFileName = Path.GetFileNameWithoutExtension(pageMapping[line.Item6].Item1.Path);
                }

                foreach (var col in newRow)
                {
                    if (col.FieldName == "ExCol")
                    {
                        exColIndex = invoiceItems.Columns.IndexOf(col);

                        TextBoxItemViewModel newVal = col as TextBoxItemViewModel;

                        if (col != null && line.Item2 != null)
                        {
                            newVal.TextValue = line.Item2;
                            newVal.PageFileNameWithoutExtension = imageFileName;
                            newVal.Zone = line.Item3;

                            if (exColZone.IsEmpty)
                            {
                                exColZone = line.Item3;
                            }
                            else
                            {
                                if (!line.Item3.IsEmpty)
                                {
                                    exColZone = Rectangle.Union(exColZone, line.Item3);
                                }
                            }
                        }
                    }
                    if (col.FieldName == "ErCol" && line.Item4 != null)
                    {
                        erColIndex = invoiceItems.Columns.IndexOf(col);

                        TextBoxItemViewModel newVal = col as TextBoxItemViewModel;

                        if (col != null)
                        {
                            newVal.TextValue = line.Item4;
                            newVal.PageFileNameWithoutExtension = imageFileName;
                            newVal.Zone = line.Item5;

                            if (erColZone.IsEmpty)
                            {
                                erColZone = line.Item5;
                            }
                            else
                            {
                                if (!line.Item5.IsEmpty)
                                {
                                    erColZone = Rectangle.Union(erColZone, line.Item5);
                                }
                            }
                        }
                    }
                }

                if (!oneLine)
                {
                    int precision = 3;
                    decimal tolerance = (decimal)0.1;

                    if (vatSummary != null && vatSummary.IndexerControl != null)
                    {
                        GetInvoiceParams(vatSummary.IndexerControl, ref precision, ref tolerance);
                    }

                    // try to search data in lines
                    Rectangle lineZoneToSearch = new Rectangle(0, line.Item1.Y, 10, line.Item1.Height); // zaujima ma iba vyska

                    DateTimeItemViewModel vatDate = indexer["VATDate", null] as DateTimeItemViewModel;

                    // get numeric items in this lines
                    if (pageMapping.ContainsKey(line.Item6))
                    {
                        FulltextDataExtended fxData = pageMapping[line.Item6].Item3;
                        string pageId = Path.GetFileNameWithoutExtension(pageMapping[line.Item6].Item1.Path);

                        if (fxData != null && fxData.FulltextData != null && fxData.FulltextData.RecognizedSums != null)
                        {
                            List<RecognizedSum> sumsInLine = new List<RecognizedSum>();

                            foreach (var sum in fxData.FulltextData.RecognizedSums)
                            {
                                Rectangle zoneSum = new Rectangle(0, sum.SumRectangle.Y, 10, sum.SumRectangle.Height); // zaujima ma iba vyska

                                if (!Rectangle.Intersect(zoneSum, lineZoneToSearch).IsEmpty && Rectangle.Intersect(line.Item1, sum.SumRectangle).IsEmpty)
                                {
                                    sumsInLine.Add(sum);
                                }
                            }

                            if (sumsInLine.Count > 0)
                            {
                                sumsInLine.Sort(delegate (RecognizedSum item1, RecognizedSum item2)
                                {
                                    return item1.SumRectangle.X.CompareTo(item2.SumRectangle.X);
                                });

                                decimal nulovaDan = 0;
                                decimal znizenaDan = ExekucieBatchPlugin.ConfigurationDataStatic.GetZnizenaDan(vatDate?.Date);
                                decimal zvysenaDan = ExekucieBatchPlugin.ConfigurationDataStatic.GetZvysenaDan(vatDate?.Date);

                                List<RecognizedSum> vatRates = new List<RecognizedSum>();
                                RecognizedSum zeroRate = null;

                                bool found = false;

                                foreach (var sum in sumsInLine)
                                {
                                    if (sum.Number == znizenaDan || sum.Number == zvysenaDan)
                                    {
                                        vatRates.Add(sum);
                                    }

                                    if (sum.Number == nulovaDan)
                                    {
                                        zeroRate = sum;
                                    }
                                }

                                if (zeroRate != null)
                                {
                                    vatRates.Add(zeroRate);
                                }

                                if (vatRates.Count > 0)
                                {
                                    foreach (var vatRate in vatRates)
                                    {
                                        foreach (var sum in sumsInLine)
                                        {
                                            if (sum == vatRate)
                                            {
                                                continue;
                                            }

                                            decimal countedDPH = Math.Round(sum.Number * vatRate.Number / (decimal)100, precision);
                                            decimal total = sum.Number + countedDPH;

                                            foreach (var dph in sumsInLine)
                                            {
                                                if (dph == vatRate || dph == sum)
                                                {
                                                    continue;
                                                }

                                                if (dph.Number - tolerance <= countedDPH && dph.Number + tolerance >= countedDPH)
                                                {
                                                    foreach (var cell in newRow)
                                                    {
                                                        if (cell.FieldName == "WithoutVATCol")
                                                        {
                                                            TextBoxItemViewModel temp = cell as TextBoxItemViewModel;
                                                            if (cell != null)
                                                            {
                                                                temp.TextValue = sum.Number.ToString();
                                                                temp.PageFileNameWithoutExtension = pageId;
                                                                temp.Zone = sum.SumRectangle;
                                                            }
                                                        }
                                                        if (cell.FieldName == "VATRateCol")
                                                        {
                                                            TextBoxItemViewModel temp = cell as TextBoxItemViewModel;
                                                            if (cell != null)
                                                            {
                                                                temp.TextValue = vatRate.Number.ToString();
                                                                temp.PageFileNameWithoutExtension = pageId;
                                                                temp.Zone = vatRate.SumRectangle;
                                                            }
                                                        }
                                                        if (cell.FieldName == "VAT")
                                                        {
                                                            TextBoxItemViewModel temp = cell as TextBoxItemViewModel;
                                                            if (cell != null)
                                                            {
                                                                temp.TextValue = dph.Number.ToString();
                                                                temp.PageFileNameWithoutExtension = pageId;
                                                                temp.Zone = dph.SumRectangle;
                                                            }
                                                        }
                                                    }

                                                    found = true;
                                                    break;
                                                }
                                            }

                                            if (found)
                                            {
                                                foreach (var totalSum in sumsInLine)
                                                {
                                                    if (totalSum == vatRate || totalSum == sum)
                                                    {
                                                        continue;
                                                    }

                                                    if (totalSum.Number - tolerance <= total && totalSum.Number + tolerance >= total)
                                                    {
                                                        foreach (var cell in newRow)
                                                        {
                                                            if (cell.FieldName == "SumWithVATCol")
                                                            {
                                                                TextBoxItemViewModel temp = cell as TextBoxItemViewModel;
                                                                if (cell != null)
                                                                {
                                                                    temp.TextValue = totalSum.Number.ToString();
                                                                    temp.PageFileNameWithoutExtension = pageId;
                                                                    temp.Zone = totalSum.SumRectangle;
                                                                }
                                                            }
                                                        }
                                                    }
                                                }

                                                break;
                                            }
                                        }

                                        if (found)
                                        {
                                            break;
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }

            if (invoiceItems.RowsCount == 0)
            {
                invoiceItems.InsertRow(0, invoiceItems.AddNewLine());
            }
            else
            {
                if (oneLine)
                {
                    //vatSummary
                    if (vatSummary != null && vatSummary.RowsCount > 0)
                    {
                        SelectableItemCollection<ParentItemViewModel> row0 = vatSummary.GetLine(0);

                        if (row0.Count == 4 && invoiceItems.RowsCount == 1)
                        {
                            TextBoxItemViewModel bezDPH = row0[0] as TextBoxItemViewModel;
                            TextBoxItemViewModel dphRate = row0[1] as TextBoxItemViewModel;
                            TextBoxItemViewModel dph = row0[2] as TextBoxItemViewModel;
                            TextBoxItemViewModel sDPH = row0[3] as TextBoxItemViewModel;

                            SelectableItemCollection<ParentItemViewModel> row0Items = invoiceItems.GetLine(0);

                            foreach (var cell in row0Items)
                            {
                                if (cell.FieldName == "WithoutVATCol")
                                {
                                    TextBoxItemViewModel temp = cell as TextBoxItemViewModel;
                                    if (cell != null)
                                    {
                                        temp.TextValue = bezDPH.TextValue;
                                        temp.PageFileNameWithoutExtension = bezDPH.PageFileNameWithoutExtension;
                                        temp.Zone = bezDPH.Zone;
                                    }
                                }
                                if (cell.FieldName == "VATRateCol")
                                {
                                    TextBoxItemViewModel temp = cell as TextBoxItemViewModel;
                                    if (cell != null)
                                    {
                                        temp.TextValue = dphRate.TextValue;
                                        temp.PageFileNameWithoutExtension = dphRate.PageFileNameWithoutExtension;
                                        temp.Zone = dphRate.Zone;
                                    }
                                }
                                if (cell.FieldName == "VAT")
                                {
                                    TextBoxItemViewModel temp = cell as TextBoxItemViewModel;
                                    if (cell != null)
                                    {
                                        temp.TextValue = dph.TextValue;
                                        temp.PageFileNameWithoutExtension = dph.PageFileNameWithoutExtension;
                                        temp.Zone = dph.Zone;
                                    }
                                }

                                if (cell.FieldName == "SumWithVATCol")
                                {
                                    TextBoxItemViewModel temp = cell as TextBoxItemViewModel;
                                    if (cell != null)
                                    {
                                        temp.TextValue = sDPH.TextValue;
                                        temp.PageFileNameWithoutExtension = sDPH.PageFileNameWithoutExtension;
                                        temp.Zone = sDPH.Zone;
                                    }
                                }
                            }
                        }
                    }
                }
            }

            invoiceItems.UpdateTableLineWithDefaults(invoiceItems.GetLine(0));
            invoiceItems.UpdateLineAndRowIndex();
        }

        private static void RemoveDuplictiesInAlternatives(List<Tuple<string, Rectangle, string>> alternatives)
        {
            List<Tuple<string, Rectangle, string>> altToDelete = new List<Tuple<string, Rectangle, string>>();

            for (int i = 0; i < alternatives.Count - 1; i++)
            {
                var altMain = alternatives[i];

                if (altMain == null || string.IsNullOrEmpty(altMain.Item1))
                {
                    continue;
                }

                for (int j = i + 1; j < alternatives.Count; j++)
                {
                    var alt = alternatives[j];

                    if (alt == null || string.IsNullOrEmpty(alt.Item1))
                    {
                        continue;
                    }

                    if (altMain.Item1.ToUpper().Contains(alt.Item1.ToUpper()) || alt.Item1.ToUpper().Contains(altMain.Item1.ToUpper()))
                    {
                        if (altMain.Item1.Length >= alt.Item1.Length)
                        {
                            if (!altToDelete.Contains(alt))
                            {
                                altToDelete.Add(alt);
                            }
                        }
                        else
                        {
                            if (!altToDelete.Contains(altMain))
                            {
                                altToDelete.Add(altMain);
                            }
                        }
                    }
                }
            }

            foreach (var alt in altToDelete)
            {
                alternatives.Remove(alt);
            }
        }

        private static void GetRecoItemAlternatives(string resultItemName, string indexerItemName, IndexerViewModel indexer, string pageId, ResultData resultData, List<Tuple<string, Rectangle, string>> itemAlternatives, List<string> replaceWords, List<string> replaceWordsTo)
        {
            ResultItem resultItem = resultData[resultItemName];

            string resultText = string.Empty;

            if (!string.IsNullOrEmpty(resultItem.TextValue))
            {
                resultText = resultItem.TextValue.ToUpper().Replace(" ", "");

                for (int i = 0; i < replaceWords.Count; i++)
                {
                    resultText = resultText.Replace(replaceWords[i], replaceWordsTo[i]);
                }
            }

            if (!string.IsNullOrEmpty(resultItem.TextValue))
            {
                itemAlternatives.Add(new Tuple<string, Rectangle, string>(resultText, resultItem.Zone, pageId));
            }
            else
            {
                TextBoxItemViewModel itm = indexer[indexerItemName, null] as TextBoxItemViewModel;

                if (itm == null || string.IsNullOrEmpty(itm.TextValue))
                {
                    itemAlternatives.Add(new Tuple<string, Rectangle, string>(string.Empty, resultItem.Zone, pageId));
                }
                else
                {
                    itemAlternatives.Add(new Tuple<string, Rectangle, string>(itm.TextValue.Replace(" ", ""), itm.Zone, pageId));
                }
            }

            if (resultItem.Alternatives != null && resultItem.Alternatives.Count > 0)
            {
                foreach (var alt in resultItem.Alternatives)
                {
                    if (alt.Value != null)
                    {
                        string val = alt.Value.ToString().ToUpper().Trim().Replace(" ", "");

                        for (int i = 0; i < replaceWords.Count; i++)
                        {
                            val = val.Replace(replaceWords[i], replaceWordsTo[i]);
                        }

                        bool duplicty = false;

                        // search duplicties
                        foreach (var item in itemAlternatives)
                        {
                            Rectangle intersect = Rectangle.Intersect(item.Item2, alt.Zone);
                            if (!intersect.IsEmpty || item.Item1 == val)
                            {
                                duplicty = true;
                                break;
                            }
                        }

                        if (!duplicty)
                        {
                            itemAlternatives.Add(new Tuple<string, Rectangle, string>(val.Replace(" ", ""), alt.Zone, pageId));
                        }
                    }
                }
            }
        }

        private static void MapInvoiceLineItemsFromVATSummaryTable(LineItemViewModel vatSummary, LineItemViewModel invoiceItems)
        {
            int rowsCount = invoiceItems.RowsCount;

            for (int i = 0; i < rowsCount; i++)
            {
                invoiceItems.DeleteLine(0);
            }

            rowsCount = vatSummary.RowsCount;

            int lastInserted = 0;

            for (int i = 0; i < rowsCount; i++)
            {
                SelectableItemCollection<ParentItemViewModel> row = vatSummary.GetLine(i);

                TextBoxItemViewModel bezDPH = row[0] as TextBoxItemViewModel;
                TextBoxItemViewModel dphPer = row[1] as TextBoxItemViewModel;
                TextBoxItemViewModel dphVal = row[2] as TextBoxItemViewModel;
                TextBoxItemViewModel amount = row[3] as TextBoxItemViewModel;

                if ((bezDPH != null || dphVal != null || dphVal != null || amount != null) &&
                    (!string.IsNullOrEmpty(bezDPH.TextValue) || !string.IsNullOrEmpty(dphVal.TextValue) || !string.IsNullOrEmpty(dphVal.TextValue) || !string.IsNullOrEmpty(amount.TextValue)))
                {
                    invoiceItems.InsertRow(lastInserted, invoiceItems.AddNewLine());
                    SelectableItemCollection<ParentItemViewModel> newRow = invoiceItems.GetLine(lastInserted);
                    lastInserted++;

                    foreach (var col in newRow)
                    {
                        if (col.FieldName == "WithoutVATCol")
                        {
                            TextBoxItemViewModel newVal = col as TextBoxItemViewModel;

                            if (col != null)
                            {
                                newVal.TextValue = bezDPH.TextValue;
                                newVal.PageFileNameWithoutExtension = bezDPH.PageFileNameWithoutExtension;
                                newVal.Zone = bezDPH.Zone;
                            }
                        }
                        if (col.FieldName == "VATRateCol")
                        {
                            TextBoxItemViewModel newVal = col as TextBoxItemViewModel;

                            if (col != null)
                            {
                                newVal.TextValue = dphPer.TextValue;
                                newVal.PageFileNameWithoutExtension = dphPer.PageFileNameWithoutExtension;
                                newVal.Zone = dphPer.Zone;
                            }
                        }
                        if (col.FieldName == "VAT")
                        {
                            TextBoxItemViewModel newVal = col as TextBoxItemViewModel;

                            if (col != null)
                            {
                                newVal.TextValue = dphVal.TextValue;
                                newVal.PageFileNameWithoutExtension = dphVal.PageFileNameWithoutExtension;
                                newVal.Zone = dphVal.Zone;
                            }
                        }

                        if (col.FieldName == "SumWithVATCol")
                        {
                            TextBoxItemViewModel newVal = col as TextBoxItemViewModel;

                            if (col != null)
                            {
                                newVal.TextValue = amount.TextValue;
                                newVal.PageFileNameWithoutExtension = amount.PageFileNameWithoutExtension;
                                newVal.Zone = amount.Zone;
                            }
                        }
                    }
                }
            }

            if (invoiceItems.RowsCount == 0)
            {
                invoiceItems.InsertRow(0, invoiceItems.AddNewLine());
            }

            invoiceItems.UpdateTableLineWithDefaults(invoiceItems.GetLine(0));
            invoiceItems.UpdateLineAndRowIndex();
        }

        private static void UpdateDruhOsoby(ComboBoxItemViewModel comboDlznikDruhOsoby)
        {
            comboDlznikDruhOsoby.Items.Clear();

            comboDlznikDruhOsoby.Items.Add(new DataValueItem()
            {
                Id = "",
                Text = "Manuálne",
                IsSelected = true
            });

            comboDlznikDruhOsoby.Items.Add(new DataValueItem()
            {
                Id = "FO",
                Text = "Fyzická osoba",
                IsSelected = false
            });

            comboDlznikDruhOsoby.Items.Add(new DataValueItem()
            {
                Id = "PO",
                Text = "Právnická osoba",
                IsSelected = false
            });

            comboDlznikDruhOsoby.Items.Add(new DataValueItem()
            {
                Id = "ZL",
                Text = "Živnostník",
                IsSelected = false
            });
        }

        private static void TryMapRecoDataToDifferentProfile(IndexerViewModel indexer, DocumentInfo docInfo)
        {
            try
            {
                bool mapped = false;

                // validate mapping OCR data
                foreach (var item in indexer.ControlItems)
                {
                    if (item.RecognizedValue != null)
                    {
                        mapped = true;
                        break;
                    }
                }

                if (!mapped)
                {
                    // try next mapping
                    if (currentConfiguration != null)
                    {
                        string templatesPath = currentConfiguration.GetAbsoluteTemplatesPath();
                        string ocrConfigurationFilePath = Path.Combine(templatesPath, currentConfiguration.FormRecognitionConfiguraionFileName).ToLower();

                        DocumentsConfiguration documentsDefinition = ObjectSerializer.ObjectSerializer.Load<DocumentsConfiguration>(ocrConfigurationFilePath);

                        foreach (var docDef in documentsDefinition.Documents)
                        {
                            if (docDef != null && !string.IsNullOrEmpty(docDef.Tag1) && docDef.Tag1.ToLower() == indexer.Name.ToLower())
                            {
                                string recoResultDataFilePath = OCRObject.GetRecoResultDataFilePath(docInfo);
                                List<OCRObject> ocrObjects = OCRObject.LoadResultDataForDocument(recoResultDataFilePath);

                                if (ocrObjects != null && ocrObjects.Count > 0 && ocrObjects[0].ResultData != null)
                                {
                                    docDef.FirstRecognitionTemplateFileName = ocrObjects[0].ResultData.TemplateName;
                                    if (docDef.RecognitionTemplateFileNamesForNextPages != null)
                                    {
                                        docDef.RecognitionTemplateFileNamesForNextPages.Clear();
                                        docDef.RecognitionTemplateFileNamesForNextPages.Add(docDef.FirstRecognitionTemplateFileName);
                                    }

                                    foreach (var mapping in docDef.FieldsMapping)
                                    {
                                        mapping.TemplateName = ocrObjects[0].ResultData.TemplateName;
                                    }

                                    DocumentObject.MapFieldsToProfile(indexer, docDef, ocrObjects, docInfo, currentConfiguration, false);

                                    break;
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MainProperties.FormatMessageTextToLog(ex.ToString(), true, true, null, MainProperties.MainPropertiesGlobal.LogDirectory, Environment.UserName, false);
            }
        }

        private void DlznikCombo_SelectionChanged(object sender, EventArgs e)
        {
            if (lastIndexer != null)
            {
                ComboBoxItemViewModel comboDlznik = lastIndexer["MappedDlznik", null] as ComboBoxItemViewModel;

                DateTimeItemViewModel datumnarodeniaItem = lastIndexer["DlznikDatumNarodenia", null] as DateTimeItemViewModel;

                if (comboDlznik != null && datumnarodeniaItem != null)
                {
                    SetDatumNarodenia(lastIndexer, comboDlznik, datumnarodeniaItem);
                }

                ComboBoxItemViewModel comboDlznikDruhOsoby = lastIndexer["Fopo", null] as ComboBoxItemViewModel;

                if (comboDlznik == null || comboDlznikDruhOsoby == null || comboDlznik.Hidden || comboDlznikDruhOsoby.Hidden)
                {
                    // pravdepodobne faktura
                    LineItemViewModel invoiceItems = lastIndexer["InvoiceLineItems", string.Empty] as LineItemViewModel;

                    if (invoiceItems != null)
                    {
                        int rowsCount = invoiceItems.RowsCount;

                        for (int i = 0; i < rowsCount; i++)
                        {
                            var line = invoiceItems.GetLine(i);

                            foreach (var item in line)
                            {
                                ComboBoxItemViewModel comboBox = item as ComboBoxItemViewModel;
                                if (comboBox != null && comboBox.Items == sender)
                                {
                                    foreach (var col in line)
                                    {
                                        if (col.FieldName == "MappedDlznikCol")
                                        {
                                            comboDlznik = col as ComboBoxItemViewModel;
                                        }
                                        if (col.FieldName == "DlznikDruhCol")
                                        {
                                            comboDlznikDruhOsoby = col as ComboBoxItemViewModel;
                                        }

                                        if (col.FieldName == "DlznikDatumNarodeniaCol")
                                        {
                                            datumnarodeniaItem = col as DateTimeItemViewModel;
                                        }
                                    }

                                    break;
                                }
                            }
                        }
                    }
                }

                if (comboDlznik != null && datumnarodeniaItem != null)
                {
                    SetDatumNarodenia(lastIndexer, comboDlznik, datumnarodeniaItem);
                }

                bool found = false;

                if (comboDlznikDruhOsoby != null &&
                    comboDlznik != null &&
                    comboDlznik.Items.SelectedItem != null &&
                    !string.IsNullOrEmpty(comboDlznik.Items.SelectedItem.Id))
                {
                    string povinnyID = comboDlznik.Items.SelectedItem.Id;

                    DataRow povinny = BatchPlugin.GetPovinnyByID(povinnyID);

                    if (povinny != null)
                    {
                        string povinnyDruhOsoby = povinny["fopo"].ToUpper();

                        foreach (var druh in comboDlznikDruhOsoby.Items)
                        {
                            if (string.IsNullOrEmpty(druh.Id))
                            {
                                continue;
                            }

                            if (druh.Id == povinnyDruhOsoby)
                            {
                                comboDlznikDruhOsoby.Items.CanSendChangeSelectionEvent = false;
                                comboDlznikDruhOsoby.Items.ClearSelectedItems();
                                comboDlznikDruhOsoby.Items.CanSendChangeSelectionEvent = true;

                                druh.IsSelected = true;

                                found = true;

                                break;
                            }
                        }
                    }
                }

                if (!found && comboDlznikDruhOsoby != null)
                {
                    comboDlznikDruhOsoby.Items.CanSendChangeSelectionEvent = false;
                    comboDlznikDruhOsoby.Items.ClearSelectedItems();
                    comboDlznikDruhOsoby.Items.CanSendChangeSelectionEvent = true;

                    if (comboDlznikDruhOsoby.Items.Count > 0)
                    {
                        comboDlznikDruhOsoby.Items[0].IsSelected = true;
                    }
                }
            }
        }

        private void SearchDodavatel(IndexerViewModel indexer, TextBoxItemViewModel menoDodavatelaItem, DataRow poleVECData)
        {
            if (indexer.Name != "Invoices" && indexer.Name != "Refundacie" && indexer.Name != "RefundacieSP")
            {
                return;
            }

            string whereDodavatelSkupinaIDText = null;

            if (indexer.Name == "Invoices")
            {
                whereDodavatelSkupinaIDText = "(ni_partner_skupina_id = 70 OR ni_partner_skupina_id = 69 OR ni_partner_skupina_id = 4)";
            }
            else
            {
                if (indexer.Name == "Refundacie" || indexer.Name == "RefundacieSP")
                {
                    whereDodavatelSkupinaIDText = "(ni_partner_skupina_id = 70 OR ni_partner_skupina_id = 69)";
                }
                else
                {
                    whereDodavatelSkupinaIDText = "(ni_partner_skupina_id = 69)";
                }
            }

            TextBoxItemViewModel ibanItem = indexer["IBAN", null] as TextBoxItemViewModel;
            TextBoxItemViewModel icoItem = indexer["ICODodavatel", null] as TextBoxItemViewModel;
            TextBoxItemViewModel dicItem = indexer["DICDodavatel", null] as TextBoxItemViewModel;
            TextBoxItemViewModel icdphItem = indexer["ICDPHDodavatel", null] as TextBoxItemViewModel;

            if (poleVECData != null && !string.IsNullOrEmpty(poleVECData["ICO"]) && icoItem != null)
            {
                icoItem.TextValue = poleVECData["ICO"];
            }

            TextBoxItemViewModel searchValueItem = null;
            string searchValueType = string.Empty;

            string menoDodavatela = menoDodavatelaItem.TextValue;

            List<DataRow> dodavatel = new List<DataRow>();

            if (!string.IsNullOrEmpty(ibanItem.TextValue))
            {
                string iban = ibanItem.TextValue.ToUpper();

                string partnerID = BatchPlugin.GetPartnerIdByIBAN(iban);

                if (!string.IsNullOrEmpty(partnerID))
                {
                    dodavatel = BatchPlugin.ReadStringTable(
                        "cis_dodavatelia", "nl_partner_id", 50, new List<string>() { "nl_partner_id", "s_partner_nazov", "typ_partnera", "s_ico", "s_ic_dph", "s_dic_2004", "s_kod_banky", "s_bankovy_ucet", "s_iban", "ni_partner_skupina_id" }, "nl_partner_id = " + partnerID);

                    if (dodavatel.Count > 0)
                    {
                        searchValueItem = ibanItem;
                        searchValueType = "IBAN";
                    }
                }
            }

            if (!string.IsNullOrEmpty(icoItem.TextValue) && dodavatel != null && dodavatel.Count <= 0)
            {
                string ico = icoItem.TextValue;

                dodavatel = BatchPlugin.ReadStringTable("cis_dodavatelia", "nl_partner_id", 50, new List<string>() { "nl_partner_id", "s_partner_nazov", "typ_partnera", "s_ico", "s_ic_dph", "s_dic_2004", "s_kod_banky", "s_bankovy_ucet", "s_iban", "ni_partner_skupina_id" }, string.Format("s_ico like '%{0}' AND {1}", ico, whereDodavatelSkupinaIDText));

                if (dodavatel.Count > 0)
                {
                    searchValueItem = icoItem;
                    searchValueType = "ICO";
                }
            }

            if (!string.IsNullOrEmpty(icdphItem.TextValue) && dodavatel != null && dodavatel.Count <= 0)
            {
                string icdph = icdphItem.TextValue;

                dodavatel = BatchPlugin.ReadStringTable("cis_dodavatelia", "nl_partner_id", 50, new List<string>() { "nl_partner_id", "s_partner_nazov", "typ_partnera", "s_ico", "s_ic_dph", "s_dic_2004", "s_kod_banky", "s_bankovy_ucet", "s_iban", "ni_partner_skupina_id" }, string.Format("s_ic_dph like '%{0}' AND {1}", icdph, whereDodavatelSkupinaIDText));

                if (dodavatel.Count > 0)
                {
                    searchValueItem = icdphItem;
                    searchValueType = "ICDPH";
                }
            }

            if (!string.IsNullOrEmpty(dicItem.TextValue) && dodavatel != null && dodavatel.Count <= 0)
            {
                string dic = dicItem.TextValue;

                dodavatel = BatchPlugin.ReadStringTable("cis_dodavatelia", "nl_partner_id", 50, new List<string>() { "nl_partner_id", "s_partner_nazov", "typ_partnera", "s_ico", "s_ic_dph", "s_dic_2004", "s_kod_banky", "s_bankovy_ucet", "s_iban", "ni_partner_skupina_id" }, string.Format("s_dic_2004 like '%{0}' AND {1}", dic, whereDodavatelSkupinaIDText));

                if (dodavatel.Count > 0)
                {
                    searchValueItem = dicItem;
                    searchValueType = "DIC";
                }
            }

            SetDodavatel(indexer, menoDodavatelaItem, menoDodavatela, dodavatel, false, searchValueItem, searchValueType);
        }

        private void CreateAndSetDovodZastavenia(IndexerViewModel indexer)
        {
            if (indexer["DovodZastaveniaLkp", null] != null)
            {
                return;
            }

            TextBoxItemViewModel dovodZastaveniaTxt = indexer["DovodZastavenia", string.Empty] as TextBoxItemViewModel;

            if (dovodZastaveniaTxt == null)
            {
                return;
            }

            if (ExekucieBatchPlugin.ConfigurationDataStatic.LookupDBServerAndPortName == null || !ExekucieBatchPlugin.ConfigurationDataStatic.LookupDBServerAndPortNameValidated)
            {
                return;
            }

            HierarchicalComboBoxItemViewModel dovodZastavenieLkp = new HierarchicalComboBoxItemViewModel()
            {
                FieldName = "DovodZastaveniaLkp",
                Label = "Dôvod zastavenia exekúcie",
                Required = true
            };

            dovodZastavenieLkp.TreeViewItems.MultipleSelection = false;

            HierarchicalItem newDovodZastaveniaEmpty = new HierarchicalItem()
            {
                ID = string.Empty,
                DisplayValue = "---",
                IsSelected = false,
                CodeForFindByBarcode = string.Empty
            };

            dovodZastavenieLkp.TreeViewItems.Childs.Add(newDovodZastaveniaEmpty);

            indexer.ControlItems.Insert(indexer.ControlItems.IndexOf(dovodZastaveniaTxt), dovodZastavenieLkp);

            bool dovodWasSet = false;

            {
                string dovodZastaveniaText = (dovodZastavenia != null) ? dovodZastaveniaTxt.TextValue : string.Empty;
                Rectangle zone = (dovodZastavenia != null) ? dovodZastaveniaTxt.Zone : Rectangle.Empty;
                string dovodZastaveniaID = string.Empty;

                foreach (var dovZasKey in dovodZastaveniaFxMapping.Keys)
                {
                    List<string> phrases = dovodZastaveniaFxMapping[dovZasKey];

                    foreach (var phrase in phrases)
                    {
                        if (dovodZastaveniaText == phrase)
                        {
                            dovodZastaveniaID = dovZasKey;
                            break;
                        }
                    }
                }

                foreach (var dovodZas in dovodZastavenia)
                {
                    HierarchicalItem itm = new HierarchicalItem()
                    {
                        ID = dovodZas.ID,
                        DisplayValue = string.Format("{0}", dovodZas["dovod_zastavenia_exe"]),
                        CodeForFindByBarcode = string.Empty,
                        IsSelected = dovodZastaveniaID == dovodZas.ID,
                        IsSelectable = true
                    };

                    if (dovodZastaveniaID == dovodZas.ID)
                    {
                        dovodWasSet = true;
                    }

                    if (dovodZastaveniaID == dovodZas.ID)
                    {
                        dovodZastavenieLkp.Zone = zone;
                        dovodZastavenieLkp.PageFileNameWithoutExtension = dovodZastaveniaTxt.PageFileNameWithoutExtension;
                    }

                    dovodZastavenieLkp.TreeViewItems.Childs.Add(itm);
                }

                dovodZastavenieLkp.TreeViewItems = dovodZastavenieLkp.TreeViewItems;
            }

            if (!dovodWasSet)
            {
                newDovodZastaveniaEmpty.IsSelected = true;
            }
        }

        private bool CreateAndSetDocumentTypeItem(IndexerViewModel indexer, DocumentInfo docInfo, DataRow poleVecData, List<DataRow> docSubTypes)
        {
            DataRow poleVECDocType = null;


            if (poleVecData != null && !string.IsNullOrEmpty(poleVecData["TYPFORM"]))
            {
                int typDokladuPoleVEC = 0;

                if (int.TryParse(poleVecData["TYPFORM"], out typDokladuPoleVEC))
                {
                    foreach (var docTypeRow in docSubTypes)
                    {
                        if (docTypeRow.ID == typDokladuPoleVEC.ToString())
                        {
                            poleVECDocType = docTypeRow;
                            break;
                        }
                    }
                }
            }

            bool docTypeValidated = false;

            if (indexer["DocumentType", null] != null)
            {
                return true;
            }

            if (ExekucieBatchPlugin.ConfigurationDataStatic.LookupDBServerAndPortName == null || !ExekucieBatchPlugin.ConfigurationDataStatic.LookupDBServerAndPortNameValidated)
            {
                return true;
            }

            HierarchicalComboBoxItemViewModel docType = new HierarchicalComboBoxItemViewModel()
            {
                FieldName = "DocumentType",
                Label = "Typ dokumentu",
                Required = true
            };

            docType.TreeViewItems.MultipleSelection = false;

            HierarchicalItem emptyDoc1 = new HierarchicalItem()
            {
                ID = string.Empty,
                DisplayValue = "---",
                IsSelected = false,
                CodeForFindByBarcode = string.Empty
            };

            docType.TreeViewItems.Childs.Add(emptyDoc1);

            ParentItemViewModel documentType = indexer["TypDokumentuID", string.Empty];

            indexer.ControlItems.Insert(indexer.ControlItems.IndexOf(documentType), docType);

            HierarchicalComboBoxItemViewModel docType2 = new HierarchicalComboBoxItemViewModel()
            {
                FieldName = "DocumentType2",
                Label = "Typ dokumentu 2 (Iba pre uznesenie)",
                Required = false
            };

            docType2.TreeViewItems.MultipleSelection = false;

            HierarchicalItem emptyDoc2 = new HierarchicalItem()
            {
                ID = string.Empty,
                DisplayValue = "---",
                IsSelected = false,
                CodeForFindByBarcode = string.Empty
            };

            docType2.TreeViewItems.Childs.Add(emptyDoc2);

            indexer.ControlItems.Insert(indexer.ControlItems.IndexOf(docType) + 1, docType2);

            HierarchicalComboBoxItemViewModel docType3 = new HierarchicalComboBoxItemViewModel()
            {
                FieldName = "DocumentType3",
                Label = "Typ dokumentu 3 (Iba pre uznesenie)",
                Required = false
            };

            docType3.TreeViewItems.MultipleSelection = false;

            HierarchicalItem emptyDoc3 = new HierarchicalItem()
            {
                ID = string.Empty,
                DisplayValue = "---",
                IsSelected = false,
                CodeForFindByBarcode = string.Empty
            };

            docType3.TreeViewItems.Childs.Add(emptyDoc3);

            indexer.ControlItems.Insert(indexer.ControlItems.IndexOf(docType2) + 1, docType3);

            TextBoxItemViewModel docTypeSearch = indexer["TypDokumentuID", null] as TextBoxItemViewModel;
            TextBoxItemViewModel subDocTypeSearch = indexer["TypDokumentuSubID", null] as TextBoxItemViewModel;

            ResultItem recoDocType = null;
            ResultItem recoDocSubType = null;

            string recoPath = OCRObject.GetRecoResultDataFilePath(docInfo);

            if (File.Exists(recoPath))
            {
                List<OCRObject> ocrObjectsForDoc = null;

                ocrObjectsForDoc = OCRObject.LoadResultDataForDocument(recoPath);

                if (ocrObjectsForDoc != null && ocrObjectsForDoc.Count > 0 && docInfo.Pages != null && docInfo.Pages.Count > 0)
                {

                    try
                    {
                        PageInfo pageInfo = docInfo.Pages[0];

                        if (pageInfo != null &&
                            pageInfo.ExtendedNode != null &&
                            pageInfo.ExtendedNode.Attributes["ProcessingObjectID"] != null)
                        {
                            string pageId = pageInfo.ExtendedNode.Attributes["ProcessingObjectID"].Value;

                            foreach (var ocrObject in ocrObjectsForDoc)
                            {
                                if (ocrObject != null && ocrObject.ObjectID == pageId && ocrObject.ResultData != null)
                                {
                                    if (ocrObject.ResultData[docTypeSearch.RecognizedValue.Name] != null)
                                    {
                                        recoDocType = ocrObject.ResultData[docTypeSearch.RecognizedValue.Name];
                                    }
                                    else
                                    {
                                        recoDocType = docTypeSearch.RecognizedValue;
                                    }

                                    if (ocrObject.ResultData[subDocTypeSearch.RecognizedValue.Name] != null)
                                    {
                                        recoDocSubType = ocrObject.ResultData[subDocTypeSearch.RecognizedValue.Name];
                                    }
                                    else
                                    {
                                        recoDocSubType = subDocTypeSearch.RecognizedValue;
                                    }
                                }
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        MainProperties.FormatMessageTextToLog(ex.ToString(), true, true, null, MainProperties.MainPropertiesGlobal.LogDirectory, Environment.UserName, false);
                    }
                }
            }

            {
                string docTypeText = (recoDocType != null) ? recoDocType.TextValue : string.Empty;
                Rectangle zone = (recoDocType != null) ? recoDocType.Zone : Rectangle.Empty;
                List<string> docSubTypeTexts = new List<string>();
                List<Rectangle> docSubTypeZones = new List<Rectangle>();
                List<Tuple<string, string>> subTypeIDs = new List<Tuple<string, string>>();
                List<Tuple<string, string>> validatedTypeIDs = new List<Tuple<string, string>>();
                List<Rectangle> validatedDocSubTypeZones = new List<Rectangle>();

                //List<Rectangle> docSubTypeZonesFound = new List<Rectangle>();

                if (recoDocSubType != null)
                {
                    if (!string.IsNullOrEmpty(recoDocSubType.TextValue))
                    {
                        docSubTypeTexts.Add(recoDocSubType.TextValue);
                        docSubTypeZones.Add(recoDocSubType.Zone);
                    }

                    if (recoDocSubType.Alternatives != null && recoDocSubType.Alternatives.Count > 0)
                    {
                        foreach (var alt in recoDocSubType.Alternatives)
                        {
                            if (alt.Value != null && alt.Value.ToString().Length > 0)
                            {
                                docSubTypeTexts.Add(alt.Value.ToString());
                                docSubTypeZones.Add(alt.Zone);
                            }
                        }
                    }
                }

                if (!File.Exists(recoPath))
                {
                    if (docTypeSearch != null && !string.IsNullOrEmpty(docTypeSearch.TextValue))
                    {
                        docTypeText = (docTypeSearch != null) ? docTypeSearch.TextValue : string.Empty;
                        zone = (docTypeSearch != null) ? docTypeSearch.Zone : Rectangle.Empty;
                    }

                    if (subDocTypeSearch != null)
                    {
                        if (!string.IsNullOrEmpty(subDocTypeSearch.TextValue))
                        {
                            docSubTypeTexts.Add(subDocTypeSearch.TextValue);
                            docSubTypeZones.Add(subDocTypeSearch.Zone);
                        }
                    }
                }

                List<string> docTypeID = new List<string>();

                if (!string.IsNullOrEmpty(docTypeText))
                {
                    List<string> docIDs = SearchByTextInDB<string>(docTypeMapping, docTypeText);

                    if (docIDs != null && docIDs.Count > 0)
                    {
                        foreach (var docID in docIDs)
                        {
                            if (!string.IsNullOrEmpty(docID) && !docTypeID.Contains(docID))
                            {
                                docTypeID.Add(docID);
                            }
                        }
                    }

                    if (recoDocType != null && recoDocType.Alternatives != null)
                    {
                        foreach (var alt in recoDocType.Alternatives)
                        {

                            if (alt.Value != null && !string.IsNullOrEmpty(alt.Value.ToString()))
                            {
                                List<string> tempIds = SearchByTextInDB<string>(docTypeMapping, alt.Value.ToString());

                                if (tempIds != null && tempIds.Count > 0)
                                {
                                    foreach (var docID in tempIds)
                                    {
                                        if (!string.IsNullOrEmpty(docID) && !docTypeID.Contains(docID))
                                        {
                                            docTypeID.Add(docID);
                                        }
                                    }
                                }
                            }
                        }
                    }
                }

                if (docSubTypeTexts != null && docSubTypeTexts.Count > 0)
                {
                    for (int i = 0; i < docSubTypeTexts.Count; i++)
                    {
                        var txt = docSubTypeTexts[i];

                        List<Tuple<string, string>> newDocIDs = SearchByTextInDB<Tuple<string, string>>(subDocTypeMapping, txt);

                        if (newDocIDs == null || newDocIDs.Count == 0)
                        {
                            continue;
                        }

                        Tuple<string, string> newDocID = null;

                        foreach (var newDocIDTemp in newDocIDs)
                        {


                            foreach (var subID in subTypeIDs)
                            {
                                if (CompareDocumentID(subID, newDocIDTemp))
                                {
                                    newDocID = newDocIDTemp;
                                    break;
                                }
                            }

                            if (newDocID == null)
                            {
                                subTypeIDs.Add(newDocIDTemp);
                                docSubTypeZones.Add(docSubTypeZones[i]);

                                if (docTypeID.Contains(newDocIDTemp.Item1))
                                {
                                    validatedDocSubTypeZones.Add(docSubTypeZones[i]);
                                    validatedTypeIDs.Add(newDocIDTemp);
                                }
                            }
                        }
                    }
                }

                if (poleVECDocType != null && !string.IsNullOrEmpty(poleVECDocType.ID))
                {
                    if (validatedTypeIDs.Count > 0)
                    {
                        bool found = false;

                        for (int i = validatedTypeIDs.Count - 1; i >= 0; i--)
                        {
                            if (validatedTypeIDs[i].Item2 == poleVECDocType.ID)
                            {
                                Rectangle zoneT = validatedDocSubTypeZones[i];
                                Tuple<string, string> newDocID = validatedTypeIDs[i];
                                validatedTypeIDs.RemoveAt(i);
                                validatedDocSubTypeZones.RemoveAt(i);
                                validatedTypeIDs.Insert(0, newDocID);
                                validatedDocSubTypeZones.Insert(0, zoneT);
                                found = true;
                                break;
                            }
                        }

                        if (!found)
                        {
                            validatedTypeIDs.Insert(0, new Tuple<string, string>(poleVECDocType["id_hlavny_dokument"], poleVECDocType.ID));
                            validatedDocSubTypeZones.Insert(0, Rectangle.Empty);
                        }
                    }
                    else
                    {
                        validatedTypeIDs.Insert(0, new Tuple<string, string>(poleVECDocType["id_hlavny_dokument"], poleVECDocType.ID));
                        validatedDocSubTypeZones.Insert(0, Rectangle.Empty);
                    }
                }

                if (validatedTypeIDs.Count > 0)
                {
                    subTypeIDs.Clear();
                    subTypeIDs.AddRange(validatedTypeIDs);
                    docSubTypeZones.Clear();
                    docSubTypeZones.AddRange(validatedDocSubTypeZones);

                    docTypeValidated = true;
                }

                string subDocID = string.Empty;
                string docIDFound = string.Empty;

                if (subTypeIDs.Count > 0)
                {
                    List<DataRow> onlyValidDocTypes = GetSubDocumentTypes(indexer);

                    List<Tuple<string, string>> subTypeIDsTemp = new List<Tuple<string, string>>();
                    List<Rectangle> docSubTypeZonesTemp = new List<Rectangle>();

                    for (int ii = 0; ii < subTypeIDs.Count; ii++)
                    {
                        foreach (var validDoc in onlyValidDocTypes)
                        {
                            if (validDoc.ID == subTypeIDs[ii].Item2)
                            {
                                subTypeIDsTemp.Add(subTypeIDs[ii]);
                                docSubTypeZonesTemp.Add(docSubTypeZones[ii]);
                            }
                        }
                    }

                    subTypeIDs = subTypeIDsTemp;
                    docSubTypeZones = docSubTypeZonesTemp;

                    if (subTypeIDs.Count > 0)
                    {
                        subDocID = subTypeIDs[0].Item2;
                        docIDFound = subTypeIDs[0].Item1;
                        docType.Zone = docSubTypeZones[0];
                    }
                }

                UpdateDoctypControl(indexer, docType, subDocID, emptyDoc1, GetDocumentTypes(indexer), GetSubDocumentTypes(indexer));

                subDocID = string.Empty;
                int lastUsedDocType = 1;

                if (subTypeIDs.Count > lastUsedDocType && docIDFound == ExekucieBatchPlugin.ConfigurationDataStatic.IdUznesenie.ToString())
                {
                    for (int i = lastUsedDocType; i < subTypeIDs.Count; i++)
                    {
                        lastUsedDocType = i;

                        if (subTypeIDs[i].Item1 == ExekucieBatchPlugin.ConfigurationDataStatic.IdUznesenie.ToString())
                        {
                            subDocID = subTypeIDs[i].Item2;
                            docType2.Zone = docSubTypeZones[i];

                            break;
                        }
                    }
                }

                UpdateDoctypControl(indexer, docType2, subDocID, emptyDoc2, GetDocumentTypes(indexer), GetSubDocumentTypes(indexer));

                subDocID = string.Empty;

                if (subTypeIDs.Count > lastUsedDocType && docIDFound == ExekucieBatchPlugin.ConfigurationDataStatic.IdUznesenie.ToString())
                {
                    for (int i = lastUsedDocType; i < subTypeIDs.Count; i++)
                    {
                        lastUsedDocType = i;

                        if (subTypeIDs[i].Item1 == ExekucieBatchPlugin.ConfigurationDataStatic.IdUznesenie.ToString())
                        {
                            subDocID = subTypeIDs[i].Item2;
                            docType3.Zone = docSubTypeZones[i];

                            break;
                        }
                    }
                }

                UpdateDoctypControl(indexer, docType3, subDocID, emptyDoc3, GetDocumentTypes(indexer), GetSubDocumentTypes(indexer));
            }

            return docTypeValidated;
        }

        private static void UpdateDoctypControl(IndexerViewModel indexer, HierarchicalComboBoxItemViewModel docType, string docTypeIDSubID, HierarchicalItem emptyItem, List<DataRow> docTypes, List<DataRow> docSubTypes)
        {
            HierarchicalItem selectedItem = null;

            Dictionary<string, HierarchicalItem> mapping = new Dictionary<string, HierarchicalItem>();

            foreach (var docTypeRow in docTypes)
            {
                HierarchicalItem itm = new HierarchicalItem()
                {
                    ID = docTypeRow.ID,
                    DisplayValue = string.Format("{0}", docTypeRow["dokument_typ"]),
                    CodeForFindByBarcode = string.Empty,
                    IsSelected = false,
                    IsSelectable = false
                };

                docType.TreeViewItems.Childs.Add(itm);

                mapping.Add(docTypeRow.ID, itm);
            }

            foreach (var docTypeRow in docSubTypes)
            {
                if (indexer.Name != "upovedomenie" && docTypeRow.ID == "47")
                {
                    continue;
                }

                if (docTypeRow.ID == ExekucieBatchPlugin.ConfigurationDataStatic.InvoiceSubDocTypeID.ToString() &&
                    indexer.Name != "Invoices" &&
                    indexer.Name != "Refundacie" &&
                    indexer.Name != "RefundacieSP")
                {
                    continue;
                }

                //if (indexer.Name != "Refundacie" && docTypeRow.ID == ExekucieBatchPlugin.ConfigurationDataStatic.InvoiceSubDocTypeID.ToString())
                //{
                //    continue;
                //}

                //if (indexer.Name != "RefundacieSP" && docTypeRow.ID == ExekucieBatchPlugin.ConfigurationDataStatic.InvoiceSubDocTypeID.ToString())
                //{
                //    continue;
                //}

                if (mapping.ContainsKey(docTypeRow["id_hlavny_dokument"]))
                {
                    HierarchicalItem parent = mapping[docTypeRow["id_hlavny_dokument"]];

                    bool selected = (!string.IsNullOrEmpty(docTypeIDSubID) && docTypeRow.ID == docTypeIDSubID);

                    if (selectedItem != null)
                    {
                        selected = false;
                    }

                    HierarchicalItem itm = new HierarchicalItem()
                    {
                        ID = docTypeRow.ID,
                        DisplayValue = string.Format("{0}", docTypeRow["podtyp_dokumentu"]),
                        CodeForFindByBarcode = string.Empty,
                        IsSelected = selected
                    };

                    if (selected)
                    {
                        selectedItem = itm;
                    }

                    parent.Childs.Add(itm);
                }
            }

            if (selectedItem == null && emptyItem != null)
            {
                emptyItem.IsSelected = true;
            }

            docType.TreeViewItems = docType.TreeViewItems;
        }

        private List<T> SearchByTextInDB<T>(Dictionary<T, List<string>> mapping, string textToSearch)
        {
            List<T> ret = new List<T>();

            foreach (var key in mapping.Keys)
            {
                if (mapping[key].Contains(textToSearch))
                {
                    ret.Add(key);
                }
            }

            return ret;
        }

        private void CreateAndSetExekutorItem(IndexerViewModel indexer)
        {
            TextBoxItemViewModel exekutorSearch = indexer["Exekutor", null] as TextBoxItemViewModel;

            if (exekutorSearch == null)
            {
                return;
            }

            if (indexer["ExekutorLookup", null] != null)
            {
                return;
            }

            HierarchicalComboBoxItemViewModel exekutor = new HierarchicalComboBoxItemViewModel()
            {
                FieldName = "ExekutorLookup",
                Label = "Exekútor",
                Required = false
            };

            exekutor.TreeViewItems.MultipleSelection = false;

            TextBoxItemViewModel spisovaZnazkaER = indexer["SpisovaZnackaEREk", string.Empty] as TextBoxItemViewModel;

            if (spisovaZnazkaER == null)
            {
                return;
            }

            indexer.ControlItems.Insert(indexer.ControlItems.IndexOf(spisovaZnazkaER) + 1, exekutor);

            HierarchicalItem emptyItem = new HierarchicalItem()
            {
                ID = string.Empty,
                DisplayValue = "---",
                IsSelected = false,
                CodeForFindByBarcode = string.Empty
            };

            exekutor.TreeViewItems.Childs.Add(emptyItem);

            exekutor.Zone = exekutorSearch.Zone;

            //if (!string.IsNullOrEmpty(exekutorSearch.Tag1))
            //{
            //    foreach (var docTypeItm in exekutori)
            //    {
            //        if (docTypeItm.Key == exekutorSearch.Tag1)
            //        {
            //            break;
            //        }
            //    }
            //}

            HierarchicalItem selectedItem = null;

            HierarchicalItem page = null;
            int pageIndex = 0;
            int pageSizeForTree = 20;

            foreach (var exekutorRow in exekutori)
            {
                bool selected = (!string.IsNullOrEmpty(exekutorSearch.Tag1) && exekutorRow.ID == exekutorSearch.Tag1);

                if (selectedItem != null)
                {
                    selected = false;
                }

                //if (selected)
                //{
                //    HierarchicalItem refItm = exekutor.TreeViewItems;
                //    HierarchicalItem.ClearSelections(ref refItm);
                //}

                HierarchicalItem newExecutor = new HierarchicalItem()
                {
                    ID = exekutorRow.ID,
                    DisplayValue = exekutorRow["s_partner_nazov"],
                    CodeForFindByBarcode = string.Empty,
                    IsSelected = selected
                };

                if (selected)
                {
                    selectedItem = newExecutor;
                }

                if (page == null || page.Childs.Count > pageSizeForTree)
                {
                    bool canCreateNewPage = true;
                    string newPageName = exekutorRow["s_partner_nazov"];

                    if (page != null)
                    {
                        page.DisplayValue = string.Format("{0}  . . .  {1}", page.Childs[0].DisplayValue, page.Childs[page.Childs.Count - 1].DisplayValue);
                    }

                    if (canCreateNewPage)
                    {
                        pageIndex++;

                        page = new HierarchicalItem()
                        {
                            ID = Guid.NewGuid().ToString(),
                            DisplayValue = string.Empty,
                            IsSelected = false,
                            IsSelectable = false,
                            CodeForFindByBarcode = string.Empty
                        };

                        exekutor.TreeViewItems.Childs.Add(page);
                    }
                }

                page.Childs.Add(newExecutor);
            }

            if (page != null)
            {
                page.DisplayValue = string.Format("{0}  . . .  {1}", page.Childs[0].DisplayValue, page.Childs[page.Childs.Count - 1].DisplayValue);
            }

            if (selectedItem == null && emptyItem != null)
            {
                emptyItem.IsSelected = true;
            }

            exekutor.TreeViewItems = exekutor.TreeViewItems;
        }

        private void CreateAndSetSudItem(IndexerViewModel indexer)
        {
            if (indexer["SudLookup", null] != null)
            {
                return;
            }

            HierarchicalComboBoxItemViewModel sudItem = new HierarchicalComboBoxItemViewModel()
            {
                FieldName = "SudLookup",
                Label = "Súd",
                Required = false
            };

            sudItem.TreeViewItems.MultipleSelection = false;

            TextBoxItemViewModel spisovaZnazkaER = indexer["SpisovaZnackaEREk", string.Empty] as TextBoxItemViewModel;

            if (spisovaZnazkaER == null)
            {
                return;
            }

            indexer.ControlItems.Insert(indexer.ControlItems.IndexOf(spisovaZnazkaER) + 1, sudItem);

            HierarchicalItem emptyItem = new HierarchicalItem()
            {
                ID = string.Empty,
                DisplayValue = "---",
                IsSelected = false,
                CodeForFindByBarcode = string.Empty
            };

            sudItem.TreeViewItems.Childs.Add(emptyItem);

            TextBoxItemViewModel sudSearch = indexer["Sud", null] as TextBoxItemViewModel;

            sudItem.Zone = sudSearch.Zone;

            //if (!string.IsNullOrEmpty(sudSearch.Tag1))
            //{
            //    foreach (var docTypeItm in exekutori)
            //    {
            //        if (docTypeItm.ID == sudSearch.Tag1)
            //        {
            //            break;
            //        }
            //    }
            //}

            HierarchicalItem selectedItem = null;

            foreach (var sudRow in sudy)
            {
                bool selected = (!string.IsNullOrEmpty(sudSearch.Tag1) && sudRow.ID == sudSearch.Tag1);

                if (selectedItem != null)
                {
                    selected = false;
                }

                //if (selected)
                //{
                //    HierarchicalItem refItm = exUradItem.TreeViewItems;
                //    HierarchicalItem.ClearSelections(ref refItm);
                //}

                HierarchicalItem newUrad = new HierarchicalItem()
                {
                    ID = sudRow.ID,
                    DisplayValue = sudRow["SUBJ_Text"],
                    CodeForFindByBarcode = string.Empty,
                    IsSelected = selected
                };

                sudItem.TreeViewItems.Childs.Add(newUrad);

                if (selected)
                {
                    selectedItem = newUrad;
                }
            }

            if (selectedItem == null && emptyItem != null)
            {
                emptyItem.IsSelected = true;
            }

            sudItem.TreeViewItems = sudItem.TreeViewItems;
        }

        private void CreateAndSetDanovyUradItem(IndexerViewModel indexer)
        {
            if (indexer["DanovyLookup", null] != null)
            {
                return;
            }

            HierarchicalComboBoxItemViewModel danovyUradItem = new HierarchicalComboBoxItemViewModel()
            {
                FieldName = "DanovyLookup",
                Label = "Daňový úrad",
                Required = false
            };

            danovyUradItem.TreeViewItems.MultipleSelection = false;

            TextBoxItemViewModel spisovaZnazkaER = indexer["SpisovaZnackaEREk", string.Empty] as TextBoxItemViewModel;

            if (spisovaZnazkaER == null)
            {
                return;
            }

            indexer.ControlItems.Insert(indexer.ControlItems.IndexOf(spisovaZnazkaER) + 1, danovyUradItem);

            HierarchicalItem emptyItem = new HierarchicalItem()
            {
                ID = string.Empty,
                DisplayValue = "---",
                IsSelected = false,
                CodeForFindByBarcode = string.Empty
            };

            danovyUradItem.TreeViewItems.Childs.Add(emptyItem);

            TextBoxItemViewModel danovyUradSearch = indexer["DanovyUrad", null] as TextBoxItemViewModel;

            danovyUradItem.Zone = danovyUradSearch.Zone;

            HierarchicalItem selectedItem = null;

            foreach (var danovyUradRow in danoveUrady)
            {
                bool selected = (!string.IsNullOrEmpty(danovyUradSearch.Tag1) && danovyUradRow.ID == danovyUradSearch.Tag1);

                if (selectedItem != null)
                {
                    selected = false;
                }

                HierarchicalItem newUrad = new HierarchicalItem()
                {
                    ID = danovyUradRow.ID,
                    DisplayValue = danovyUradRow["s_partner_nazov"],
                    CodeForFindByBarcode = string.Empty,
                    IsSelected = selected
                };

                danovyUradItem.TreeViewItems.Childs.Add(newUrad);

                if (selected)
                {
                    selectedItem = newUrad;
                }
            }

            if (selectedItem == null && emptyItem != null)
            {
                emptyItem.IsSelected = true;
            }

            danovyUradItem.TreeViewItems = danovyUradItem.TreeViewItems;
        }

        private void CreateAndSetExekutorskyUradItem(IndexerViewModel indexer)
        {
            if (indexer["ExUradLookup", null] != null)
            {
                return;
            }

            HierarchicalComboBoxItemViewModel exUradItem = new HierarchicalComboBoxItemViewModel()
            {
                FieldName = "ExUradLookup",
                Label = "Exekútorský úrad",
                Required = false
            };

            exUradItem.TreeViewItems.MultipleSelection = false;

            TextBoxItemViewModel spisovaZnazkaER = indexer["SpisovaZnackaEREk", string.Empty] as TextBoxItemViewModel;

            if (spisovaZnazkaER == null)
            {
                return;
            }

            indexer.ControlItems.Insert(indexer.ControlItems.IndexOf(spisovaZnazkaER) + 1, exUradItem);

            HierarchicalItem emptyItem = new HierarchicalItem()
            {
                ID = string.Empty,
                DisplayValue = "---",
                IsSelected = false,
                CodeForFindByBarcode = string.Empty
            };

            exUradItem.TreeViewItems.Childs.Add(emptyItem);

            TextBoxItemViewModel exUradSearch = indexer["ExekutorksyUrad", null] as TextBoxItemViewModel;

            if (exUradSearch == null)
            {
                return;
            }

            exUradItem.Zone = exUradSearch.Zone;

            //if (!string.IsNullOrEmpty(exUradSearch.Tag1))
            //{
            //    foreach (var docTypeItm in exekutori)
            //    {
            //        if (docTypeItm.ID == exUradSearch.Tag1)
            //        {
            //            break;
            //        }
            //    }
            //}

            HierarchicalItem selectedItem = null;

            foreach (var exUradRow in exekutorskeUrady)
            {
                bool selected = (!string.IsNullOrEmpty(exUradSearch.Tag1) && exUradRow.ID == exUradSearch.Tag1);

                if (selectedItem != null)
                {
                    selected = false;
                }

                //if (selected)
                //{
                //    HierarchicalItem refItm = exUradItem.TreeViewItems;
                //    HierarchicalItem.ClearSelections(ref refItm);
                //}

                HierarchicalItem newUrad = new HierarchicalItem()
                {
                    ID = exUradRow.ID,
                    DisplayValue = exUradRow["SUBJ_Text"],
                    CodeForFindByBarcode = string.Empty,
                    IsSelected = selected
                };

                exUradItem.TreeViewItems.Childs.Add(newUrad);

                if (selected)
                {
                    selectedItem = newUrad;
                }
            }

            if (selectedItem == null && emptyItem != null)
            {
                emptyItem.IsSelected = true;
            }

            exUradItem.TreeViewItems = exUradItem.TreeViewItems;
        }

        private void TransformDlznikTable(IndexerViewModel indexer)
        {
            LineItemViewModel searchLine = indexer["TableDlznikSearch", string.Empty] as LineItemViewModel;

            if (searchLine != null)
            {
                ButtonItemViewModel searchBtn = searchLine[0, "SearchButtonDlznik"] as ButtonItemViewModel;

                if (searchBtn == null)
                {
                    searchBtn = new ButtonItemViewModel()
                    {
                        ButtonImageDataBase64String = "iVBORw0KGgoAAAANSUhEUgAAABAAAAAQCAYAAAAf8/9hAAAAGXRFWHRTb2Z0d2FyZQBBZG9iZSBJbWFnZVJlYWR5ccllPAAAAOdJREFUeNqcUzEKwkAQzIlWdjaW6kPSaGGeYGnyA19gfuAPkpR5QlJY5SGChWChnYUinHM4wrFqXAwMS3ays3NzxFhrgyzLbND+jIBjkiRXSZiXAEjzadITnwAHfHfz+U6ge3rADhhKQiWArXeK7OFo7HNdjYDIyDkxagGZjQxcm8FXwVYHs/S8RFkAc6AGym06KFQOOJwDG6DPmrOvcuA2R9hY873GcIS6AgpNBs52I3oN+6oQ3eZQ9EL2VUcogYq2Gw5XQKxywLRjnvnCGjPY95/p132LG7JY8OSdwD+Yrk/W1YcAAwBWXoEIZ+t7jgAAAABJRU5ErkJggg==",
                        FieldName = "SearchButtonDlznik",
                        ButtonLabel = "a",
                        Label = " "
                    };

                    searchLine.Columns.Add(searchBtn);
                    searchLine.InitializeTableItems();

                    searchBtn = searchLine[0, "SearchButtonDlznik"] as ButtonItemViewModel;
                }

                if (searchBtn != null)
                {
                    if (lastMappedSearchBtn == searchBtn && searchBtn != null)
                    {
                        searchBtn.ButtonPressed -= SearchDlznikBtn_ButtonPressed;
                    }
                    else
                    {
                        if (lastMappedSearchBtn != null)
                        {
                            lastMappedSearchBtn.ButtonPressed -= SearchDlznikBtn_ButtonPressed;
                            lastMappedSearchBtn = null;
                        }
                    }

                    searchBtn.ButtonPressed += SearchDlznikBtn_ButtonPressed;

                    lastMappedSearchBtn = searchBtn;
                }

                ComboBoxItemViewModel searchBy = searchLine[0, "SearchByDlznik"] as ComboBoxItemViewModel;

                if (searchBy != null && searchBy.Items.SelectedItem == null || string.IsNullOrEmpty(searchBy.Items.SelectedItem.Id))
                {

                    bool missingEX = true;

                    foreach (var item in searchBy.Items)
                    {
                        if (item.Id == "EX")
                        {
                            missingEX = false;
                        }

                        if (item.Id == "Name")
                        {
                            searchBy.Items.CanSendChangeSelectionEvent = false;
                            try
                            {
                                searchBy.Items.ClearSelectedItems();
                            }
                            finally
                            {
                                searchBy.Items.CanSendChangeSelectionEvent = true;
                            }

                            item.IsSelected = true;

                            break;
                        }
                    }

                    if (missingEX)
                    {
                        searchBy.Items.Add(new DataValueItem() { Id = "EX", Text = "Podľa EX" });
                    }
                }

                if (searchBy != null)
                {
                    if (lastMappedSearchBy == searchBy && searchBy != null)
                    {
                        searchBy.Items.SelectionChanged -= SearchBy_SelectionChanged;
                    }
                    else
                    {
                        if (lastMappedSearchBy != null)
                        {
                            lastMappedSearchBy.Items.SelectionChanged -= SearchBy_SelectionChanged;
                            lastMappedSearchBy = null;
                        }
                    }

                    searchBy.Items.SelectionChanged += SearchBy_SelectionChanged;

                    lastMappedSearchBy = searchBy;
                }
            }
        }

        private void TransformDodavatelTable(IndexerViewModel indexer)
        {
            LineItemViewModel searchLine = indexer["TableDodavatelSearch", string.Empty] as LineItemViewModel;

            if (searchLine != null)
            {
                ButtonItemViewModel searchBtn = searchLine[0, "SearchButtonDodavatel"] as ButtonItemViewModel;

                if (searchBtn == null)
                {
                    searchBtn = new ButtonItemViewModel()
                    {
                        ButtonImageDataBase64String = "iVBORw0KGgoAAAANSUhEUgAAABAAAAAQCAYAAAAf8/9hAAAAGXRFWHRTb2Z0d2FyZQBBZG9iZSBJbWFnZVJlYWR5ccllPAAAAOdJREFUeNqcUzEKwkAQzIlWdjaW6kPSaGGeYGnyA19gfuAPkpR5QlJY5SGChWChnYUinHM4wrFqXAwMS3ays3NzxFhrgyzLbND+jIBjkiRXSZiXAEjzadITnwAHfHfz+U6ge3rADhhKQiWArXeK7OFo7HNdjYDIyDkxagGZjQxcm8FXwVYHs/S8RFkAc6AGym06KFQOOJwDG6DPmrOvcuA2R9hY873GcIS6AgpNBs52I3oN+6oQ3eZQ9EL2VUcogYq2Gw5XQKxywLRjnvnCGjPY95/p132LG7JY8OSdwD+Yrk/W1YcAAwBWXoEIZ+t7jgAAAABJRU5ErkJggg==",
                        FieldName = "SearchButtonDodavatel",
                        ButtonLabel = "a",
                        Label = " "
                    };

                    searchLine.Columns.Add(searchBtn);
                    searchLine.InitializeTableItems();

                    searchBtn = searchLine[0, "SearchButtonDodavatel"] as ButtonItemViewModel;
                }

                if (searchBtn != null)
                {
                    if (lastMappedSearchBtn == searchBtn && searchBtn != null)
                    {
                        searchBtn.ButtonPressed -= SearchDodavatelBtn_ButtonPressed;
                    }
                    else
                    {
                        if (lastMappedSearchBtn != null)
                        {
                            lastMappedSearchBtn.ButtonPressed -= SearchDodavatelBtn_ButtonPressed;
                            lastMappedSearchBtn = null;
                        }
                    }

                    searchBtn.ButtonPressed += SearchDodavatelBtn_ButtonPressed;

                    lastMappedSearchBtn = searchBtn;
                }

                ComboBoxItemViewModel searchBy = searchLine[0, "SearchByDodavatel"] as ComboBoxItemViewModel;

                if (searchBy != null && searchBy.Items.SelectedItem == null || string.IsNullOrEmpty(searchBy.Items.SelectedItem.Id))
                {
                    foreach (var item in searchBy.Items)
                    {
                        if (item.Id == "Name")
                        {
                            searchBy.Items.CanSendChangeSelectionEvent = false;
                            try
                            {
                                searchBy.Items.ClearSelectedItems();
                            }
                            finally
                            {
                                searchBy.Items.CanSendChangeSelectionEvent = true;
                            }

                            item.IsSelected = true;

                            break;
                        }
                    }
                }
            }
        }

        private void SearchDodavatelBtn_ButtonPressed(object sender, EventArgs e)
        {
            TextBoxItemViewModel menoDodavatelaItem = lastIndexer["Exekutor", null] as TextBoxItemViewModel;

            string menoDodavatela = menoDodavatelaItem.TextValue;

            List<DataRow> dodavatel = new List<DataRow>();

            LineItemViewModel searchLine = lastIndexer["TableDodavatelSearch", string.Empty] as LineItemViewModel;

            if (searchLine == null)
            {
                return;
            }

            TextBoxItemViewModel textBox = searchLine.Cells[1] as TextBoxItemViewModel;
            ComboBoxItemViewModel comboBox = searchLine.Cells[0] as ComboBoxItemViewModel;

            if (textBox == null && comboBox == null)
            {
                return;
            }

            if (!string.IsNullOrEmpty(textBox.TextValue) && (dodavatel == null || dodavatel.Count == 0) && textBox.TextValue.Length >= 2)
            {
                string whereDodavatelSkupinaIDText = null;

                if (lastIndexer.Name == "Invoices")
                {
                    whereDodavatelSkupinaIDText = "(ni_partner_skupina_id = 70 OR ni_partner_skupina_id = 69 OR ni_partner_skupina_id = 4 )";
                }
                else
                {
                    if (lastIndexer.Name == "Refundacie" || lastIndexer.Name == "RefundacieSP")
                    {
                        whereDodavatelSkupinaIDText = "(ni_partner_skupina_id = 70 OR ni_partner_skupina_id = 69)";
                    }
                    else
                    {
                        whereDodavatelSkupinaIDText = "(ni_partner_skupina_id = 69)";
                    }
                }


                if (comboBox.Items.SelectedItem != null)
                {
                    string text = textBox.TextValue;

                    switch (comboBox.Items.SelectedItem.Id)
                    {
                        case "Name":
                            dodavatel = BatchPlugin.ReadStringTable
                                        ("cis_dodavatelia",
                                         "nl_partner_id",
                                         50,
                                         new List<string>() { "nl_partner_id", "s_partner_nazov", "typ_partnera", "s_ico", "s_ic_dph", "s_dic_2004", "s_kod_banky", "s_bankovy_ucet", "s_iban", "ni_partner_skupina_id" },
                                         string.Format("s_partner_nazov COLLATE Latin1_general_CI_AI like '%{0}%' COLLATE Latin1_general_CI_AI AND {1}", text, whereDodavatelSkupinaIDText));

                            //dodavatel = BatchPlugin.ReadStringTable("cis_dodavatelia", "nl_partner_id", 50, new List<string>() { "nl_partner_id", "s_partner_nazov", "typ_partnera", "s_ico", "s_ic_dph", "s_dic_2004", "s_kod_banky", "s_bankovy_ucet", "s_iban" },
                            //                ExekucieBatchPlugin.ConfigurationDataStatic.OleDBConnectionString, string.Format("s_ico like '%{0}'", ico));

                            break;

                        case "ICDPH":
                            dodavatel = BatchPlugin.ReadStringTable
                                        ("cis_dodavatelia",
                                         "nl_partner_id",
                                         50,
                                         new List<string>() { "nl_partner_id", "s_partner_nazov", "typ_partnera", "s_ico", "s_ic_dph", "s_dic_2004", "s_kod_banky", "s_bankovy_ucet", "s_iban", "ni_partner_skupina_id" },
                                         string.Format("s_ic_dph like '%{0}%' AND {1}", text, whereDodavatelSkupinaIDText));
                            break;

                        case "ICO":
                            dodavatel = BatchPlugin.ReadStringTable
                                        ("cis_dodavatelia",
                                         "nl_partner_id",
                                         50,
                                         new List<string>() { "nl_partner_id", "s_partner_nazov", "typ_partnera", "s_ico", "s_ic_dph", "s_dic_2004", "s_kod_banky", "s_bankovy_ucet", "s_iban", "ni_partner_skupina_id" },
                                         string.Format("s_ico like '%{0}%' AND {1}", text, whereDodavatelSkupinaIDText));

                            break;

                        case "DIC":
                            dodavatel = BatchPlugin.ReadStringTable
                                        ("cis_dodavatelia",
                                         "nl_partner_id",
                                         50,
                                         new List<string>() { "nl_partner_id", "s_partner_nazov", "typ_partnera", "s_ico", "s_ic_dph", "s_dic_2004", "s_kod_banky", "s_bankovy_ucet", "s_iban", "ni_partner_skupina_id" },
                                         string.Format("s_dic_2004 like '%{0}%' AND {1}", text, whereDodavatelSkupinaIDText));
                            break;

                        case "IBAN":

                            List<string> ids = BatchPlugin.GetPartnerIdaBySubIBAN(text);
                            //string upperText = text.ToUpper();

                            //foreach (var ex in exekutoriDodavateliaByIBANs)
                            //{
                            //    if (ex.Key.Contains(upperText))
                            //    {
                            //        ids.Add(ex.Value);
                            //    }
                            //}

                            foreach (var id in ids)
                            {
                                List<DataRow> dodavatelTemp =
                                    BatchPlugin.ReadStringTable("cis_dodavatelia", "nl_partner_id", 50, new List<string>() { "nl_partner_id", "s_partner_nazov", "typ_partnera", "s_ico", "s_ic_dph", "s_dic_2004", "s_kod_banky", "s_bankovy_ucet", "s_iban", "ni_partner_skupina_id" }, "nl_partner_id = " + id);

                                if (dodavatelTemp.Count > 0 && dodavatelTemp != null)
                                {
                                    dodavatel.AddRange(dodavatelTemp);
                                }


                                if (dodavatel.Count > 50)
                                {
                                    break;
                                }
                            }

                            break;
                    }
                }
            }

            SetDodavatel(lastIndexer, menoDodavatelaItem, menoDodavatela, dodavatel, true, null, string.Empty);
        }

        private void SearchDlznikBtn_ButtonPressed(object sender, EventArgs e)
        {
            TextBoxItemViewModel menoDlznikaItem = lastIndexer["NazovDlznika", null] as TextBoxItemViewModel;


            LineItemViewModel searchLine = lastIndexer["TableDlznikSearch", string.Empty] as LineItemViewModel;

            if (searchLine == null)
            {
                return;
            }

            TextBoxItemViewModel searchTextBox = searchLine.Cells[1] as TextBoxItemViewModel;
            ComboBoxItemViewModel searchTypeComboBox = searchLine.Cells[0] as ComboBoxItemViewModel;

            if (searchTextBox == null && searchTypeComboBox == null)
            {
                return;
            }

            List<DataRow> dlznici = SearchDlznici(searchTextBox, searchTypeComboBox);

            ComboBoxItemViewModel dlznikCombo = lastIndexer["MappedDlznik", null] as ComboBoxItemViewModel;

            if (searchLine != null)
            {
                foreach (var col in searchLine.Cells)
                {
                    col.Zone = menoDlznikaItem.Zone;
                    col.PageFileNameWithoutExtension = menoDlznikaItem.PageFileNameWithoutExtension;
                }
            }

            if (dlznikCombo != null)
            {
                SetDlznik(dlznikCombo, menoDlznikaItem, dlznici, true);
            }
        }

        private List<DataRow> SearchDlznici(TextBoxItemViewModel searchTextBox, ComboBoxItemViewModel searchTypeComboBox)
        {
            List<DataRow> dlznici = new List<DataRow>();

            if (!string.IsNullOrEmpty(searchTextBox.TextValue) && (dlznici == null || dlznici.Count == 0) && searchTextBox.TextValue.Length >= 2)
            {

                if (searchTypeComboBox.Items.SelectedItem != null)
                {
                    string text = searchTextBox.TextValue;

                    switch (searchTypeComboBox.Items.SelectedItem.Id)
                    {
                        case "RC":
                            dlznici = BatchPlugin.ReadStringTable
                                        (tableNamePovinni,
                                         "dlznik_id",
                                         50,
                                         new List<string>() { "dlznik_id", "s_partner_nazov", "s_ico", "s_rc", "s_meno", "s_priezvisko", "s_rodne_priezvisko", "fopo", "nl_zamestnanec_id", "nl_pravnik_id" },
                                         string.Format("s_rc like '%{0}%'", text.Replace("/", "").Replace("\\", "").Replace(" ", "").Replace(",", "").Replace(".", "")));
                            break;

                        case "BirthDate":

                            string[] parts = text.Replace(',', '.').Replace('-', '.').Replace('/', '.').Replace('\\', '.').Replace(" ", "").Split('.');

                            int day, month, year;

                            if (parts.Length == 3 &&
                                int.TryParse(parts[0], out day) &&
                                int.TryParse(parts[1], out month) &&
                                int.TryParse(parts[2], out year))
                            {
                                year = year % 100;

                                string searchString1 = string.Format("{0:00}{1:00}{2:00}", year, month, day);
                                string searchString2 = string.Format("{0:00}{1:00}{2:00}", year, month + 50, day);

                                dlznici = BatchPlugin.ReadStringTable
                                        (tableNamePovinni,
                                         "dlznik_id",
                                         50,
                                         new List<string>() { "dlznik_id", "s_partner_nazov", "s_ico", "s_rc", "s_meno", "s_priezvisko", "s_rodne_priezvisko", "fopo", "nl_zamestnanec_id", "nl_pravnik_id" },
                                         string.Format("s_rc like '%{0}%' OR s_rc like '%{1}%'", searchString1, searchString2));
                            }

                            break;

                        case "EX":

                            List<DataRow> mapping = BatchPlugin.AdvanceFind(text, SearchTypeAdvanceFind.PovinnyIDByEx);

                            string where = string.Empty;

                            foreach (var map in mapping)
                            {
                                if (string.IsNullOrEmpty(where))
                                {
                                    where = "dlznik_id = " + map.ID;
                                }
                                else
                                {
                                    where += " OR dlznik_id = " + map.ID;
                                }
                            }

                            if (!string.IsNullOrEmpty(where))
                            {
                                dlznici = BatchPlugin.ReadStringTable
                                            (tableNamePovinni,
                                             "dlznik_id",
                                             50,
                                             new List<string>() { "dlznik_id", "s_partner_nazov", "s_ico", "s_rc", "s_meno", "s_priezvisko", "s_rodne_priezvisko", "fopo", "nl_zamestnanec_id", "nl_pravnik_id" },
                                             where);
                            }

                            break;

                        case "ICO":
                            dlznici = BatchPlugin.ReadStringTable
                                        (tableNamePovinni,
                                         "dlznik_id",
                                         50,
                                         new List<string>() { "dlznik_id", "s_partner_nazov", "s_ico", "s_rc", "s_meno", "s_priezvisko", "s_rodne_priezvisko", "fopo", "nl_zamestnanec_id", "nl_pravnik_id" },
                                         string.Format("s_ico like '%{0}%'", text));
                            break;

                        case "Name":

                            List<DataRow> dlznikRows = null;

                            dlznikRows = BatchPlugin.AdvanceFind(text, SearchTypeAdvanceFind.PovinnyPartnerNazov);

                            if (dlznikRows != null && dlznikRows.Count > 0)
                            {
                                dlznici.AddRange(dlznikRows);
                            }

                            dlznikRows = BatchPlugin.AdvanceFind(text, SearchTypeAdvanceFind.PovinnyMenoPriezvisko);

                            if (dlznikRows != null && dlznikRows.Count > 0)
                            {
                                dlznici.AddRange(dlznikRows);
                            }
                            else
                            {
                                dlznikRows = BatchPlugin.AdvanceFind(text, SearchTypeAdvanceFind.PovinnyMenoRodPriezvisko);

                                if (dlznikRows != null && dlznikRows.Count > 0)
                                {
                                    dlznici.AddRange(dlznikRows);
                                }
                            }

                            break;
                    }
                }
            }

            return dlznici;
        }

        private string SearchDlznik(DocumentInfo docInfo, IndexerViewModel indexer, TextBoxItemViewModel exColumn, TextBoxItemViewModel menoDlznikaItem, ComboBoxItemViewModel mappedDlznik, TextBoxItemViewModel searchDlznik, ComboBoxItemViewModel searchDlznikType, DataRow poleVecData)
        {
            string returnMessage = string.Empty;

            DateTimeItemViewModel datumnarodeniaItem = indexer["DatumNarodenia", null] as DateTimeItemViewModel;
            TextBoxItemViewModel rodneCisloItem = indexer["RodneCislo", null] as TextBoxItemViewModel;
            TextBoxItemViewModel icoItem = indexer["ICO", null] as TextBoxItemViewModel;
            TextBoxItemViewModel exItem = indexer["SpisovaZnackaEX", null] as TextBoxItemViewModel;

            if (exColumn != null)
            {
                //datumnarodeniaItem = null;
                //rodneCisloItem = null;
                //icoItem = null;
                exItem = exColumn;
            }

            List<DataRow> dlznici;
            bool duplicit, byRc, byDatumNarodenia, byICO, validated;

            string searchByEx = null;

            if (exItem != null && !string.IsNullOrEmpty(exItem.TextValue) && !exItem.HasError(false, false))
            {
                searchByEx = exItem.TextValue.ToUpper().Replace(" ", "");
            }

            string poleVEC_RC = null;
            string poleVEC_ICO = null;
            DateTime? poleVEC_DTNAR = null;

            if (indexer.Name != "Invoices" && indexer.Name != "Refundacie" && indexer.Name != "RefundacieSP")
            {
                if (poleVecData != null)
                {
                    if (!string.IsNullOrEmpty(poleVecData["POVINNY_RC"]))
                    {
                        poleVEC_RC = poleVecData["POVINNY_RC"];
                    }

                    if (!string.IsNullOrEmpty(poleVecData["POVINNY_ICO"]))
                    {
                        poleVEC_ICO = poleVecData["POVINNY_ICO"];
                    }

                    if (!string.IsNullOrEmpty(poleVecData["POVINNY_DAT_NAR"]))
                    {
                        DateTime temp;

                        if (DateTime.TryParse(poleVecData["POVINNY_DAT_NAR"], CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out temp))
                        {
                            poleVEC_DTNAR = temp;
                        }
                    }
                }
            }

            returnMessage = SearchDlznikByData(
                docInfo,
                menoDlznikaItem.TextValue,
                poleVEC_DTNAR.HasValue ? poleVEC_DTNAR : (datumnarodeniaItem == null ? null : datumnarodeniaItem.Date),
                poleVEC_RC != null ? poleVEC_RC : (rodneCisloItem == null ? null : rodneCisloItem.TextValue),
                poleVEC_ICO != null ? poleVEC_ICO : (icoItem == null ? null : icoItem.TextValue),
                searchByEx,
                false,
                out dlznici, out duplicit, out byRc, out byDatumNarodenia, out byICO, out validated);

            if (validated)
            {
                returnMessage = string.Empty;
            }

            if (duplicit)
            {
                returnMessage = "Dlžník bol nájdený viac ako 1 krát!";
            }

            if (mappedDlznik != null)
            {
                string dlzniciID = string.Empty;

                for (int i = dlznici.Count - 1; i >= 0; i--)
                {
                    if (dlznici[i] == null || string.IsNullOrEmpty(dlznici[i].ID))
                    {
                        dlznici.RemoveAt(i);
                    }
                }

                foreach (var dlznik in dlznici)
                {
                    if (dlznik == null || string.IsNullOrEmpty(dlznik.ID))
                    {
                        continue;
                    }

                    dlzniciID += dlznik.ID + ", ";
                }

                if (docInfo != null)
                {
                    MainProperties.FormatMessageTextToLog(docInfo.BatchName + ": " + docInfo.Name + ", Found all: " + dlzniciID, true, true, null, MainProperties.MainPropertiesGlobal.LogDirectory, Environment.UserName, false);
                }

                SetDlznik(mappedDlznik, menoDlznikaItem, dlznici, false);
            }

            if (searchDlznikType != null)
            {
                string searchTypeID = "Name";

                if (byRc)
                {
                    searchTypeID = "RC";

                    searchDlznik.TextValue = rodneCisloItem.TextValue;
                    searchDlznik.Zone = rodneCisloItem.Zone;
                    searchDlznik.PageFileNameWithoutExtension = rodneCisloItem.PageFileNameWithoutExtension;
                }
                else
                {
                    if (byICO)
                    {
                        searchTypeID = "ICO";

                        searchDlznik.TextValue = icoItem.TextValue;
                        searchDlznik.Zone = icoItem.Zone;
                        searchDlznik.PageFileNameWithoutExtension = icoItem.PageFileNameWithoutExtension;
                    }
                    else
                    {
                        if (byDatumNarodenia)
                        {
                            searchTypeID = "BirthDate";

                            searchDlznik.TextValue = datumnarodeniaItem.Date.HasValue ? datumnarodeniaItem.Date.Value.ToShortDateString() : string.Empty;
                            searchDlznik.Zone = datumnarodeniaItem.Zone;
                            searchDlznik.PageFileNameWithoutExtension = datumnarodeniaItem.PageFileNameWithoutExtension;
                        }
                        else
                        {
                            searchDlznik.TextValue = menoDlznikaItem.TextValue;
                            searchDlznik.Zone = menoDlznikaItem.Zone;
                            searchDlznik.PageFileNameWithoutExtension = menoDlznikaItem.PageFileNameWithoutExtension;
                        }
                    }
                }

                if (searchTypeID != "Name")
                {
                    searchDlznikType.Items.ClearSelectedItems();

                    foreach (var item in searchDlznikType.Items)
                    {
                        if (item.Id == searchTypeID)
                        {
                            item.IsSelected = true;
                            break;
                        }
                    }
                }
            }

            return returnMessage;
        }

        private string SearchDlznikByData(DocumentInfo docInfo, string menoDlznika, DateTime? datumnarodenia, string rodneCislo, string ico, string ex, bool fromButton, out List<DataRow> dlznici, out bool duplicit, out bool byRc, out bool byDatumNarodenia, out bool byICO, out bool validated)
        {
            string returnMessage = string.Empty;

            dlznici = new List<DataRow>();
            bool exactFound = false;
            duplicit = false;
            byRc = false;
            byDatumNarodenia = false;
            byICO = false;
            validated = false;

            List<DataRow> povinnyByEX = null;

            int maxRowsPerDBLokp = fromButton ? 50 : 100;
            int maxRowsPerAdvanceFind = fromButton ? 50 : 300;

            if (!string.IsNullOrEmpty(ex))
            {
                povinnyByEX = BatchPlugin.AdvanceFind(ex.ToUpper().Replace(" ", ""), SearchTypeAdvanceFind.PovinnyIDByEx);
            }

            if (!string.IsNullOrEmpty(rodneCislo))
            {
                string rodneCisloSearch = rodneCislo.Replace("/", "").Replace("\\", "").Replace(" ", "").Replace(",", "").Replace(".", "") + "%";

                dlznici = BatchPlugin.ReadStringTable(tableNamePovinni, "dlznik_id", maxRowsPerDBLokp, new List<string>() { "dlznik_id", "s_partner_nazov", "s_ico", "s_rc", "s_meno", "s_priezvisko", "s_rodne_priezvisko", "fopo", "nl_zamestnanec_id", "nl_pravnik_id" }, string.Format("s_rc like '{0}%'", rodneCisloSearch));

                if (dlznici != null && dlznici.Count > 0)
                {
                    List<DataRow> found = new List<DataRow>();

                    if (povinnyByEX != null)
                    {
                        foreach (var dlznik in dlznici)
                        {
                            foreach (var povinnyEx in povinnyByEX)
                            {
                                if (dlznik.ID == povinnyEx.ID)
                                {
                                    found.Add(dlznik);
                                }
                            }
                        }
                    }

                    if (found.Count == 1)
                    {
                        if (docInfo != null)
                        {
                            MainProperties.FormatMessageTextToLog(docInfo.BatchName + ": " + docInfo.Name + ", validated RC: " + found[0].ID, true, true, null, MainProperties.MainPropertiesGlobal.LogDirectory, Environment.UserName, false);
                        }

                        dlznici.Clear();
                        dlznici.Add(found[0]);
                        validated = true;
                    }

                    exactFound = true;

                    if (dlznici.Count > 1)
                    {
                        duplicit = true;
                    }
                    else
                    {
                        byRc = true;
                        byDatumNarodenia = false;
                        byICO = false;
                    }
                }
            }

            if (!exactFound && !string.IsNullOrEmpty(ico))
            {
                string icoSearch = ico;

                dlznici = BatchPlugin.ReadStringTable(tableNamePovinni, "dlznik_id", maxRowsPerDBLokp, new List<string>() { "dlznik_id", "s_partner_nazov", "s_ico", "s_rc", "s_meno", "s_priezvisko", "s_rodne_priezvisko", "fopo", "nl_zamestnanec_id", "nl_pravnik_id" }, string.Format("s_ico like '%{0}'", icoSearch));

                if (dlznici != null && dlznici.Count > 0)
                {
                    List<DataRow> found = new List<DataRow>();

                    if (povinnyByEX != null)
                    {
                        foreach (var dlznik in dlznici)
                        {
                            foreach (var povinnyEx in povinnyByEX)
                            {
                                if (dlznik.ID == povinnyEx.ID)
                                {
                                    found.Add(dlznik);
                                }
                            }
                        }
                    }

                    if (found.Count == 1)
                    {
                        if (docInfo != null)
                        {
                            MainProperties.FormatMessageTextToLog(docInfo.BatchName + ": " + docInfo.Name + ", validated ICO: " + found[0].ID, true, true, null, MainProperties.MainPropertiesGlobal.LogDirectory, Environment.UserName, false);
                        }

                        dlznici.Clear();
                        dlznici.Add(found[0]);
                        validated = true;
                    }

                    exactFound = true;
                    if (dlznici.Count > 1)
                    {
                        duplicit = true;
                    }
                    else
                    {
                        byICO = true;
                        byRc = false;
                        byDatumNarodenia = false;
                    }
                }
            }


            string rodneCislo1Datum = string.Empty;
            string rodneCislo2Datum = string.Empty;

            if (datumnarodenia != null && datumnarodenia.HasValue)
            {
                DateTime datumNarodenia = datumnarodenia.Value;

                rodneCislo1Datum = string.Format("{0:00}{1:00}{2:00}", datumNarodenia.Year % 100, datumNarodenia.Month, datumNarodenia.Day);
                rodneCislo2Datum = string.Format("{0:00}{1:00}{2:00}", datumNarodenia.Year % 100, datumNarodenia.Month + 50, datumNarodenia.Day);
            }

            string usedRC = string.Empty;

            if (!exactFound && !string.IsNullOrEmpty(rodneCislo1Datum) && !string.IsNullOrEmpty(rodneCislo2Datum))
            {
                dlznici = BatchPlugin.ReadStringTable(tableNamePovinni, "dlznik_id", maxRowsPerDBLokp, new List<string>() { "dlznik_id", "s_partner_nazov", "s_ico", "s_rc", "s_meno", "s_priezvisko", "s_rodne_priezvisko", "fopo", "nl_zamestnanec_id", "nl_pravnik_id" }, string.Format("s_rc like '{0}%' OR s_rc like '{1}%'", rodneCislo1Datum, rodneCislo2Datum));

                if (dlznici != null && dlznici.Count > 0)
                {
                    returnMessage = "Dlžník bol nájdený iba podľa dátumu narodenia!";

                    byICO = false;
                    byRc = false;
                    byDatumNarodenia = true;

                    List<DataRow> dlzniciTemp = new List<DataRow>();

                    if (!string.IsNullOrEmpty(menoDlznika))
                    {
                        string menoDlznikaTemp = TextSupport.RemoveDiacritics(menoDlznika.ToLower().Trim(), false);

                        foreach (var dlznik in dlznici)
                        {
                            string searchText = dlznik["s_partner_nazov"];

                            searchText = TextSupport.RemoveDiacritics(searchText.ToLower().Trim(), false);

                            if (string.IsNullOrEmpty(searchText))
                            {
                                continue;
                            }

                            string[] parts = searchText.Split(new char[] { ' ' });

                            string reverseString = string.Empty;

                            foreach (var part in parts)
                            {
                                reverseString = part + ' ' + reverseString;
                            }

                            reverseString = TextSupport.RemoveDiacritics(reverseString.Trim().ToLower(), false);

                            int diff = int.MaxValue;
                            int reverseDiff = int.MaxValue;

                            int maxDiff = 2;

                            if (menoDlznika.Length > 8)
                            {
                                maxDiff = 3;
                            }

                            if (menoDlznika.Length > 15)
                            {
                                maxDiff = 4;
                            }

                            try
                            {
                                diff = PhrasesBrowser.CheckStringDifference(menoDlznikaTemp, searchText, maxDiff);
                            }
                            catch (Exception)
                            {
                                //throw new Exception("word: " + word + ", phraseWord: " + phraseWord + ", maxDiff: " + maxDiff.ToString(), ex);
                            }

                            try
                            {
                                reverseDiff = PhrasesBrowser.CheckStringDifference(menoDlznikaTemp, reverseString, maxDiff);
                            }
                            catch (Exception)
                            {
                                //throw new Exception("word: " + word + ", phraseWord: " + phraseWord + ", maxDiff: " + maxDiff.ToString(), ex);
                            }

                            if (diff >= 0 && diff <= maxDiff && diff <= Math.Ceiling(menoDlznikaTemp.Length / 2.0) && diff <= Math.Ceiling(searchText.Length / 2.0))
                            {
                                dlzniciTemp.Add(dlznik);
                            }
                            else
                            {
                                if (reverseDiff >= 0 && reverseDiff <= maxDiff && reverseDiff <= Math.Ceiling(menoDlznikaTemp.Length / 2.0) && reverseDiff <= Math.Ceiling(reverseString.Length / 2.0))
                                {
                                    dlzniciTemp.Add(dlznik);
                                }
                            }
                        }
                    }

                    if( dlzniciTemp.Count == 1)
                    {
                        exactFound = true;

                        dlznici.Clear();
                        dlznici.Add(dlzniciTemp[0]);
                        validated = true;
                    }
                }
            }

            bool tryByDatumNarodenia = byDatumNarodenia;

            if (!exactFound && !string.IsNullOrEmpty(menoDlznika))
            {
                List<DataRow> rows = BatchPlugin.AdvanceFind(menoDlznika, SearchTypeAdvanceFind.PovinnyPartnerNazov, maxRowsPerAdvanceFind);

                {
                    string retStringPovinniByEX = string.Empty;
                    string retStringRows = string.Empty;

                    if (povinnyByEX != null)
                    {
                        foreach (var rw in povinnyByEX)
                        {
                            if (rw == null)
                            {
                                continue;
                            }

                            retStringPovinniByEX += rw.ID + ", ";
                        }
                    }

                    if (rows != null)
                    {
                        foreach (var rw in rows)
                        {
                            retStringRows += (rw != null && rw["dlznik_id"] == null) ? "NULL, " : rw["dlznik_id"] + ", ";
                        }
                    }

                    if (docInfo != null)
                    {
                        MainProperties.FormatMessageTextToLog(docInfo.BatchName + ": " + docInfo.Name + ", meno dlznika: " + menoDlznika + ", povinniByEX: " + retStringPovinniByEX + ", rows: " + retStringRows, true, true, null, MainProperties.MainPropertiesGlobal.LogDirectory, Environment.UserName, false);
                    }
                }

                var ret = ValidateDlznik(docInfo, dlznici, povinnyByEX, rows, tryByDatumNarodenia);
                validated = ret.Item1;
                duplicit = ret.Item2;

                if (validated && !duplicit)
                {
                    if (docInfo != null)
                    {
                        MainProperties.FormatMessageTextToLog(docInfo.BatchName + ": " + docInfo.Name + ", validated 2.(" + ret.Item3.ToString() + "): " + dlznici[0].ID, true, true, null, MainProperties.MainPropertiesGlobal.LogDirectory, Environment.UserName, false);
                    }
                }

                if (!validated)
                {
                    if (rows != null && rows.Count > 0 && rows[0]["dlznik_id"] != null)
                    {
                        dlznici.Add(rows[0]);

                        returnMessage = "Dlžník bol nájdený iba podľa mena a priezviska!";

                        byICO = false;
                        byRc = false;
                        byDatumNarodenia = false;
                    }
                    else
                    {
                        rows = BatchPlugin.AdvanceFind(menoDlznika, SearchTypeAdvanceFind.PovinnyMenoPriezvisko);

                        ret = ValidateDlznik(docInfo, dlznici, povinnyByEX, rows, tryByDatumNarodenia);
                        validated = ret.Item1;
                        duplicit = ret.Item2;

                        if (validated && !duplicit)
                        {
                            if (docInfo != null && ret != null && povinnyByEX != null && povinnyByEX.Count > 0 && povinnyByEX[0] != null)
                            {
                                MainProperties.FormatMessageTextToLog(docInfo.BatchName + ": " + docInfo.Name + ", validated 4.(" + ret.Item3.ToString() + "): " + povinnyByEX[0].ID, true, true, null, MainProperties.MainPropertiesGlobal.LogDirectory, Environment.UserName, false);
                            }
                        }

                        if (!validated)
                        {
                            if (rows != null && rows.Count > 0 && rows[0]["dlznik_id"] != null)
                            {
                                dlznici.Add(rows[0]);

                                returnMessage = "Dlžník bol nájdený iba podľa mena a priezviska!";

                                byICO = false;
                                byRc = false;
                                byDatumNarodenia = false;
                            }
                            else
                            {

                                rows = BatchPlugin.AdvanceFind(menoDlznika, SearchTypeAdvanceFind.PovinnyMenoRodPriezvisko);

                                ret = ValidateDlznik(docInfo, dlznici, povinnyByEX, rows, tryByDatumNarodenia);
                                validated = ret.Item1;
                                duplicit = ret.Item2;

                                if (validated && !duplicit)
                                {
                                    if (docInfo != null && ret != null && povinnyByEX != null && povinnyByEX.Count > 0 && povinnyByEX[0] != null)
                                    {
                                        MainProperties.FormatMessageTextToLog(docInfo.BatchName + ": " + docInfo.Name + ", validated 3.(" + ret.Item3.ToString() + "): " + povinnyByEX[0].ID, true, true, null, MainProperties.MainPropertiesGlobal.LogDirectory, Environment.UserName, false);
                                    }
                                }

                                if (!validated && rows != null && rows.Count > 0 && rows[0]["dlznik_id"] != null)
                                {
                                    dlznici.Add(rows[0]);

                                    returnMessage = "Dlžník bol nájdený iba podľa mena a priezviska!";

                                    byICO = false;
                                    byRc = false;
                                    byDatumNarodenia = false;
                                }
                            }
                        }
                    }
                }
            }

            if (dlznici.Count == 1 && exactFound)
            {

            }

            if (dlznici.Count == 0 && povinnyByEX != null && povinnyByEX.Count == 1)
            {
                if (docInfo != null)
                {
                    MainProperties.FormatMessageTextToLog(docInfo.BatchName + ": " + docInfo.Name + ", validated EX: " + povinnyByEX[0].ID, true, true, null, MainProperties.MainPropertiesGlobal.LogDirectory, Environment.UserName, false);
                }

                List<DataRow> tempDlznik = BatchPlugin.ReadStringTable("dbo.cis_dlznici INNER JOIN dbo.cis_fopo ON dbo.cis_dlznici.nb_fyzicka_osoba = dbo.cis_fopo.nb_partner_typ_id", "dlznik_id", 100, new List<string>() { "dlznik_id", "s_partner_nazov", "s_ico", "s_rc", "s_meno", "s_priezvisko", "s_rodne_priezvisko", "fopo", "nl_zamestnanec_id", "nl_pravnik_id" }, string.Format("dlznik_id like '{0}%'", povinnyByEX[0].ID));

                if (tempDlznik != null && tempDlznik.Count == 1)
                {
                    validated = true;
                    duplicit = false;

                    dlznici.Add(tempDlznik[0]);
                }
            }

            return returnMessage;
        }

        private static Tuple<bool, bool, int> ValidateDlznik(DocumentInfo docInfo, List<DataRow> dlznici, List<DataRow> dlzniciByEx, List<DataRow> rows, bool validateByDatumNarodenia)
        {
            int validationType = 0;

            if (rows == null || rows.Count <= 0 || rows[0]["dlznik_id"] == null)
            {
                if (rows == null)
                {
                    MainProperties.FormatMessageTextToLog(docInfo.BatchName + ": " + docInfo.Name + ", ROWS = NULL", true, true, null, MainProperties.MainPropertiesGlobal.LogDirectory, Environment.UserName, false);
                }
                else
                {
                    if (rows.Count <= 0)
                    {
                        MainProperties.FormatMessageTextToLog(docInfo.BatchName + ": " + docInfo.Name + ", ROWS.Count = 0", true, true, null, MainProperties.MainPropertiesGlobal.LogDirectory, Environment.UserName, false);
                    }
                    else
                    {
                        string ret = string.Empty;

                        foreach (var rw in rows)
                        {
                            ret += rw["dlznik_id"] == null ? "NULL, " : rw["dlznik_id"] + ", ";
                        }

                        MainProperties.FormatMessageTextToLog(docInfo.BatchName + ": " + docInfo.Name + ", ROWS DATA: " + ret, true, true, null, MainProperties.MainPropertiesGlobal.LogDirectory, Environment.UserName, false);
                    }
                }

                return new Tuple<bool, bool, int>(false, false, validationType);
            }

            if (dlzniciByEx != null)
            {
                List<DataRow> found = new List<DataRow>();

                foreach (var dlznikEx in dlzniciByEx)
                {
                    foreach (var row in rows)
                    {
                        if (row.ID == dlznikEx.ID)
                        {
                            found.Add(row);
                        }
                    }
                }

                if (found.Count == 1)
                {
                    dlznici.Clear();
                    dlznici.Add(found[0]);

                    validationType = 1;

                    return new Tuple<bool, bool, int>(true, false, validationType);
                }
            }

            string dataRowID = rows[0]["dlznik_id"];
            string dataRC = rows[0]["s_rc"];

            bool validated = false;
            bool duplicit = false;

            if (rows[0].Columns.Contains("Difference"))
            {
                string difference = rows[0]["Difference"];

                if (!string.IsNullOrEmpty(difference))
                {
                    for (int i = 1; i < rows.Count; i++)
                    {
                        if (rows[i]["Difference"] == difference)
                        {
                            duplicit = true;
                            break;
                        }
                    }
                }
            }

            if (validateByDatumNarodenia && dlznici.Count >= 0)
            {
                Dictionary<string, DataRow> found = new Dictionary<string, DataRow>();

                foreach (var dlznik in dlznici)
                {
                    string dataRowID1Temp = dlznik["dlznik_id"];
                    string dataRC1Temp = dlznik["s_rc"];

                    if (dataRC1Temp != null && dataRC1Temp.Trim().Length > 6)
                    {
                        string dataRC1TempPart = dataRC1Temp.Trim().Substring(0, 6);

                        if (dataRC1TempPart.Substring(2, 1) == "5")
                        {
                            dataRC1TempPart = dataRC1TempPart.Remove(2, 1);
                            dataRC1TempPart = dataRC1TempPart.Insert(2, "0");
                        }
                        if (dataRC1TempPart.Substring(2, 1) == "6")
                        {
                            dataRC1TempPart = dataRC1TempPart.Remove(2, 1);
                            dataRC1TempPart = dataRC1TempPart.Insert(2, "1");
                        }

                        foreach (var row in rows)
                        {
                            string dataRowIDTemp = row["dlznik_id"];
                            string dataRCTemp = row["s_rc"];

                            if (dataRCTemp != null && dataRCTemp.Trim().Length > 6)
                            {
                                string dataRCTempPart = dataRCTemp.Trim().Substring(0, 6);

                                if (dataRCTempPart.Substring(2, 1) == "5")
                                {
                                    dataRCTempPart = dataRCTempPart.Remove(2, 1);
                                    dataRCTempPart = dataRCTempPart.Insert(2, "0");
                                }
                                if (dataRCTempPart.Substring(2, 1) == "6")
                                {
                                    dataRCTempPart = dataRCTempPart.Remove(2, 1);
                                    dataRCTempPart = dataRCTempPart.Insert(2, "1");
                                }

                                if (dataRC1TempPart == dataRCTempPart)
                                {
                                    if (!found.ContainsKey(row.ID))
                                    {
                                        found.Add(row.ID, row);
                                    }
                                }
                            }
                        }
                    }
                }

                if (found.Count == 1)
                {
                    dlznici.Clear();

                    foreach (var item in found.Values)
                    {
                        dlznici.Add(item);
                    }

                    duplicit = false;
                    validated = true;

                    validationType = 2;
                }
            }

            if (!validated)
            {
                DataRow found = null;

                foreach (var dlznikData in dlznici)
                {
                    if (dataRowID == dlznikData["dlznik_id"])
                    {
                        validated = true;
                        found = dlznikData;
                        break;
                    }
                }

                if (!duplicit)
                {
                    dlznici.Clear();
                    dlznici.Add(found);

                    validationType = 3;
                }
            }

            return new Tuple<bool, bool, int>(validated, duplicit, validationType);
        }

        private void SetDodavatel(IndexerViewModel indexer, TextBoxItemViewModel menoDodavatelaItem, string menoDodavatela, List<DataRow> dodavatel, bool manualSearch, TextBoxItemViewModel searchByItem, string searchColumnType)
        {
            ComboBoxItemViewModel dodavatelCombo = indexer["MappedDodavatel", null] as ComboBoxItemViewModel;

            LineItemViewModel searchLine = indexer["TableDodavatelSearch", string.Empty] as LineItemViewModel;

            if (searchByItem != null && !string.IsNullOrEmpty(searchByItem.TextValue) && searchLine != null && searchLine.RowsCount == 1)
            {
                foreach (var col in searchLine.Cells)
                {
                    if (col is ComboBoxItemViewModel && !manualSearch)
                    {
                        ComboBoxItemViewModel type = col as ComboBoxItemViewModel;

                        if (type != null && !string.IsNullOrEmpty(searchColumnType))
                        {
                            foreach (var item in type.Items)
                            {
                                if (item.Id == searchColumnType)
                                {
                                    type.Items.ClearSelectedItems();
                                    type.Items.SelectedItem = item;
                                    break;
                                }
                            }
                        }
                    }

                    if (col is TextBoxItemViewModel && !manualSearch)
                    {
                        ((TextBoxItemViewModel)col).TextValue = searchByItem.TextValue;
                        ((TextBoxItemViewModel)col).Zone = searchByItem.Zone;
                        ((TextBoxItemViewModel)col).PageFileNameWithoutExtension = searchByItem.PageFileNameWithoutExtension;
                    }
                }
            }

            try
            {
                dodavatelCombo.Items.ClearSelectedItems();
                dodavatelCombo.Items.Clear();

                dodavatelCombo.Items.Add(new DataValueItem()
                {
                    Id = null,
                    Text = "---",
                    IsSelected = true
                });
            }
            finally
            {
                dodavatelCombo.Items.CanSendChangeSelectionEvent = true;
            }

            if (dodavatel.Count > 0 && dodavatelCombo != null)
            {
                dodavatelCombo.Items.CanSendChangeSelectionEvent = false;
                dodavatelCombo.Zone = menoDodavatelaItem.Zone;

                dodavatelCombo.Items.ClearSelectedItems();

                try
                {
                    List<string> idsUsed = new List<string>();

                    foreach (var item in dodavatel)
                    {
                        if (idsUsed.Contains(item.ID))
                        {
                            continue;
                        }

                        idsUsed.Add(item.ID);

                        VendorData vendor = new VendorData()
                        {
                            Id = item.ID,
                            ICO = item["s_ico"],
                            DIC = item["s_dic_2004"],
                            ICDPH = item["s_ic_dph"],
                            IBAN = item["s_iban"],
                            GroupID = item["ni_partner_skupina_id"]
                        };

                        dodavatelCombo.Items.Add(new DataValueItem()
                        {
                            Id = item.ID,
                            Text = string.Format("{0} (IČ DPH: {3}, IČO: {1}, DIČ: {2})", item["s_partner_nazov"], item["s_ico"], item["s_dic_2004"], item["s_ic_dph"]),
                            Tag = ObjectSerializer.ObjectSerializer.Save<VendorData>(vendor).InnerXml
                        });
                    }
                }
                finally
                {
                    dodavatelCombo.Items.CanSendChangeSelectionEvent = true;
                }
            }

            if (dodavatel.Count > 0 && !string.IsNullOrEmpty(menoDodavatela) && !manualSearch)
            {
                //Dictionary<string, string> selected = BatchPlugin.CreateSearchDB(dodavatel, ignoreWords, "s_partner_nazov", "IgnoreWord", false);

                //string rowId = BatchPlugin.FindDBValueByText(
                //    menoDodavatela,
                //    selected,
                //    ignoreWords,
                //    false,
                //    2,
                //    3);

                string rowId = BatchPlugin.FindDBValueByText(dodavatel, "s_partner_nazov", menoDodavatela);

                if (!string.IsNullOrEmpty(rowId) && dodavatelCombo != null)
                {
                    //dlznikCombo.Items.CanSendChangeSelectionEvent = false;

                    try
                    {
                        foreach (var item in dodavatelCombo.Items)
                        {
                            if (item.Id == rowId)
                            {
                                item.IsSelected = true;
                                break;
                            }
                        }
                    }
                    finally
                    {
                        //dlznikCombo.Items.CanSendChangeSelectionEvent = true;
                    }
                }
            }


            if (dodavatelCombo.Items.SelectedItem == null)
            {
                //dlznikCombo.Items.CanSendChangeSelectionEvent = false;

                try
                {
                    foreach (var item in dodavatelCombo.Items)
                    {
                        if (!string.IsNullOrEmpty(item.Id))
                        {
                            item.IsSelected = true;
                            break;
                        }
                    }
                }
                finally
                {
                    //dlznikCombo.Items.CanSendChangeSelectionEvent = true;
                }
            }
        }

        private void SetDlznik(ComboBoxItemViewModel dlznikCombo, TextBoxItemViewModel menoDlznikaItem, List<DataRow> dlznici, bool manualSearch)
        {
            try
            {
                dlznikCombo.Items.ClearSelectedItems();
                dlznikCombo.Items.Clear();

                dlznikCombo.Items.Add(new DataValueItem()
                {
                    Id = null,
                    Text = "---",
                    IsSelected = true
                });
            }
            finally
            {
                dlznikCombo.Items.CanSendChangeSelectionEvent = true;
            }

            if (dlznici.Count > 0 && dlznikCombo != null)
            {
                dlznikCombo.Items.CanSendChangeSelectionEvent = false;

                if (menoDlznikaItem != null)
                {
                    dlznikCombo.Zone = menoDlznikaItem.Zone;
                }

                dlznikCombo.Items.ClearSelectedItems();

                try
                {
                    foreach (var item in dlznici)
                    {
                        // "s_partner_nazov", "s_ico", "s_rc", "s_meno", "s_priezvisko", "s_rodne_priezvisko"

                        if (item == null)
                        {
                            continue;
                        }

                        StringBuilder text = new StringBuilder();

                        if (!string.IsNullOrEmpty(item["s_partner_nazov"]))
                        {
                            text.Append(item["s_partner_nazov"].Trim());
                        }

                        if (!string.IsNullOrEmpty(item["s_meno"]) || !string.IsNullOrEmpty(item["s_priezvisko"]))
                        {
                            if (text.Length > 0)
                            {
                                text.Append(", ");
                            }

                            text.Append(string.Format("{0} {1}", item["s_meno"], item["s_priezvisko"]).Trim());
                        }

                        if (!string.IsNullOrEmpty(item["s_rodne_priezvisko"]))
                        {
                            if (text.Length > 0)
                            {
                                text.Append(", ");
                            }

                            text.Append("rod. priez.:");

                            text.Append(item["s_rodne_priezvisko"].Trim());
                        }

                        dlznikCombo.Items.Add(new DataValueItem()
                        {
                            Id = item.ID,
                            Text = string.Format("{0} [{3}] (RČ: {1}, IČO: {2})", text.ToString(), item["s_rc"], item["s_ico"], item["dlznik_id"]),
                            Tag = item["s_rc"]
                        });
                    }
                }
                finally
                {
                    dlznikCombo.Items.CanSendChangeSelectionEvent = true;
                }
            }

            if (menoDlznikaItem != null && dlznici.Count > 0 && !string.IsNullOrEmpty(menoDlznikaItem.TextValue) && !manualSearch)
            {
                string rowId = BatchPlugin.FindDBValueByText(dlznici, "s_partner_nazov", menoDlznikaItem.TextValue);

                if (!string.IsNullOrEmpty(rowId) && dlznikCombo != null)
                {
                    //dlznikCombo.Items.CanSendChangeSelectionEvent = false;

                    try
                    {
                        foreach (var item in dlznikCombo.Items)
                        {
                            if (item.Id == rowId)
                            {
                                item.IsSelected = true;
                                break;
                            }
                        }
                    }
                    finally
                    {
                        //dlznikCombo.Items.CanSendChangeSelectionEvent = true;
                    }
                }
            }

            if (dlznikCombo.Items.SelectedItem == null && menoDlznikaItem != null)
            {
                //dlznikCombo.Items.CanSendChangeSelectionEvent = false;

                try
                {
                    foreach (var item in dlznikCombo.Items)
                    {
                        if (!string.IsNullOrEmpty(item.Id))
                        {
                            item.IsSelected = true;
                            break;
                        }
                    }
                }
                finally
                {
                    //dlznikCombo.Items.CanSendChangeSelectionEvent = true;
                }
            }
        }

        private static void SetDatumNarodenia(IndexerViewModel indexer, ComboBoxItemViewModel dlznikCombo, DateTimeItemViewModel datumnarodeniaItem)
        {
            if (dlznikCombo.Items.SelectedItem != null && !string.IsNullOrEmpty(dlznikCombo.Items.SelectedItem.Id) && !string.IsNullOrEmpty(dlznikCombo.Items.SelectedItem.Tag))
            {
                string rc = dlznikCombo.Items.SelectedItem.Tag;
                if (rc.Length > 8)
                {
                    int day = -1;
                    int month = -1;
                    int year = -1;

                    if (int.TryParse(rc.Substring(0, 2), out year) &&
                        int.TryParse(rc.Substring(2, 2), out month) &&
                        int.TryParse(rc.Substring(4, 2), out day))
                    {
                        if (month > 50)
                        {
                            month = month - 50;
                        }

                        DateTimeItemViewModel datumnarodeniaItemReco = indexer["DatumNarodenia", null] as DateTimeItemViewModel;

                        bool done = false;

                        if (datumnarodeniaItemReco.Date != null && datumnarodeniaItemReco.Date.HasValue)
                        {
                            int dayR = datumnarodeniaItemReco.Date.Value.Day;
                            int monthR = datumnarodeniaItemReco.Date.Value.Month;
                            int yearR = datumnarodeniaItemReco.Date.Value.Year;

                            if (day == dayR && month == monthR && year == (yearR % 100))
                            {
                                datumnarodeniaItem.Date = datumnarodeniaItemReco.Date.HasValue && datumnarodeniaItemReco.Date.Value > new DateTime(1900, 1, 1) && datumnarodeniaItemReco.Date.Value < DateTime.Now ? datumnarodeniaItemReco.Date : null;

                                done = true;
                            }
                        }

                        if (!done)
                        {
                            try
                            {
                                DateTime? tempDate = new DateTime(year + (year > (DateTime.Today.Year % 100) ? 1900 : 2000), month, day);

                                datumnarodeniaItem.Date = tempDate.HasValue && tempDate.Value > new DateTime(1900, 1, 1) && tempDate.Value < DateTime.Now ? tempDate : null;
                            }
                            catch (Exception ex)
                            {
                                MainProperties.FormatMessageTextToLog(ex.ToString(), true, true, null, MainProperties.MainPropertiesGlobal.LogDirectory, Environment.UserName, false);
                            }
                        }
                    }
                }
            }
            else
            {
                datumnarodeniaItem.Date = null;
            }

        }

        public void OnPrepareExportData(IndexerViewModel indexer, DocumentInfo docInfo)
        {
            if (enabledInvoicePlugin)
            {
                invoiceDocumentPlugin.OnPrepareExportData(indexer, docInfo);
            }

            TextBoxItemViewModel typDokumentuOutID = indexer["TypDokumentuOutID", null] as TextBoxItemViewModel;
            TextBoxItemViewModel typDokumentuOutText = indexer["TypDokumentuOutText", null] as TextBoxItemViewModel;

            TextBoxItemViewModel typDokumentuOutID2 = indexer["TypDokumentuOutID2", null] as TextBoxItemViewModel;
            TextBoxItemViewModel typDokumentuOutText2 = indexer["TypDokumentuOutText2", null] as TextBoxItemViewModel;
            TextBoxItemViewModel typDokumentuOutID3 = indexer["TypDokumentuOutID3", null] as TextBoxItemViewModel;
            TextBoxItemViewModel typDokumentuOutText3 = indexer["TypDokumentuOutText3", null] as TextBoxItemViewModel;

            HierarchicalComboBoxItemViewModel dovodZastavenia = indexer["DovodZastaveniaLkp", null] as HierarchicalComboBoxItemViewModel;
            TextBoxItemViewModel dovodZastaveniaOutID = indexer["DovodZastaveniaOutID", null] as TextBoxItemViewModel;
            TextBoxItemViewModel dovodZastaveniaOutText = indexer["DovodZastaveniaOutText", null] as TextBoxItemViewModel;

            //TextBoxItemViewModel typDokumentuExPrikazID = indexer["TypDokumentuExPrikazID", null] as TextBoxItemViewModel;
            //TextBoxItemViewModel typDokumentuExPrikazText = indexer["TypDokumentuExPrikazText", null] as TextBoxItemViewModel;
            TextBoxItemViewModel exekutorOutID = indexer["ExekutorOutID", null] as TextBoxItemViewModel;
            TextBoxItemViewModel exekutorOutText = indexer["ExekutorOutText", null] as TextBoxItemViewModel;
            TextBoxItemViewModel sudOutID = indexer["SudOutID", null] as TextBoxItemViewModel;
            TextBoxItemViewModel sudOutText = indexer["SudOutText", null] as TextBoxItemViewModel;

            TextBoxItemViewModel danovyUradOutID = indexer["DanovyUradOutID", null] as TextBoxItemViewModel;
            TextBoxItemViewModel danovyUradOutText = indexer["DanovyUradOutText", null] as TextBoxItemViewModel;

            TextBoxItemViewModel exUradOutID = indexer["ExUradOutID", null] as TextBoxItemViewModel;
            TextBoxItemViewModel exUradOutText = indexer["ExUradOutText", null] as TextBoxItemViewModel;
            TextBoxItemViewModel dlznikOutID = indexer["DlznikOutID", null] as TextBoxItemViewModel;
            TextBoxItemViewModel dlznikOutText = indexer["DlznikOutText", null] as TextBoxItemViewModel;
            ComboBoxItemViewModel dlznik = indexer["MappedDlznik", null] as ComboBoxItemViewModel;
            HierarchicalComboBoxItemViewModel docType = indexer["DocumentType", null] as HierarchicalComboBoxItemViewModel;
            HierarchicalComboBoxItemViewModel docType2 = indexer["DocumentType2", null] as HierarchicalComboBoxItemViewModel;
            HierarchicalComboBoxItemViewModel docType3 = indexer["DocumentType3", null] as HierarchicalComboBoxItemViewModel;
            //HierarchicalComboBoxItemViewModel docTypeExPrikaz = indexer["DocumentTypeExPrikaz", null] as HierarchicalComboBoxItemViewModel;
            HierarchicalComboBoxItemViewModel exekutor = indexer["ExekutorLookup", null] as HierarchicalComboBoxItemViewModel;
            HierarchicalComboBoxItemViewModel sud = indexer["SudLookup", null] as HierarchicalComboBoxItemViewModel;
            HierarchicalComboBoxItemViewModel danovyUrad = indexer["DanovyLookup", null] as HierarchicalComboBoxItemViewModel;
            HierarchicalComboBoxItemViewModel exUrad = indexer["ExUradLookup", null] as HierarchicalComboBoxItemViewModel;

            ComboBoxItemViewModel dodavatel = indexer["MappedDodavatel", null] as ComboBoxItemViewModel;
            TextBoxItemViewModel dodavatelOutID = indexer["DodavatelID", null] as TextBoxItemViewModel;
            TextBoxItemViewModel dodavatelOutText = indexer["DodavatelText", null] as TextBoxItemViewModel;

            LineItemViewModel address = indexer["AdresaDodavatela", null] as LineItemViewModel;

            ComboBoxItemViewModel invoiceDocTypeLkp = indexer["InvoiceDocTypeLkp", null] as ComboBoxItemViewModel;
            TextBoxItemViewModel invoiceDocType = indexer["InvoiceDocType", null] as TextBoxItemViewModel;

            string invoiceDocTypeValue = "0";

            if (invoiceDocTypeLkp != null && invoiceDocTypeLkp.Items != null && invoiceDocTypeLkp.Items.SelectedItem != null && !string.IsNullOrEmpty(invoiceDocTypeLkp.Items.SelectedItem.Id))
            {
                invoiceDocTypeValue = invoiceDocTypeLkp.Items.SelectedItem.Id;
            }

            if (indexer.Name == "Refundacie")
            {
                invoiceDocTypeValue = "2";
            }

            if (indexer.Name == "RefundacieSP")
            {
                invoiceDocTypeValue = "5";
            }

            if (invoiceDocType != null)
            {
                invoiceDocType.TextValue = invoiceDocTypeValue;
            }

            if (address != null && address.RowsCount > 0)
            {
                SelectableItemCollection<ParentItemViewModel> row = address.GetLine(0);

                if (row != null && row.Count > 3)
                {
                    TextBoxItemViewModel ulica = row[0] as TextBoxItemViewModel;
                    TextBoxItemViewModel psc = row[1] as TextBoxItemViewModel;
                    TextBoxItemViewModel mesto = row[2] as TextBoxItemViewModel;
                    TextBoxItemViewModel stat = row[3] as TextBoxItemViewModel;

                    TextBoxItemViewModel dodavatelStreetOUT = indexer["DodavatelStreetOUT", null] as TextBoxItemViewModel;
                    TextBoxItemViewModel dodavatelCityOUT = indexer["DodavatelCityOUT", null] as TextBoxItemViewModel;
                    TextBoxItemViewModel dodavatelZIPOUT = indexer["DodavatelZIPOUT", null] as TextBoxItemViewModel;
                    TextBoxItemViewModel dodavatelStateOUT = indexer["DodavatelStateOUT", null] as TextBoxItemViewModel;

                    dodavatelStreetOUT.TextValue = ulica.TextValue;
                    dodavatelCityOUT.TextValue = mesto.TextValue;
                    dodavatelZIPOUT.TextValue = psc.TextValue;
                    dodavatelStateOUT.TextValue = stat.TextValue;
                }
            }

            LineItemViewModel addressOdberatel = indexer["AdresaOdberatelaTable", null] as LineItemViewModel;

            TextBoxItemViewModel addressFromOCR = indexer["AdresaOdberatela", null] as TextBoxItemViewModel;

            if (addressOdberatel != null && addressOdberatel.RowsCount > 0)
            {
                SelectableItemCollection<ParentItemViewModel> row = addressOdberatel.GetLine(0);

                if (row != null && row.Count > 2)
                {
                    TextBoxItemViewModel ulica = row[0] as TextBoxItemViewModel;
                    TextBoxItemViewModel psc = row[1] as TextBoxItemViewModel;
                    TextBoxItemViewModel mesto = row[2] as TextBoxItemViewModel;

                    TextBoxItemViewModel odberatelStreetOUT = indexer["OdberatelStreetOUT", null] as TextBoxItemViewModel;
                    TextBoxItemViewModel odberatelCityOUT = indexer["OdberatelCityOUT", null] as TextBoxItemViewModel;
                    TextBoxItemViewModel odberatelZIPOUT = indexer["OdberatelZIPOUT", null] as TextBoxItemViewModel;

                    if (odberatelStreetOUT == null)
                    {
                        odberatelStreetOUT = new TextBoxItemViewModel()
                        {
                            FieldName = "OdberatelStreetOUT",
                            Label = "OdberatelStreetOUT",
                            Hidden = true
                        };

                        indexer.ControlItems.Add(odberatelStreetOUT);
                    }

                    if (odberatelCityOUT == null)
                    {
                        odberatelCityOUT = new TextBoxItemViewModel()
                        {
                            FieldName = "OdberatelCityOUT",
                            Label = "OdberatelCityOUT",
                            Hidden = true
                        };

                        indexer.ControlItems.Add(odberatelCityOUT);
                    }
                    if (odberatelZIPOUT == null)
                    {
                        odberatelZIPOUT = new TextBoxItemViewModel()
                        {
                            FieldName = "OdberatelZIPOUT",
                            Label = "OdberatelZIPOUT",
                            Hidden = true
                        };

                        indexer.ControlItems.Add(odberatelZIPOUT);
                    }

                    odberatelStreetOUT.TextValue = ulica.TextValue;
                    odberatelCityOUT.TextValue = mesto.TextValue;
                    odberatelZIPOUT.TextValue = psc.TextValue;

                    if (addressFromOCR != null)
                    {
                        addressFromOCR.TextValue = odberatelStreetOUT.TextValue + ", " + odberatelZIPOUT.TextValue + " " + odberatelCityOUT.TextValue;
                    }
                }
            }

            if (dlznik != null && dlznik.Items != null && dlznik.Items.SelectedItem != null && !string.IsNullOrEmpty(dlznik.Items.SelectedItem.Id))
            {
                dlznikOutID.TextValue = dlznik.Items.SelectedItem.Id;
                dlznikOutText.TextValue = dlznik.Items.SelectedItem.Text;
            }

            if (docType != null && docType.TreeViewItems != null && docType.TreeViewItems.SelectedItems != null &&
                 docType.TreeViewItems.SelectedItems.Count == 1 &&
                !string.IsNullOrEmpty(docType.TreeViewItems.SelectedItems[0].ID))
            {
                typDokumentuOutID.TextValue = docType.TreeViewItems.SelectedItems[0].ID;
                typDokumentuOutText.TextValue = docType.TreeViewItems.SelectedItems[0].DisplayValue;
            }

            if (docType2 != null && docType2.TreeViewItems != null && docType2.TreeViewItems.SelectedItems != null &&
                 docType2.TreeViewItems.SelectedItems.Count == 1 &&
                !string.IsNullOrEmpty(docType2.TreeViewItems.SelectedItems[0].ID))
            {
                typDokumentuOutID2.TextValue = docType2.TreeViewItems.SelectedItems[0].ID;
                typDokumentuOutText2.TextValue = docType2.TreeViewItems.SelectedItems[0].DisplayValue;
            }

            if (docType3 != null && docType3.TreeViewItems != null && docType3.TreeViewItems.SelectedItems != null &&
                 docType3.TreeViewItems.SelectedItems.Count == 1 &&
                !string.IsNullOrEmpty(docType3.TreeViewItems.SelectedItems[0].ID))
            {
                typDokumentuOutID3.TextValue = docType3.TreeViewItems.SelectedItems[0].ID;
                typDokumentuOutText3.TextValue = docType3.TreeViewItems.SelectedItems[0].DisplayValue;
            }

            if (dovodZastavenia != null && dovodZastavenia.TreeViewItems != null && dovodZastavenia.TreeViewItems.SelectedItems != null &&
                 dovodZastavenia.TreeViewItems.SelectedItems.Count == 1 &&
                !string.IsNullOrEmpty(dovodZastavenia.TreeViewItems.SelectedItems[0].ID))
            {
                dovodZastaveniaOutID.TextValue = dovodZastavenia.TreeViewItems.SelectedItems[0].ID;
                dovodZastaveniaOutText.TextValue = dovodZastavenia.TreeViewItems.SelectedItems[0].DisplayValue;
            }

            //if (docTypeExPrikaz != null && docTypeExPrikaz.TreeViewItems != null && docTypeExPrikaz.TreeViewItems.SelectedItems != null &&
            //     docTypeExPrikaz.TreeViewItems.SelectedItems.Count == 1 &&
            //    !string.IsNullOrEmpty(docTypeExPrikaz.TreeViewItems.SelectedItems[0].ID))
            //{
            //    typDokumentuExPrikazID.TextValue = docTypeExPrikaz.TreeViewItems.SelectedItems[0].ID;
            //    typDokumentuExPrikazText.TextValue = docTypeExPrikaz.TreeViewItems.SelectedItems[0].DisplayValue;
            //}

            if (exekutorOutText != null && exekutor != null && exekutor.TreeViewItems != null && exekutor.TreeViewItems.SelectedItems != null &&
                 exekutor.TreeViewItems.SelectedItems.Count == 1 &&
                !string.IsNullOrEmpty(exekutor.TreeViewItems.SelectedItems[0].ID))
            {
                exekutorOutID.TextValue = exekutor.TreeViewItems.SelectedItems[0].ID;
                exekutorOutText.TextValue = exekutor.TreeViewItems.SelectedItems[0].DisplayValue;
            }

            if (sudOutText != null && sudOutID != null && sud != null && sud.TreeViewItems != null && sud.TreeViewItems.SelectedItems != null &&
                 sud.TreeViewItems.SelectedItems.Count == 1 &&
                !string.IsNullOrEmpty(sud.TreeViewItems.SelectedItems[0].ID))
            {
                sudOutID.TextValue = sud.TreeViewItems.SelectedItems[0].ID;
                sudOutText.TextValue = sud.TreeViewItems.SelectedItems[0].DisplayValue;
            }

            if (danovyUradOutText != null && danovyUradOutID != null && danovyUrad != null && danovyUrad.TreeViewItems != null && danovyUrad.TreeViewItems.SelectedItems != null &&
                 danovyUrad.TreeViewItems.SelectedItems.Count == 1 &&
                !string.IsNullOrEmpty(danovyUrad.TreeViewItems.SelectedItems[0].ID))
            {
                danovyUradOutID.TextValue = danovyUrad.TreeViewItems.SelectedItems[0].ID;
                danovyUradOutText.TextValue = danovyUrad.TreeViewItems.SelectedItems[0].DisplayValue;
            }

            if (exUradOutText != null && exUradOutID != null && exUrad != null && exUrad.TreeViewItems != null && exUrad.TreeViewItems.SelectedItems != null &&
                 exUrad.TreeViewItems.SelectedItems.Count == 1 &&
                !string.IsNullOrEmpty(exUrad.TreeViewItems.SelectedItems[0].ID))
            {
                exUradOutID.TextValue = exUrad.TreeViewItems.SelectedItems[0].ID;
                exUradOutText.TextValue = exUrad.TreeViewItems.SelectedItems[0].DisplayValue;
            }

            if (dodavatelOutText != null && dodavatelOutID != null && dodavatel != null && dodavatel.Items != null && dodavatel.Items.SelectedItems != null &&
                 dodavatel.Items.SelectedItems.Count == 1 &&
                !string.IsNullOrEmpty(dodavatel.Items.SelectedItem.Id))
            {
                dodavatelOutID.TextValue = dodavatel.Items.SelectedItem.Id;
                dodavatelOutText.TextValue = dodavatel.Items.SelectedItem.Text;

                if (dodavatel.Items.SelectedItem.Tag != null)
                {
                    XmlDocument doc = new XmlDocument();
                    doc.LoadXml(dodavatel.Items.SelectedItem.Tag);

                    VendorData data = ObjectSerializer.ObjectSerializer.Load<VendorData>(doc);

                    if (data != null)
                    {
                        TextBoxItemViewModel iban = indexer["IBANout", null] as TextBoxItemViewModel;
                        TextBoxItemViewModel ico = indexer["ICOout", null] as TextBoxItemViewModel;
                        TextBoxItemViewModel dic = indexer["DICout", null] as TextBoxItemViewModel;
                        TextBoxItemViewModel icdph = indexer["ICDPHout", null] as TextBoxItemViewModel;

                        if (iban != null && data.IBAN != null)
                        {
                            iban.TextValue = data.IBAN;
                        }
                        if (ico != null && data.ICO != null)
                        {
                            ico.TextValue = data.ICO;
                        }
                        if (dic != null && data.DIC != null)
                        {
                            dic.TextValue = data.DIC;
                        }
                        if (icdph != null && data.ICDPH != null)
                        {
                            icdph.TextValue = data.ICDPH;
                        }

                        bool found = false;

                        if (exekutorOutID != null && exekutorOutText != null && data.GroupID == "4") // exekutor - dodavatel FA
                        {
                            List<DataRow> exekutorPreFakturu = BatchPlugin.ReadStringTable(
                                "cis_dodavatelia", "nl_partner_id", 50, new List<string>() { "nl_partner_id", "s_partner_nazov", "typ_partnera", "s_ico", "s_ic_dph", "s_dic_2004", "s_kod_banky", "s_bankovy_ucet", "s_iban", "ni_partner_skupina_id" }, string.Format("ni_partner_skupina_id = 54 AND s_ico = '{0}'", data.ICO));

                            if (exekutorPreFakturu != null && exekutorPreFakturu.Count == 1)
                            {
                                found = true;

                                exekutorOutID.TextValue = exekutorPreFakturu[0]["nl_partner_id"];
                                exekutorOutText.TextValue = exekutorPreFakturu[0]["s_partner_nazov"];
                            }
                        }

                        if (!found && data.GroupID == "4")
                        {
                            throw new Exception("Exekútor pre faktúru nebol nájdený");
                        }
                    }
                }
            }

            TextBoxItemViewModel zakladZaD = indexer["ZakladZaD", null] as TextBoxItemViewModel;
            TextBoxItemViewModel zakladZnD = indexer["ZakladZnD", null] as TextBoxItemViewModel;
            TextBoxItemViewModel zakladBez = indexer["ZakladBez", null] as TextBoxItemViewModel;
            TextBoxItemViewModel dPH_ZaD = indexer["DPH_ZaD", null] as TextBoxItemViewModel;
            TextBoxItemViewModel dPH_ZnD = indexer["DPH_ZnD", null] as TextBoxItemViewModel;

            LineItemViewModel vatSummary = indexer["VATSummary", null] as LineItemViewModel;

            if (zakladZaD != null && zakladZnD != null && zakladBez != null && dPH_ZaD != null && dPH_ZnD != null &&
                vatSummary != null)
            {
                DateTimeItemViewModel vatDate = indexer["VATDate", null] as DateTimeItemViewModel;

                Tuple<decimal, decimal, decimal, decimal> sumItem0 = null;
                Tuple<decimal, decimal, decimal, decimal> sumItemZnizenaDan = null;
                Tuple<decimal, decimal, decimal, decimal> sumItemZvysenaDan = null;

                for (int i = 0; i < vatSummary.RowsCount; i++)
                {
                    SelectableItemCollection<ParentItemViewModel> row = vatSummary.GetLine(i);

                    TextBoxItemViewModel sumWithoutVATItem = null;
                    TextBoxItemViewModel vATRateItem = null;
                    TextBoxItemViewModel vATAmountItem = null;
                    TextBoxItemViewModel partialAmountItem = null;

                    foreach (var item in row)
                    {
                        if (item != null && item is TextBoxItemViewModel && item.FieldName == "SumWithoutVAT")
                        {
                            sumWithoutVATItem = item as TextBoxItemViewModel;
                        }

                        if (item != null && item is TextBoxItemViewModel && item.FieldName == "VATRate")
                        {
                            vATRateItem = item as TextBoxItemViewModel;
                        }

                        if (item != null && item is TextBoxItemViewModel && item.FieldName == "VATAmount")
                        {
                            vATAmountItem = item as TextBoxItemViewModel;
                        }

                        if (item != null && item is TextBoxItemViewModel && item.FieldName == "PartialAmount")
                        {
                            partialAmountItem = item as TextBoxItemViewModel;
                        }

                        if (sumWithoutVATItem != null && vATRateItem != null && vATAmountItem != null && partialAmountItem != null)
                        {
                            decimal sumWithoutVAT = 0;
                            decimal vATRate = 0;
                            decimal vATAmount = 0;
                            decimal partialAmount = 0;

                            try
                            {
                                sumWithoutVAT = decimal.Parse(sumWithoutVATItem.TextValue.Replace(",", "."), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);
                                vATRate = decimal.Parse(vATRateItem.TextValue.Replace(",", "."), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);
                                vATAmount = decimal.Parse(vATAmountItem.TextValue.Replace(",", "."), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);
                                partialAmount = decimal.Parse(partialAmountItem.TextValue.Replace(",", "."), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);

                                if (vATRate == 0)
                                {
                                    sumItem0 = new Tuple<decimal, decimal, decimal, decimal>(sumWithoutVAT, vATRate, vATAmount, partialAmount);
                                }

                                if (vATRate == ExekucieBatchPlugin.ConfigurationDataStatic.GetZnizenaDan(vatDate?.Date))
                                {
                                    if (sumItemZnizenaDan != null)
                                    {
                                        throw new Exception("Hodnota čiastkových súm zo zníženo daňou je zadaná viac ako 1-krát!");
                                    }

                                    sumItemZnizenaDan = new Tuple<decimal, decimal, decimal, decimal>(sumWithoutVAT, vATRate, vATAmount, partialAmount);
                                }

                                if (vATRate == ExekucieBatchPlugin.ConfigurationDataStatic.GetZvysenaDan(vatDate?.Date))
                                {
                                    if (sumItemZvysenaDan != null)
                                    {
                                        throw new Exception("Hodnota čiastkových súm zo zvýšenou daňou je zadaná viac ako 1-krát!");
                                    }

                                    sumItemZvysenaDan = new Tuple<decimal, decimal, decimal, decimal>(sumWithoutVAT, vATRate, vATAmount, partialAmount);
                                }
                            }
                            catch (Exception ex)
                            {
                                MainProperties.FormatMessageTextToLog(ex.ToString(), true, true, null, MainProperties.MainPropertiesGlobal.LogDirectory, Environment.UserName, false);
                            }
                        }
                    }

                    if (sumItem0 != null)
                    {
                        zakladBez.TextValue = sumItem0.Item1.ToString();
                    }

                    if (sumItemZnizenaDan != null)
                    {
                        zakladZnD.TextValue = sumItemZnizenaDan.Item1.ToString();
                        dPH_ZnD.TextValue = sumItemZnizenaDan.Item3.ToString();
                    }

                    if (sumItemZvysenaDan != null)
                    {
                        zakladZaD.TextValue = sumItemZvysenaDan.Item1.ToString();
                        dPH_ZaD.TextValue = sumItemZvysenaDan.Item3.ToString();
                    }
                }
            }
        }

        public void OnSave(IndexerViewModel indexer)
        {
            if (enabledInvoicePlugin)
            {
                invoiceDocumentPlugin.OnSave(indexer);
            }
        }

        public void ValidateData(IndexerViewModel indexer)
        {
            //if (enabledInvoicePlugin)
            //{
            //    invoiceDocumentPlugin.ValidateData(indexer);
            //}

            //ValidateInvoiceTotalSum(item);
            LineItemViewModel invoiceItems = indexer["InvoiceLineItems", string.Empty] as LineItemViewModel;

            if (indexer != null && indexer.Name == "Invoices" && invoiceItems != null)
            {
                int precision = 3;
                decimal tolerance = (decimal)0.1;

                GetInvoiceParams(indexer, ref precision, ref tolerance);

                for (int i = 0; i < invoiceItems.RowsCount; i++)
                {
                    SelectableItemCollection<ParentItemViewModel> row = invoiceItems.GetLine(i);

                    ValidateInvoiceRowLineItem(indexer, row, true);

                    ValidateInvoiceLineItemSums(row, precision, tolerance);
                }

                TextBoxItemViewModel totalItem = indexer["TotalSum", null] as TextBoxItemViewModel;
                ValidateInvoiceTotalSum(totalItem, precision, tolerance);
            }

            if (indexer != null && indexer.Name == "Refundacie" && invoiceItems != null)
            {
                int precision = 3;
                decimal tolerance = (decimal)0.1;

                GetInvoiceParams(indexer, ref precision, ref tolerance);

                TextBoxItemViewModel totalItem = indexer["TotalSum", null] as TextBoxItemViewModel;
                ValidateRefundacieTotalSum(totalItem, precision, tolerance);
            }

            if (indexer != null && indexer.Name == "RefundacieSP" && invoiceItems != null)
            {
                int precision = 3;
                decimal tolerance = (decimal)0.1;

                GetInvoiceParams(indexer, ref precision, ref tolerance);

                TextBoxItemViewModel totalItem = indexer["TotalSum", null] as TextBoxItemViewModel;
                ValidateRefundacieTotalSum(totalItem, precision, tolerance);
            }
        }

        public bool ValidateItem(ParentItemViewModel item)
        {
            //if (enabledInvoicePlugin)
            //{
            //    if (item.FieldName != "VizualnaKontrola" && !invoiceDocumentPlugin.ValidateItem(item))
            //    {
            //        return false;
            //    }
            //}

            //if (item.FieldName == "OdPostupcuCheck" && item.IndexerControl != null && DocumentObject.LastLoadedDocumentInfo != null)
            //{
            //    PostupcaModified(item);
            //}

            if (item.FieldName == "InvoiceDocTypeLkp" && item.IndexerControl != null)
            {
                ComboBoxItemViewModel invoiceDocTypeItm = item as ComboBoxItemViewModel;

                bool required = true;
                bool modified = false;

                if (invoiceDocTypeItm != null && invoiceDocTypeItm.Items.SelectedItem != null && invoiceDocTypeItm.Items.SelectedItem.Id == "1")
                {
                    // danove doklady

                    required = false;
                }

                TextBoxItemViewModel invNum = item.IndexerControl["Invoicenumber", null] as TextBoxItemViewModel;

                if (invNum != null)
                {
                    if (invNum.Required != required)
                    {
                        modified = true;
                    }

                    invNum.Required = required;
                }

                TextBoxItemViewModel vs = item.IndexerControl["VariabileSymbol", null] as TextBoxItemViewModel;

                if (vs != null)
                {
                    vs.Required = required;
                }


                TextBoxItemViewModel dic = item.IndexerControl["DICDodavatel", string.Empty] as TextBoxItemViewModel;

                if (dic != null)
                {
                    dic.Required = required;
                }

                TextBoxItemViewModel iban = item.IndexerControl["IBAN", null] as TextBoxItemViewModel;

                if (item.IndexerControl.Name != "Refundacie" && item.IndexerControl.Name != "RefundacieSP")
                {
                    if (iban != null)
                    {
                        iban.Required = required;
                    }
                }

                if (modified)
                {
                    if (invNum != null)
                    {
                        invNum.TextValue = invNum.TextValue;
                    }

                    if (vs != null)
                    {
                        vs.TextValue = vs.TextValue;
                    }

                    if (iban != null)
                    {
                        iban.TextValue = iban.TextValue;
                    }
                }
            }

            if (item is DateTimeItemViewModel)
            {
                DateTimeItemViewModel date = item as DateTimeItemViewModel;

                if (date.Date.HasValue &&
                    (date.Date.Value <= new DateTime(1900, 1, 1) || date.Date.Value >= new DateTime(2100, 1, 1)))
                {
                    date.ErrorMessageProperty = "Dátum je mimo povoleného rozsahu!";
                    return false;
                }
            }

            if (item.FieldName == "SearchByDlznikCol")
            {
                LineItemViewModel invoiceItems = item.IndexerControl["InvoiceLineItems", string.Empty] as LineItemViewModel;
                if (invoiceItems != null)
                {
                    int rowIndex = invoiceItems.GetRowIndex(item);

                    if (rowIndex >= 0)
                    {
                        SelectableItemCollection<ParentItemViewModel> row = invoiceItems.GetLine(rowIndex);

                        ComboBoxItemViewModel type = row[2] as ComboBoxItemViewModel;
                        TextBoxItemViewModel search = row[3] as TextBoxItemViewModel;

                        if (search != null && type != null && type.Items.SelectedItem != null && !string.IsNullOrEmpty(type.Items.SelectedItem.Id))
                        {
                            if (type.Items.SelectedItem.Id == "Name")
                            {
                                search.TextValue = search.Tag1;
                            }

                            if (type.Items.SelectedItem.Id == "ICO")
                            {
                                search.TextValue = search.Tag2;
                            }

                            if (type.Items.SelectedItem.Id == "RC")
                            {
                                search.TextValue = search.Tag3;
                            }
                        }
                    }
                }
            }

            if (item.FieldName == "ExCol" || item.FieldName == "ErCol")
            {
                ValidateInvoiceRowLineItem(item, true);
            }

            if (item.IndexerControl != null && item.IndexerControl.Name == "Invoices")
            {
                if (item.FieldName == "WithoutVATCol" || item.FieldName == "VATRateCol" || item.FieldName == "VAT" || item.FieldName == "SumWithVATCol")
                {
                    ValidateInvoiceLineItemSums(item);

                    int precision = 3;
                    decimal tolerance = (decimal)0.1;

                    GetInvoiceParams(item.IndexerControl, ref precision, ref tolerance);

                    if (modified)
                    {
                        TextBoxItemViewModel totalItem = item.IndexerControl["TotalSum", null] as TextBoxItemViewModel;
                        ValidateInvoiceTotalSum(totalItem, precision, tolerance);
                    }
                }

                if (item.FieldName == "TotalSum")
                {
                    int precision = 3;
                    decimal tolerance = (decimal)0.1;

                    GetInvoiceParams(item.IndexerControl, ref precision, ref tolerance);

                    //if (string.IsNullOrEmpty(item.DisplayErrorMessage))
                    {
                        ValidateInvoiceTotalSum(item, precision, tolerance);
                    }
                }
            }

            if (item.IndexerControl != null && item.IndexerControl.Name == "Refundacie")
            {
                if (item.FieldName == "TotalSum")
                {
                    int precision = 3;
                    decimal tolerance = (decimal)0.1;

                    GetInvoiceParams(item.IndexerControl, ref precision, ref tolerance);

                    ValidateRefundacieTotalSum(item, precision, tolerance);
                }
            }

            if (item.IndexerControl != null && item.IndexerControl.Name == "RefundacieSP")
            {
                if (item.FieldName == "TotalSum")
                {
                    int precision = 3;
                    decimal tolerance = (decimal)0.1;

                    GetInvoiceParams(item.IndexerControl, ref precision, ref tolerance);

                    ValidateRefundacieTotalSum(item, precision, tolerance);
                }
            }

            if (item.FieldName == "TrovyStarejExekucie")
            {
                decimal val = -1;

                TextBoxItemViewModel itm = item as TextBoxItemViewModel;

                itm.ErrorMessageProperty = "Hodnoty poľa môžu nadobúdať hodnoty: 0, 35 a 42";

                bool ok = false;

                if (itm == null || decimal.TryParse(itm.TextValue.Replace(',', '.'), NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out val))
                {
                    if (val == 0 || val == 35 || val == 42)
                    {
                        ok = true;
                    }
                }

                return ok;
            }

            if (item.FieldName == "IBAN" || item.FieldName == "UcetExekutora")
            {
                TextBoxItemViewModel iban = item as TextBoxItemViewModel;

                if (iban != null && !string.IsNullOrEmpty(iban.TextValue) && !CheckIBANNumber(iban.TextValue.Replace(" ", "")))
                {
                    iban.ErrorMessageProperty = "Pole nespĺňa validačné kontroly!";

                    return false;
                }
            }

            //if (item.FieldName == "ICDPHOdberatela" || item.FieldName == "ICOOdberatela" || item.FieldName == "DICOdberatela")
            //{
            //    TextBoxItemViewModel icoDPH = item.IndexerControl["ICDPHOdberatela", string.Empty] as TextBoxItemViewModel;
            //    TextBoxItemViewModel ico = item.IndexerControl["ICOOdberatela", string.Empty] as TextBoxItemViewModel;
            //    TextBoxItemViewModel dic = item.IndexerControl["DICOdberatela", string.Empty] as TextBoxItemViewModel;                

            //    if( icoDPH != null && ico != null && dic != null )
            //    {
            //        if( string.IsNullOrEmpty(icoDPH.TextValue) && string.IsNullOrEmpty(ico.TextValue) && string.IsNullOrEmpty(dic.TextValue))
            //        {
            //            item.ErrorMessageProperty = "Nie je vyplnené IČ DPH, IČO a ani DIČ!";

            //            return false;
            //        }
            //    }
            //}

            //if (item.FieldName == "ICDPHDodavatel" || item.FieldName == "ICODodavatel" || item.FieldName == "DICDodavatel")
            //{
            //    TextBoxItemViewModel icoDPH = item.IndexerControl["ICDPHDodavatel", string.Empty] as TextBoxItemViewModel;
            //    TextBoxItemViewModel ico = item.IndexerControl["ICODodavatel", string.Empty] as TextBoxItemViewModel;
            //    TextBoxItemViewModel dic = item.IndexerControl["DICDodavatel", string.Empty] as TextBoxItemViewModel;

            //    if (icoDPH != null && ico != null && dic != null)
            //    {
            //        if (string.IsNullOrEmpty(icoDPH.TextValue) && string.IsNullOrEmpty(ico.TextValue) && string.IsNullOrEmpty(dic.TextValue))
            //        {
            //            item.ErrorMessageProperty = "Nie je vyplnené IČ DPH, IČO a ani DIČ!";

            //            return false;
            //        }
            //    }
            //}

            modified = false;

            return true;
        }

        private void PostupcaModified(ParentItemViewModel item)
        {
            if (item == null || item.IndexerControl == null)
            {
                return;
            }

            ComboBoxItemViewModel odPostupcuCheck = item as ComboBoxItemViewModel;

            DocumentInfo docInfo = DocumentObject.LastLoadedDocumentInfo;

            if (odPostupcuCheck != null)
            {
                string skupinaID = odPostupcuCheck.Tag1;

                if (string.IsNullOrEmpty(skupinaID))
                {
                    skupinaID = "0";

                    odPostupcuCheck.Tag1 = skupinaID;
                }

                List<DataRow> currentDoctypes = null;

                bool isChecked = odPostupcuCheck != null && odPostupcuCheck.Items != null && odPostupcuCheck.Items.SelectedItem != null && odPostupcuCheck.Items.SelectedItem.Id == "1";

                if (!isChecked && skupinaID == "1")
                {
                    // zmena na standardne dokumenty
                    odPostupcuCheck.Tag1 = "0";

                    currentDoctypes = documentTypes;
                }

                if (isChecked && skupinaID == "0")
                {
                    // zmena na dokumenty od postupcu

                    odPostupcuCheck.Tag1 = "1";

                    currentDoctypes = documentTypesPostupcovia;
                }

                if (currentDoctypes != null)
                {
                    DataRow poleVecData = null;

                    XmlNode extData = docInfo.Pages[0].ExtendedNode;

                    if (extData.Attributes["InputMetadata"] != null && extData.Attributes["InputMetadata"].Value != null)
                    {
                        try
                        {
                            string metadataString = extData.Attributes["InputMetadata"].Value;

                            if (!string.IsNullOrEmpty(metadataString))
                            {
                                XmlDocument xmlDoc = new XmlDocument();
                                xmlDoc.LoadXml(metadataString);

                                ScanObjectInputMetadata metadata = ObjectSerializer.ObjectSerializer.Load<ScanObjectInputMetadata>(xmlDoc);

                                try
                                {
                                    string poleVEC = metadata != null && metadata["FormSubject"] != null && metadata["FormSubject"].Value != null && !string.IsNullOrEmpty(metadata["FormSubject"].Value.ToString()) ? metadata["FormSubject"].Value.ToString() : "";

                                    poleVecData = ParsePoleVEC(poleVEC);

                                    if (poleVecData == null || poleVecData.Cells == null || poleVecData.Cells.Count == 0)
                                    {
                                        poleVEC = metadata != null && metadata["ContainerMessageSubject"] != null && metadata["ContainerMessageSubject"].Value != null && !string.IsNullOrEmpty(metadata["ContainerMessageSubject"].Value.ToString()) ? metadata["ContainerMessageSubject"].Value.ToString() : "";

                                        poleVecData = ParsePoleVEC(poleVEC);
                                    }
                                }
                                catch (Exception ex)
                                {
                                    MainProperties.FormatMessageTextToLog(ex.ToString(), true, true, null, MainProperties.MainPropertiesGlobal.LogDirectory, Environment.UserName, false);
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            MainProperties.FormatMessageTextToLog(ex.ToString(), true, true, null, MainProperties.MainPropertiesGlobal.LogDirectory, Environment.UserName, false);
                        }
                    }

                    if (item.IndexerControl["DocumentType", null] != null)
                    {
                        HierarchicalComboBoxItemViewModel documentType = item.IndexerControl["DocumentType", null] as HierarchicalComboBoxItemViewModel;

                        if (documentType != null)
                        {
                            documentType.TreeViewItems.SelectionChanged -= DocumentType_SelectionChanged;
                            item.IndexerControl.ControlItems.Remove(documentType);
                        }
                    }

                    if (item.IndexerControl["DocumentType2", null] != null)
                    {
                        item.IndexerControl.ControlItems.Remove(item.IndexerControl["DocumentType2", null]);
                    }

                    if (item.IndexerControl["DocumentType3", null] != null)
                    {
                        item.IndexerControl.ControlItems.Remove(item.IndexerControl["DocumentType3", null]);
                    }

                    CreateAndSetDocumentTypeItem(item.IndexerControl, docInfo, poleVecData, GetSubDocumentTypes(item.IndexerControl));

                    HierarchicalComboBoxItemViewModel newDocumentType = item.IndexerControl["DocumentType", null] as HierarchicalComboBoxItemViewModel;

                    if (newDocumentType != null)
                    {
                        newDocumentType.TreeViewItems.SelectionChanged += DocumentType_SelectionChanged;
                    }
                }
            }
        }

        private void ValidateInvoiceTotalSum(ParentItemViewModel totalSumItem, int precision, decimal tolerance)
        {
            if (totalSumItem.IndexerControl != null && totalSumItem.IndexerControl.Name != "Invoices")
            {
                return;
            }

            TextBoxItemViewModel totalItem = totalSumItem as TextBoxItemViewModel;
            LineItemViewModel invoiceItems = totalSumItem.IndexerControl["InvoiceLineItems", string.Empty] as LineItemViewModel;

            if (totalItem == null || invoiceItems == null)
            {
                if (totalItem != null)
                {
                    totalItem.SetErrorFromPlugin(null, this);
                }
                return;
            }

            decimal totalSumItemValue = 0;

            if (!decimal.TryParse(totalItem.TextValue.Replace(',', '.'), NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out totalSumItemValue))
            {
                if (totalItem != null)
                {
                    //totalItem.SetErrorFromPlugin(null, this);
                }
                return;
            }

            if (totalSumItemValue == 0)
            {
                totalItem.SetErrorFromPlugin("Celková suma nemôže byť nulová!", this);

                return;
            }

            int rowsCount = invoiceItems.RowsCount;

            decimal totalSumCounted = 0;

            for (int i = 0; i < rowsCount; i++)
            {
                SelectableItemCollection<ParentItemViewModel> row = invoiceItems.GetLine(i);

                decimal withoutVatVal = 0;
                decimal vatRateVal = 0;
                decimal vatAmountVal = 0;
                decimal amountVal = 0;
                TextBoxItemViewModel amountItem = null;

                //ComboBoxItemViewModel mappedDlznikCol = row[4] as ComboBoxItemViewModel;

                //if( mappedDlznikCol != null && mappedDlznikCol.Items != null && mappedDlznikCol.Items.SelectedItem != null && !string.IsNullOrEmpty(mappedDlznikCol.Items.SelectedItem.Id))
                //{

                //}

                if (GetSumsFromInvoiceLineItem(row, ref withoutVatVal, ref vatRateVal, ref vatAmountVal, ref amountVal, out amountItem))
                {
                    totalSumCounted += withoutVatVal + vatAmountVal;
                }
            }

            if (totalSumItemValue - tolerance > totalSumCounted || totalSumItemValue + tolerance < totalSumCounted)
            {
                totalItem.SetErrorFromPlugin("Celková suma nesúhlasí s vypočítanou hodnotou: " + totalSumCounted.ToString("0.00"), this);
            }
            else
            {
                totalItem.SetErrorFromPlugin(null, this);
            }
        }

        private void ValidateRefundacieTotalSum(ParentItemViewModel totalSumItem, int precision, decimal tolerance)
        {
            if (totalSumItem.IndexerControl != null &&
                totalSumItem.IndexerControl.Name != "Refundacie" &&
                totalSumItem.IndexerControl.Name != "RefundacieSP")
            {
                return;
            }

            TextBoxItemViewModel totalItem = totalSumItem as TextBoxItemViewModel;
            LineItemViewModel invoiceItems = totalSumItem.IndexerControl["InvoiceLineItems", string.Empty] as LineItemViewModel;

            if (totalItem == null || invoiceItems == null)
            {
                if (totalItem != null)
                {
                    totalItem.SetErrorFromPlugin(null, this);
                }
                return;
            }

            decimal totalSumItemValue = 0;

            if (!decimal.TryParse(totalItem.TextValue.Replace(',', '.'), NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out totalSumItemValue))
            {
                if (totalItem != null)
                {
                    totalItem.SetErrorFromPlugin(null, this);
                }
                return;
            }

            if (totalSumItemValue == 0)
            {
                totalItem.SetErrorFromPlugin("Celková suma nemôže byť nulová!", this);

                return;
            }

            int rowsCount = invoiceItems.RowsCount;

            decimal totalSumCounted = 0;

            for (int i = 0; i < rowsCount; i++)
            {
                SelectableItemCollection<ParentItemViewModel> row = invoiceItems.GetLine(i);

                TextBoxItemViewModel amountItem = null;

                foreach (var item in row)
                {
                    if (item.FieldName != "SumWithVATCol")
                    {
                        continue;
                    }

                    amountItem = item as TextBoxItemViewModel;

                    decimal amount = 0;

                    if (decimal.TryParse(amountItem.TextValue.Replace(',', '.'), NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out amount))
                    {
                        totalSumCounted += amount;
                    }
                }
            }

            if (totalSumItemValue - tolerance > totalSumCounted || totalSumItemValue + tolerance < totalSumCounted)
            {
                totalItem.SetErrorFromPlugin("Celková suma nesúhlasí s vypočítanou hodnotou: " + totalSumCounted.ToString("0.00"), this);
            }
            else
            {
                totalItem.SetErrorFromPlugin(null, this);
            }
        }

        private void ValidateInvoiceLineItemSums(SelectableItemCollection<ParentItemViewModel> row, int precision, decimal tolerance)
        {
            TextBoxItemViewModel amountItem = null;
            bool errorSet = false;

            decimal withoutVatVal = 0;
            decimal vatRateVal = 0;
            decimal vatAmountVal = 0;
            decimal amountVal = 0;

            if (GetSumsFromInvoiceLineItem(row, ref withoutVatVal, ref vatRateVal, ref vatAmountVal, ref amountVal, out amountItem))
            {
                if (amountVal == 0)
                {
                    amountItem.SetErrorFromPlugin("Suma s DPH nemôže byť nulová!", this);
                    errorSet = true;
                }
                else
                {
                    decimal countedAmount = withoutVatVal + Math.Round(withoutVatVal * (decimal)(vatRateVal / 100), precision);

                    if (amountVal - tolerance > countedAmount || amountVal + tolerance < countedAmount)
                    {
                        if (amountItem != null)
                        {
                            amountItem.SetErrorFromPlugin("Suma s DPH nesúhlasí s vypočítanou hodnotou: " + countedAmount.ToString("0.00"), this);
                            errorSet = true;
                        }
                    }
                }
            }

            if (amountItem != null && !errorSet)
            {
                amountItem.SetErrorFromPlugin(null, this);
            }
        }

        private void ValidateInvoiceLineItemSums(ParentItemViewModel item)
        {
            LineItemViewModel invoiceItems = item.IndexerControl["InvoiceLineItems", string.Empty] as LineItemViewModel;
            if (invoiceItems != null)
            {
                int rowIndex = invoiceItems.GetRowIndex(item);

                int precision = 3;
                decimal tolerance = (decimal)0.1;

                GetInvoiceParams(item.IndexerControl, ref precision, ref tolerance);

                if (rowIndex >= 0)
                {
                    SelectableItemCollection<ParentItemViewModel> row = invoiceItems.GetLine(rowIndex);

                    ValidateInvoiceLineItemSums(row, precision, tolerance);
                }
            }
        }

        private static void GetInvoiceParams(IndexerViewModel indexer, ref int precision, ref decimal tolerance)
        {
            Dictionary<string, Gradient.Invoice.Validation.Plugin.Data.ConfigurationData> confs = Gradient.Invoice.Validation.Plugin.BatchPlugin.Configurations;

            if (confs != null && indexer != null && indexer.DocumentObjectInterface != null &&
                Indexer.GScanExtension.DocumentObject.LastUsedBatch != null && confs.ContainsKey(Indexer.GScanExtension.DocumentObject.LastUsedBatch.ToUpper()))
            {
                Gradient.Invoice.Validation.Plugin.Data.ConfigurationData conf = confs[Indexer.GScanExtension.DocumentObject.LastUsedBatch.ToUpper()];

                precision = conf.DecimalPlaces;
                tolerance = conf.Tolerance;
            }
        }

        private static bool GetSumsFromInvoiceLineItem(SelectableItemCollection<ParentItemViewModel> row, ref decimal withoutVatVal, ref decimal vatRateVal, ref decimal vatAmountVal, ref decimal amountVal, out TextBoxItemViewModel amountItem)
        {
            TextBoxItemViewModel withoutVat = null;
            TextBoxItemViewModel vatRate = null;
            TextBoxItemViewModel vatItem = null;
            amountItem = null;

            withoutVat = row[7] as TextBoxItemViewModel;
            vatRate = row[8] as TextBoxItemViewModel;
            vatItem = row[9] as TextBoxItemViewModel;

            if (row.Count < 11)
            {
                return false;
            }

            amountItem = row[10] as TextBoxItemViewModel;

            if (withoutVat != null && vatRate != null && vatItem != null && amountItem != null)
            {
                if (!decimal.TryParse(withoutVat.TextValue.Replace(',', '.'), NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out withoutVatVal) ||
                   !decimal.TryParse(vatRate.TextValue.Replace(',', '.'), NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out vatRateVal) ||
                   !decimal.TryParse(vatItem.TextValue.Replace(',', '.'), NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out vatAmountVal) ||
                   !decimal.TryParse(amountItem.TextValue.Replace(',', '.'), NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out amountVal))
                {
                    withoutVatVal = 0;
                    vatRateVal = 0;
                    vatAmountVal = 0;
                    amountVal = 0;
                }
                else
                {
                    return true;
                }
            }

            return false;
        }

        private static void ValidateInvoiceRowLineItem(IndexerViewModel indexer, SelectableItemCollection<ParentItemViewModel> row, bool ignoreValidateData)
        {
            bool rowIsRequired = false;

            foreach (var col in row)
            {
                if (col.FieldName == "ExCol" || col.FieldName == "ErCol")
                {
                    TextBoxItemViewModel exEr = col as TextBoxItemViewModel;

                    if (!string.IsNullOrEmpty(exEr.TextValue))
                    {
                        rowIsRequired = true;
                        break;
                    }
                }
            }

            bool modified = false;

            //foreach (var col in row)
            //{
            //    if (col.FieldName == "MappedDlznikCol" ||
            //        col.FieldName == "DlznikDruhCol" ||
            //        col.FieldName == "WithoutVATCol" ||
            //        col.FieldName == "VATRateCol" ||
            //        col.FieldName == "VAT" ||
            //        col.FieldName == "SumWithVATCol")
            //    {
            //        if (col.Required != rowIsRequired)
            //        {
            //            modified = true;
            //            col.Required = rowIsRequired;
            //        }                    
            //    }
            //}


            if (row.Count < 11)
                return;

            if (row[4].Required != rowIsRequired)
            {
                modified = true;
                row[4].Required = rowIsRequired;
            }

            if (row[5].Required != rowIsRequired)
            {
                modified = true;
                row[5].Required = rowIsRequired;
            }

            if (indexer.Name == "Invoices")
            {
                if (row[7].Required != rowIsRequired)
                {
                    modified = true;
                    row[7].Required = rowIsRequired;
                }

                if (row[8].Required != rowIsRequired)
                {
                    modified = true;
                    row[8].Required = rowIsRequired;
                }

                if (row[9].Required != rowIsRequired)
                {
                    modified = true;
                    row[9].Required = rowIsRequired;
                }

                if (row[10].Required != rowIsRequired)
                {
                    modified = true;
                    row[10].Required = rowIsRequired;
                }
            }

            if (modified && !ignoreValidateData)
            {
                indexer.ValidateData(false);
            }
        }

        private static void ValidateInvoiceRowLineItem(ParentItemViewModel item, bool ignoreValidateData)
        {
            LineItemViewModel invoiceItems = item.IndexerControl["InvoiceLineItems", string.Empty] as LineItemViewModel;
            if (invoiceItems != null)
            {
                int rowIndex = invoiceItems.GetRowIndex(item);

                if (rowIndex >= 0)
                {
                    SelectableItemCollection<ParentItemViewModel> row = invoiceItems.GetLine(rowIndex);

                    ValidateInvoiceRowLineItem(item.IndexerControl, row, ignoreValidateData);
                }
            }
        }

        private static void CreateConvertTable()
        {
            ibanConvertTable = new Hashtable();

            ibanConvertTable.Add('A', (string)"10");
            ibanConvertTable.Add('B', (string)"11");
            ibanConvertTable.Add('C', (string)"12");
            ibanConvertTable.Add('D', (string)"13");
            ibanConvertTable.Add('E', (string)"14");
            ibanConvertTable.Add('F', (string)"15");
            ibanConvertTable.Add('G', (string)"16");
            ibanConvertTable.Add('H', (string)"17");

            ibanConvertTable.Add('I', (string)"18");
            ibanConvertTable.Add('J', (string)"19");
            ibanConvertTable.Add('K', (string)"20");
            ibanConvertTable.Add('L', (string)"21");
            ibanConvertTable.Add('M', (string)"22");
            ibanConvertTable.Add('N', (string)"23");
            ibanConvertTable.Add('O', (string)"24");
            ibanConvertTable.Add('P', (string)"25");

            ibanConvertTable.Add('Q', (string)"26");
            ibanConvertTable.Add('R', (string)"27");
            ibanConvertTable.Add('S', (string)"28");
            ibanConvertTable.Add('T', (string)"29");
            ibanConvertTable.Add('U', (string)"30");
            ibanConvertTable.Add('V', (string)"31");
            ibanConvertTable.Add('W', (string)"32");
            ibanConvertTable.Add('X', (string)"33");

            ibanConvertTable.Add('Y', (string)"34");
            ibanConvertTable.Add('Z', (string)"35");
        }

        public static bool CheckIBANNumber(string iban)
        {
            if (iban.Length < 6)
            {
                return false;
            }

            string ibanNew = iban.Substring(4).ToUpper() + iban.Substring(0, 4).ToUpper();

            System.Text.StringBuilder strBuilder = new System.Text.StringBuilder("", 80);

            if (ibanConvertTable == null)
            {
                CreateConvertTable();
            }

            for (int i = 0; i < ibanNew.Length; i++)
            {
                if (!(char.IsDigit(ibanNew[i]) || ibanConvertTable.Contains(ibanNew[i])))
                    return false;

                if (ibanConvertTable.Contains(ibanNew[i]))
                    strBuilder.Append(ibanConvertTable[ibanNew[i]]);
                else
                    strBuilder.Append(ibanNew[i]);
            }

            string convertedIban = strBuilder.ToString();

            long mod = 0;
            string part = "";

            while (convertedIban.Length > 10)
            {
                part = convertedIban.Substring(0, 10);
                mod = long.Parse(part) % 97;
                if (mod == 0)
                    convertedIban = convertedIban.Substring(10);
                else
                    convertedIban = mod.ToString() + convertedIban.Substring(10);
            }

            mod = long.Parse(convertedIban) % 97;

            if (mod != 1)
                return false;

            return true;
        }

        #region pole VEC

        public static bool BirthDateAndRCValidated(DataRow row)
        {
            if (!string.IsNullOrEmpty(row["POVINNY_RC"]) || !string.IsNullOrEmpty(row["POVINNY_DAT_NAR"]))
            {
                if (string.IsNullOrEmpty(row["POVINNY_RC"]) && !string.IsNullOrEmpty(row["POVINNY_DAT_NAR"]))
                {
                    return true;
                }

                if (!string.IsNullOrEmpty(row["POVINNY_RC"]) && string.IsNullOrEmpty(row["POVINNY_DAT_NAR"]))
                {
                    return true;
                }

                DateTime birthDate = DateTime.Parse(row["POVINNY_DAT_NAR"], CultureInfo.InvariantCulture);
                string rc = row["POVINNY_RC"];

                if (rc.Length > 6)
                {
                    string dayStr = rc.Substring(4, 2);
                    string monthStr = rc.Substring(2, 2);
                    string yearStr = rc.Substring(0, 2);

                    int day = 0;
                    int month = 0;
                    int year = 0;

                    if (int.TryParse(dayStr, out day) && int.TryParse(monthStr, out month) && int.TryParse(yearStr, out year))
                    {
                        if (month > 50)
                        {
                            month = month - 50;
                        }

                        if (day == birthDate.Day && month == birthDate.Month && year == birthDate.Year % 100)
                        {
                            return true;
                        }
                    }
                }

                return false;
            }
            else
            {
                return false;
            }
        }

        static List<string> prefixes = new List<string>()
            {
                "TYPFORM",
                "VS" ,
                "ICO",
                "CISLOEK",
                "SPISZNACKA",
                "ICS",
                "POVINNY",
                "DOVODZASTAVENIA",
                "DATUMPOVERENIA" ,
                "DATUMVYSTAVENIA",
                "DATUMPLNENIA"
            };

        public static DataRow ParsePoleVEC(string poleVEC)
        {
            string[] cells = poleVEC.Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries);

            DataRow row = new DataRow();

            if (cells != null && cells.Length > 0)
            {
                foreach (var cell in cells)
                {
                    foreach (var prefix in prefixes)
                    {
                        if (cell.ToUpper().StartsWith(prefix))
                        {
                            string val = cell.Substring(prefix.Length).Trim().TrimStart(':').Trim();

                            if (prefix == "POVINNY")
                            {
                                row.Columns.Add("POVINNY_TEXT");
                                row.Cells.Add(val);

                                if (CheckBirthNumber(val.Replace("/", "")))
                                {
                                    row.Columns.Add("POVINNY_RC");
                                    row.Cells.Add(val);
                                }
                                else
                                {
                                    if (CheckICO(val.Replace(" ", "")))
                                    {
                                        row.Columns.Add("POVINNY_ICO");
                                        row.Cells.Add(val.Replace(" ", ""));
                                    }
                                    else
                                    {
                                        string[] parts = val.Split('/');

                                        if (parts.Length > 1)
                                        {
                                            for (int i = 0; i < parts.Length; i++)
                                            {
                                                if (parts[i].Length == 6 && i < parts.Length - 1)
                                                {
                                                    string rc = parts[i] + parts[i + 1];

                                                    if (!row.Columns.Contains("POVINNY_RC") && CheckBirthNumber(rc))
                                                    {
                                                        row.Columns.Add("POVINNY_RC");
                                                        row.Cells.Add(rc);
                                                    }
                                                }

                                                if (parts[i].Length == 8)
                                                {
                                                    if (!row.Columns.Contains("POVINNY_ICO") && CheckICO(parts[i].Replace(" ", "")))
                                                    {
                                                        row.Columns.Add("POVINNY_ICO");
                                                        row.Cells.Add(parts[i].Replace(" ", ""));
                                                    }
                                                }

                                                string[] partsDate = parts[i].Split('.');

                                                if (partsDate.Length == 3)
                                                {
                                                    int day = 0;
                                                    int month = 0;
                                                    int year = 0;

                                                    if (int.TryParse(partsDate[0], out day) && int.TryParse(partsDate[1], out month) && int.TryParse(partsDate[2], out year))
                                                    {
                                                        if (day > 0 && day < 32 && month > 0 && month < 13 && year > 1900 && year < DateTime.Today.Year)
                                                        {
                                                            try
                                                            {
                                                                DateTime date = new DateTime(year, month, day);

                                                                row.Columns.Add("POVINNY_DAT_NAR");
                                                                row.Cells.Add(date.ToString(CultureInfo.InvariantCulture));
                                                            }
                                                            catch
                                                            {

                                                            }
                                                        }
                                                    }
                                                }
                                            }
                                        }
                                        else
                                        {
                                            string[] partsDateMain = val.Split('.');

                                            if (partsDateMain.Length == 3)
                                            {
                                                int day = 0;
                                                int month = 0;
                                                int year = 0;

                                                if (int.TryParse(partsDateMain[0], out day) && int.TryParse(partsDateMain[1], out month) && int.TryParse(partsDateMain[2], out year))
                                                {
                                                    if (day > 0 && day < 32 && month > 0 && month < 13 && year > 1900 && year < DateTime.Today.Year)
                                                    {
                                                        try
                                                        {
                                                            DateTime date = new DateTime(year, month, day);

                                                            row.Columns.Add("POVINNY_DAT_NAR");
                                                            row.Cells.Add(date.ToString(CultureInfo.InvariantCulture));
                                                        }
                                                        catch
                                                        {

                                                        }
                                                    }
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                            else
                            {
                                if (prefix == "CISLOEK")
                                {
                                    row.Columns.Add("EX");
                                    row.Cells.Add(val.Replace(" ", ""));
                                }
                                else
                                {
                                    if (prefix == "SPISZNACKA")
                                    {
                                        row.Columns.Add("ER");
                                        row.Cells.Add(val);
                                    }
                                    else
                                    {
                                        row.Columns.Add(prefix);
                                        row.Cells.Add(val.Replace(" ", ""));
                                    }
                                }
                            }
                        }
                    }
                }
            }

            return row;
        }

        public static bool CheckBirthNumber(string birthNumber)
        {
            try
            {
                string[] parts = birthNumber.Split('/');

                if (parts.Length > 2)
                {
                    return false;
                }

                if (parts.Length == 2 && parts[0].Length != 6)
                {
                    return false;
                }

                if (parts.Length == 2)
                {
                    birthNumber = parts[0] + parts[1];
                }

                if (birthNumber.Length != 9 && birthNumber.Length != 10)
                {
                    return false;
                }

                Decimal rcNum;

                if (birthNumber.Length == 9)
                {
                    rcNum = Decimal.Parse(birthNumber);

                    return true;
                }

                rcNum = Decimal.Parse(birthNumber.Substring(0, birthNumber.Length - 1));
                Decimal rest = rcNum % 11;
                Decimal lastChar = Decimal.Parse(birthNumber.Substring(birthNumber.Length - 1, 1));

                if (rest == 10)
                    rest = 0;

                if (rest != lastChar)
                {
                    return false;
                }
            }
            catch
            {
                return false;
            }

            return true;
        }

        public static bool CheckICO(string val)
        {
            try
            {
                long sum = 0;

                if (val.Length != 8)
                    return false;

                for (int i = 0; i < val.Length - 1; i++)
                {
                    if (val[i] >= '0' && val[i] <= '9')
                    {
                        sum += (8 - i) * (long)((char)val[i] - (char)'0');
                    }
                    else
                        return false;
                }

                if (val[7] < '0' || val[7] > '9')
                    return false;

                //////////// ??????????????????? //////////////////// 41309821 41063121
                ///
                if (sum % 11 == 0)
                    return true;

                //////////// ??????????????????? //////////////////// 41309821 41063121


                if (val[7] == '0')
                    sum += 10;
                else
                    sum += (long)((char)val[7] - (char)'0');

                if (sum == 0)
                    return false;

                if (sum % 11 == 0)
                    return true;
                else
                {
                    return false;
                }
            }
            catch
            {
                return false;
            }
        }

        #endregion

        private static void ModifyBatchDocuments(IBatchObjectInterface batchObject, FullBatchInfo batchInfo, DocumentInfo documentInfo)
        {
            if (documentInfo.Pages.Count < 2)
            {
                MyMessageBox.Show("Dokument má iba 1 stranu, nie je ho možné rozdeliť!", "GScan", true);
                return;
            }

            BatchEditorViewModel viewModel = new BatchEditorViewModel();
            BatchEditorView dlg = new BatchEditorView();

            viewModel.Documents = new ObservableCollection<GScanPreviewDocument>();

            GScanPreviewDocument doc = new GScanPreviewDocument();

            viewModel.Documents.Add(doc);

            string batchPath = Path.Combine(batchInfo.BatchesPath, batchInfo.BatchName);

            for (int j = 0; j < documentInfo.Pages.Count; j++)
            {
                PageInfo pageInfo = documentInfo.Pages[j];

                GScanPreviewPage page = null;

                try
                {
                    page = new GScanPreviewPage(Dispatcher.CurrentDispatcher);

                    page.DocumentName = documentInfo.Name;

                    page.PageId = j + 1;
                    page.PagesCount = documentInfo.Pages.Count;
                    page.PageInfo = pageInfo;

                    page.GenerateThumbnailData = true;

                    doc.Pages.Add(page);

                    if (j == documentInfo.Pages.Count - 1)
                    {
                        page.LastPage = true;
                    }

                    page.IsFirstPage = (j == 0);
                }
                catch
                {
                    page.Dispose();
                    throw;
                }
            }

            viewModel.UpdateDocumentsZoomFactor();

            dlg.DataContext = viewModel;

            bool? ret = dlg.ShowDialog();

            int documentIndex = 0;

            List<OCRObject> ocrObjectsForDoc = null;
            string recoPath = OCRObject.GetRecoResultDataFilePath(documentInfo);

            if (ret != null && ret.Value)
            {
                bool repeat = true;
                bool docModified = false;

                while (repeat)
                {
                    repeat = false;

                    for (int i = 1; i < doc.Pages.Count; i++)
                    {
                        if (doc.Pages[i].IsFirstPage)
                        {
                            if (ocrObjectsForDoc == null)
                            {
                                ocrObjectsForDoc = OCRObject.LoadResultDataForDocument(recoPath);
                            }

                            CreateNewDocument(documentInfo, doc, ocrObjectsForDoc, i - 1, documentIndex++, batchPath);
                            repeat = true;
                            docModified = true;
                            break;
                        }
                    }
                }

                if (docModified)
                {
                    if (ocrObjectsForDoc == null)
                    {
                        ocrObjectsForDoc = OCRObject.LoadResultDataForDocument(recoPath);
                    }

                    CreateNewDocument(documentInfo, doc, ocrObjectsForDoc, doc.Pages.Count - 1, documentIndex++, batchPath);

                    IOSupport.RepeatingFileDelete(documentInfo.Path);
                    IOSupport.RepeatingFileDelete(documentInfo.Path + ".dat.reco");
                    IOSupport.RepeatingFileDelete(documentInfo.Path + ".dat.xml");

                    FullBatchInfo tempBatch = FullBatchInfo.CreateFullBatchInfoFile(batchInfo.BatchesPath, batchInfo.BatchName);

                    batchObject.MakeBatchRefreshEvent(tempBatch);
                }
            }
        }

        private static void CreateNewDocument(DocumentInfo documentInfo, GScanPreviewDocument doc, List<OCRObject> ocrObjectsForDoc, int lastPage, int documentIndex, string batchPath)
        {
            string counterStr = UpdateCounterValue(batchPath);

            GScanPreviewDocument newDoc = new GScanPreviewDocument();
            List<OCRObject> newOCRObjs = new List<OCRObject>();

            string docPath = Path.GetDirectoryName(documentInfo.Path);
            string docName = Path.GetFileNameWithoutExtension(documentInfo.Path);

            string newDocName = string.Format("{0}_NRZ_{1:00}", docName, documentIndex + 1);
            string newDocFullPath = Path.Combine(docPath, newDocName + ".gig");

            for (int i = 0; i <= lastPage; i++)
            {
                if (i == 0)
                {
                    doc.Pages[0].PageInfo.Confirmed = false;
                }

                newDoc.Pages.Add(doc.Pages[0]);

                XmlNode mainInfo = doc.Pages[0].PageInfo.ExtendedNode;

                if (mainInfo != null)
                {
                    if (mainInfo.Attributes["CounterStr"] != null && mainInfo.Attributes["CounterStr"].Value != null)
                    {
                        mainInfo.Attributes["CounterStr"].Value = counterStr;
                    }
                }

                if (doc.Pages[0].PageInfo != null &&
                    doc.Pages[0].PageInfo.ExtendedNode != null &&
                    doc.Pages[0].PageInfo.ExtendedNode.Attributes["ProcessingObjectID"] != null)
                {
                    string pageId = doc.Pages[0].PageInfo.ExtendedNode.Attributes["ProcessingObjectID"].Value;

                    foreach (var ocrObject in ocrObjectsForDoc)
                    {
                        if (ocrObject.ObjectID == pageId && ocrObject.ResultData != null)
                        {
                            newOCRObjs.Add(ocrObject);
                        }
                    }
                }

                doc.Pages.RemoveAt(0);
            }

            IOSupport.RepeatingFileCopy(documentInfo.Path, newDocFullPath, true);

            FullBatchInfo tempBatchInfo = FullBatchInfo.CreateFullBatchInfoFile(Path.GetDirectoryName(docPath), documentInfo.BatchName);

            foreach (var docInfo in tempBatchInfo.Documents)
            {
                if (docInfo.Name.ToUpper() == newDocName.ToUpper())
                {
                    docInfo.Pages.Clear();
                    foreach (var pg in newDoc.Pages)
                    {
                        docInfo.Pages.Add(pg.PageInfo);
                    }

                    docInfo.ResultDataMapped = false;

                    docInfo.Save();

                    OCRObject.SaveResultDataForDocument(docInfo, newOCRObjs);

                    break;
                }
            }
        }

        private static string UpdateCounterValue(string batchPath)
        {
            long counter = 1;

            string counterFileName = System.IO.Path.Combine(batchPath, "counter.txt");

            if (File.Exists(counterFileName))
            {
                string line = File.ReadAllText(counterFileName);
                counter = long.Parse(line);
            }

            string ret = (counter + 1).ToString();

            IOSupport.RepeatingSaveAllText(counterFileName, ret);

            return ret;
        }
    }
}
