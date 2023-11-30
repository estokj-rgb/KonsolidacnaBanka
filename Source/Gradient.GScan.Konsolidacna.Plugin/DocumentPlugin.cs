using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GScanInterfaces;
using Indexer.GScanExtension.Export;
using Indexer.GScanExtension;
using Indexer.GScanExtension.ViewModel;
using GScanEnterprise.ViewModelSupport;
using System.Xml;
using System.Data.SqlTypes;
using System.Windows.Threading;
using System.Data.OleDb;
using System.IO;

namespace Gradient.GScan.Konsolidacna.Plugin
{
    public class DocumentPlugin : IValidator
    {
        BatchObjectData currentConfiguration = null;

        static string lastValidatedText = string.Empty;
        static System.Timers.Timer timer = null;
        static object lockObject = new object();
        static DateTime plannedTimeToUpdateMinus400ms = DateTime.MaxValue;
        static IndexerViewModel currentIndexer = null;
        static Dispatcher currentDispatcher = null;
        static List<DataValueItem> okruhy = null;
        static bool canUseSelectedItemFromClient = true;

        static string lastSelectedOkruh = string.Empty;

        ButtonItemViewModel lastMappedSearchBtn = null;
        ComboBoxItemViewModel lastMappedSelectedClient = null;

        IndexerViewModel lastIndexer = null;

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
                currentConfiguration = value;
            }
        }

        public string PluginName
        {
            get
            {
                return "Konsolidacna - validator";
            }
        }

        public void ButtonPressed(ParentItemViewModel button)
        {
        }

        public string GetDeleteStringInfo(IndexerViewModel indexer, int page, DocumentInfo document)
        {
            return string.Empty;
        }

        public void ItemEnterFocus(ParentItemViewModel item)
        {
        }

        public void ItemLostFocus(ParentItemViewModel item)
        {
        }

        public void ItemValueEnteredFromRecognizer(ParentItemViewModel item)
        {
            throw new NotImplementedException();
        }

        public HierarchicalItem LoadHierarchicalLookup(HierarchicalComboBoxItemViewModel hierarchicalComboBoxItemViewModel)
        {
            return null;
        }

        public SelectableItemCollection<DataValueItem> LoadLookup(ComboBoxItemViewModel comboBoxItemViewModel)
        {
            return null;
        }

        public void OnBeforeWriteExportData(IndexerViewModel indexer, DocumentInfo docInfo, ExportObject exportObject)
        {
        }

        public bool OnLoad(IndexerViewModel indexer, DocumentInfo docInfo, string imagePath, bool uiEnabled)
        {
            if (docInfo != null && docInfo.Pages != null && docInfo.Pages.Count > 0 && docInfo.Pages[0] != null &&
                !string.IsNullOrEmpty(docInfo.Pages[0].ParentPageName))
            {
                FullBatchInfo batchInfo = FullBatchInfo.CreateFullBatchInfoFile(Path.GetDirectoryName(Path.GetDirectoryName(docInfo.Path)), docInfo.BatchName);

                if (batchInfo != null)
                {
                    foreach (var parentDocInfo in batchInfo.Documents)
                    {
                        if (parentDocInfo != docInfo && docInfo.Pages[0].ParentPageName.ToUpper().StartsWith(parentDocInfo.Name.ToUpper()))
                        {
                            ComboBoxItemViewModel selectedClient = indexer["CisloUverovejZmluvy", string.Empty] as ComboBoxItemViewModel;

                            if (selectedClient.Items.SelectedItem == null || string.IsNullOrEmpty(selectedClient.Items.SelectedItem.Id))
                            {
                                string parentXmlDataPath = DocumentObject.GetDataFilePath(parentDocInfo);

                                IndexerViewModel parentPageData = ObjectSerializer.ObjectSerializer.Load<IndexerViewModel>(parentXmlDataPath);

                                ComboBoxItemViewModel parentSelectedClient = parentPageData["CisloUverovejZmluvy", string.Empty] as ComboBoxItemViewModel;

                                if (parentSelectedClient.Items.SelectedItem != null && !string.IsNullOrEmpty(parentSelectedClient.Items.SelectedItem.Id))
                                {
                                    indexer.ControlItems.Clear();

                                    indexer.ControlItems.AddRange(parentPageData.ControlItems);
                                }
                            }

                            break;
                        }
                    }
                }
            }

            lastIndexer = indexer;

            if (okruhy == null)
            {
                okruhy = GetOkruhy();
            }

            if (indexer != null && okruhy != null)
            {
                ComboBoxItemViewModel okruh = indexer["Okruh", string.Empty] as ComboBoxItemViewModel;

                if (okruh != null && (okruh.Items.SelectedItem == null || string.IsNullOrEmpty(okruh.Items.SelectedItem.Id)))
                {
                    DataValueItem first = okruh.Items.Count > 0 ? okruh.Items[0] : null;

                    okruh.Items.Clear();

                    if (first != null && string.IsNullOrEmpty(first.Id))
                    {
                        okruh.Items.Add(first);

                        first.IsSelected = true;
                    }

                    foreach (var itm in okruhy)
                    {
                        okruh.Items.Add(itm);
                    }
                }
            }

            if (timer == null)
            {
                timer = new System.Timers.Timer()
                {
                    Interval = 100,
                    Enabled = true,
                    AutoReset = true
                };

                timer.Elapsed += Timer_Elapsed;
            }

            lock (lockObject)
            {
                lastValidatedText = string.Empty;
                currentIndexer = indexer;
                currentDispatcher = Dispatcher.CurrentDispatcher;
                plannedTimeToUpdateMinus400ms = DateTime.MaxValue;
            }

            UpdateSearchControl(indexer);

            ComboBoxItemViewModel documentType = indexer["TypDokumentu", string.Empty] as ComboBoxItemViewModel;


            if (documentType != null)
            {
                documentType.Items.SelectionChanged -= Items_SelectionChanged;
                documentType.Items.SelectionChanged += Items_SelectionChanged;
            }

            return true;
        }

        private void Items_SelectionChanged(object sender, EventArgs e)
        {
            Dispatcher.CurrentDispatcher.Invoke(new Action(() =>
            {

                if (lastIndexer == null)
                {
                    return;
                }

                ComboBoxItemViewModel selectedClient = lastIndexer["CisloUverovejZmluvy", string.Empty] as ComboBoxItemViewModel;

                if (selectedClient.Items.SelectedItem != null && !string.IsNullOrEmpty(selectedClient.Items.SelectedItem.Id))
                {
                    string clientString = selectedClient.Items.SelectedItem.Tag;

                    try
                    {
                        XmlDocument doc = new XmlDocument();
                        doc.LoadXml(clientString);
                        Client client = ObjectSerializer.ObjectSerializer.Load<Client>(doc);

                        UpdateClientData(lastIndexer, client);
                    }
                    catch
                    {
                        ClearClientData(lastIndexer);
                    }
                }
            }), DispatcherPriority.ApplicationIdle);
        }

        private void UpdateSearchControl(IndexerViewModel indexer)
        {
            LineItemViewModel searchLine = indexer["VyhladaniePohladavky", string.Empty] as LineItemViewModel;

            ComboBoxItemViewModel selectedClient = indexer["CisloUverovejZmluvy", string.Empty] as ComboBoxItemViewModel;

            if (searchLine != null)
            {
                TextBoxItemViewModel searchText = searchLine[0, "SearchText"] as TextBoxItemViewModel;
                ButtonItemViewModel searchBtn = searchLine[0, "SearchButton"] as ButtonItemViewModel;

                if (searchBtn == null && selectedClient != null)
                {
                    searchBtn = new ButtonItemViewModel()
                    {
                        ButtonImageDataBase64String = "iVBORw0KGgoAAAANSUhEUgAAABAAAAAQCAYAAAAf8/9hAAAAGXRFWHRTb2Z0d2FyZQBBZG9iZSBJbWFnZVJlYWR5ccllPAAAAOdJREFUeNqcUzEKwkAQzIlWdjaW6kPSaGGeYGnyA19gfuAPkpR5QlJY5SGChWChnYUinHM4wrFqXAwMS3ays3NzxFhrgyzLbND+jIBjkiRXSZiXAEjzadITnwAHfHfz+U6ge3rADhhKQiWArXeK7OFo7HNdjYDIyDkxagGZjQxcm8FXwVYHs/S8RFkAc6AGym06KFQOOJwDG6DPmrOvcuA2R9hY873GcIS6AgpNBs52I3oN+6oQ3eZQ9EL2VUcogYq2Gw5XQKxywLRjnvnCGjPY95/p132LG7JY8OSdwD+Yrk/W1YcAAwBWXoEIZ+t7jgAAAABJRU5ErkJggg==",
                        FieldName = "SearchButton",
                        ButtonLabel = "a",
                        Label = " ",
                        MinimalWidth = 40,
                        MaxWidth = 40
                    };

                    string lastValue = searchText.TextValue;

                    searchLine.Columns.Add(searchBtn);
                    searchLine.InitializeTableItems();

                    searchBtn = searchLine[0, "SearchButton"] as ButtonItemViewModel;
                    searchText = searchLine[0, "SearchText"] as TextBoxItemViewModel;

                    searchText.TextValue = lastValue;

                    if (!selectedClient.GlobalField || selectedClient.Items.SelectedItem == null || string.IsNullOrEmpty(selectedClient.Items.SelectedItem.Id))
                    {
                        TextBoxItemViewModel barcodes = indexer["Barcodes", string.Empty] as TextBoxItemViewModel;

                        bool found = false;

                        if (searchText != null && barcodes != null && !string.IsNullOrEmpty(barcodes.TextValue))
                        {
                            found = SearchItems(barcodes.TextValue, true, indexer);
                        }

                        if (!found && !string.IsNullOrEmpty(lastValue))
                        {
                            SearchItems(lastValue, true, indexer);
                        }
                    }
                    else
                    {
                        if (selectedClient.Items.SelectedItem != null && !string.IsNullOrEmpty(selectedClient.Items.SelectedItem.Id))
                        {
                            string clientString = selectedClient.Items.SelectedItem.Tag;

                            try
                            {
                                XmlDocument doc = new XmlDocument();
                                doc.LoadXml(clientString);
                                Client client = ObjectSerializer.ObjectSerializer.Load<Client>(doc);

                                UpdateClientData(indexer, client);
                            }
                            catch
                            {
                                ClearClientData(indexer);
                            }
                        }
                    }
                }

                if (searchBtn != null)
                {
                    if (lastMappedSearchBtn == searchBtn && searchBtn != null)
                    {
                        searchBtn.ButtonPressed -= SearchBtn_ButtonPressed;
                    }
                    else
                    {
                        if (lastMappedSearchBtn != null)
                        {
                            lastMappedSearchBtn.ButtonPressed -= SearchBtn_ButtonPressed;
                            lastMappedSearchBtn = null;
                        }
                    }

                    searchBtn.ButtonPressed += SearchBtn_ButtonPressed;

                    lastMappedSearchBtn = searchBtn;
                }
            }

            if (selectedClient != null)
            {
                if (lastMappedSelectedClient == selectedClient && selectedClient != null)
                {
                    selectedClient.Items.SelectionChanged -= SelectedClientChanged;
                }
                else
                {
                    if (lastMappedSelectedClient != null)
                    {
                        lastMappedSelectedClient.Items.SelectionChanged -= SelectedClientChanged;
                        lastMappedSelectedClient = null;
                    }
                }

                selectedClient.Items.SelectionChanged += SelectedClientChanged;

                lastMappedSelectedClient = selectedClient;
            }
        }

        private void SelectedClientChanged(object sender, EventArgs e)
        {
            if (!canUseSelectedItemFromClient)
            {
                return;
            }

            Client client = null;

            SelectableItemCollection<DataValueItem> selectedClient = sender as SelectableItemCollection<DataValueItem>;

            if (selectedClient != null && selectedClient.SelectedItem != null && !string.IsNullOrEmpty(selectedClient.SelectedItem.Tag))
            {
                string clientString = selectedClient.SelectedItem.Tag;

                try
                {
                    XmlDocument doc = new XmlDocument();
                    doc.LoadXml(clientString);
                    client = ObjectSerializer.ObjectSerializer.Load<Client>(doc);

                    UpdateClientData(currentIndexer, client);
                }
                catch
                {
                    ClearClientData(currentIndexer);
                }
            }
            else
            {
                ClearClientData(currentIndexer);
            }
        }

        private void SearchBtn_ButtonPressed(object sender, EventArgs e)
        {
            ButtonItemViewModel searchBtn = sender as ButtonItemViewModel;

            if (searchBtn == null || searchBtn.IndexerControl == null)
            {
                return;
            }

            string searchText = GetSearchText(searchBtn);

            lock (lockObject)
            {
                plannedTimeToUpdateMinus400ms = DateTime.MaxValue;
            }

            SearchItems(searchText, false, searchBtn.IndexerControl);
        }

        static private bool SearchItems(string searchText, bool barcodeValue, IndexerViewModel indexer)
        {
            if (barcodeValue)
            {
                string[] parts = searchText.Replace(';', ',').Split(',');

                foreach (var part in parts)
                {
                    if (SearchItem(part.Trim().TrimStart(new char[] { '0' }), barcodeValue, indexer))
                    {
                        return true;
                    }
                }
            }
            else
            {
                if (SearchItem(searchText, barcodeValue, indexer))
                {
                    return true;
                }
            }

            ClearClientData(indexer);

            return false;
        }

        static bool ValidateSQLWhereCommand(string input)
        {
            return new System.Text.RegularExpressions.Regex(@"^[a-z0-9]+$", System.Text.RegularExpressions.RegexOptions.IgnoreCase).IsMatch(TextSupport.RemoveDiacritics(input));
        }

        static private bool SearchItem(string searchText, bool barcodeValue, IndexerViewModel indexer)
        {
            if (string.IsNullOrEmpty(searchText))
            {
                return false;
            }

            TextBoxItemViewModel searchTextItem = null;

            if (barcodeValue)
            {
                LineItemViewModel searchLine = indexer["VyhladaniePohladavky", string.Empty] as LineItemViewModel;

                if (searchLine != null)
                {
                    searchTextItem = searchLine[0, "SearchText"] as TextBoxItemViewModel;

                    if (searchTextItem != null)
                    {
                        lock (lockObject)
                        {
                            lastValidatedText = searchText;
                            searchTextItem.TextValue = searchText;
                        }
                    }
                }
            }

            List<KeyValuePair<string, Dictionary<string, string>>> table = null;

            if (!ValidateSQLWhereCommand(searchText))
            {
                return false;
            }
            else
            {
                if (searchTextItem != null)
                {
                    searchTextItem.ErrorMessageProperty = string.Empty;
                }
            }

            List<string> fields = new List<string>() { "CisloUverovehoUctu", "ICO", "ObchodneMeno", "Ulica", "Psc", "Mesto", "Pridelene", "Okres", "PocetPohl", "Miestnost", "Regal", "Pole", "Polica", "IDdlznika", "RCdlznika", "DatumNarodenia", "MenoPriezvisko", "Vlna", "PovodSK", "OKRUH", "OkruhHmID" };

            if (barcodeValue)
            {
                table = ReadStringTable(
                    "dbo.KlientiViewNewGScan",
                    "ID",
                    50,
                    fields,
                    string.Format("CisloUverovehoUctuLong = {0} Or CisloUverovehoUctu = '{0}' ORDER By ObchodneMeno, MenoPriezvisko", searchText));
            }
            else
            {
                List<KeyValuePair<string, Dictionary<string, string>>> table1 = null;
                List<KeyValuePair<string, Dictionary<string, string>>> table2 = null;

                table1 = ReadStringTable(
                    "dbo.KlientiViewNewGScan",
                    "ID",
                    50,
                    fields,
                    string.Format("CisloUverovehoUctu like '%{0}%' ORDER By ObchodneMeno, MenoPriezvisko", searchText));

                table2 = ReadStringTable(
                    "dbo.KlientiViewNewGScan",
                    "ID",
                    50,
                    fields,
                    string.Format("ICO like '%{0}%' OR ObchodneMeno like '%{0}%' OR MenoPriezvisko like '%{0}%' ORDER By ObchodneMeno, MenoPriezvisko", searchText));

                if (table1 != null)
                {
                    table = table1;
                }

                if (table2 != null)
                {
                    if (table == null)
                    {
                        table = table2;
                    }
                    else
                    {
                        List<string> cache = new List<string>();

                        foreach (var item in table)
                        {
                            cache.Add(item.Key);
                        }

                        foreach (var item in table2)
                        {
                            if (!cache.Contains(item.Key))
                            {
                                table.Add(item);
                            }
                        }
                    }
                }
            }

            ComboBoxItemViewModel selectedItem = indexer["CisloUverovejZmluvy", string.Empty] as ComboBoxItemViewModel;

            selectedItem.Items.CanSendChangeSelectionEvent = false;

            try
            {
                for (int i = selectedItem.Items.Count - 1; i > 0; i--)
                {
                    selectedItem.Items.RemoveAt(i);
                }

                if (selectedItem.Items.Count == 1)
                {
                    if (!string.IsNullOrEmpty(selectedItem.Items[0].Id))
                    {
                        selectedItem.Items.RemoveAt(0);
                    }
                }

                selectedItem.Items.ClearSelectedItems();

                if (table == null || table.Count == 0)
                {
                    if (selectedItem.Items.Count == 1)
                    {
                        selectedItem.Items[0].IsSelected = true;
                    }

                    return false;
                }

                foreach (var tableRow in table)
                {
                    Client client = Client.CreateClientFromDBTable(tableRow);

                    selectedItem.Items.Add(new DataValueItem()
                    {
                        Id = client.ID,
                        Text = client.ToString(),
                        Tag = ObjectSerializer.ObjectSerializer.Save<Client>(client).InnerXml,
                        IsSelected = false
                    });
                }
            }
            finally
            {
                selectedItem.Items.CanSendChangeSelectionEvent = true;

                DataValueItem foundItem = null;

                foreach (var item in selectedItem.Items)
                {
                    if (!string.IsNullOrEmpty(item.Id))
                    {
                        item.IsSelected = true;
                        foundItem = item;
                        break;
                    }
                }

                if (foundItem == null && selectedItem.Items.Count == 1)
                {
                    selectedItem.Items[0].IsSelected = true;

                    foundItem = selectedItem.Items[0];
                }

                if (foundItem != null && !string.IsNullOrEmpty(foundItem.Tag))
                {
                    string clientString = foundItem.Tag;

                    try
                    {
                        XmlDocument doc = new XmlDocument();
                        doc.LoadXml(clientString);
                        Client client = ObjectSerializer.ObjectSerializer.Load<Client>(doc);

                        UpdateClientData(indexer, client);
                    }
                    catch
                    {
                        ClearSelectedItems(selectedItem);

                        ClearClientData(indexer);
                    }
                }
                else
                {
                    ClearSelectedItems(selectedItem);

                    ClearClientData(indexer);
                }
            }

            return true;
        }


        static List<DataValueItem> GetOkruhy()
        {
            List<string> fields = new List<string>() { "OKRUH" };

            List<KeyValuePair<string, Dictionary<string, string>>> table = ReadStringTable(
                    "dbo.Okruhy",
                    "SYSTEM_ID",
                    0,
                    fields,
                    string.Empty);

            List<DataValueItem> ret = new List<DataValueItem>();

            foreach (var row in table)
            {
                string val = row.Value["OKRUH"];

                //System.Windows.Forms.MessageBox.Show(val);

                ret.Add(new DataValueItem()
                {
                    Id = row.Key,
                    Text = val
                });
            }

            return new List<DataValueItem>(ret.OrderBy(item => item.Text));
        }

        private static string GetSearchText(ParentItemViewModel controlItem)
        {
            if (controlItem == null || controlItem.IndexerControl == null)
            {
                return string.Empty;
            }

            LineItemViewModel searchLine = controlItem.IndexerControl["VyhladaniePohladavky", string.Empty] as LineItemViewModel;

            if (searchLine != null)
            {
                TextBoxItemViewModel searchText = searchLine[0, "SearchText"] as TextBoxItemViewModel;

                if (searchText != null && !string.IsNullOrEmpty(searchText.TextValue))
                {
                    return searchText.TextValue.Trim();
                }
            }

            return string.Empty;
        }

        public void OnPrepareExportData(IndexerViewModel indexer, DocumentInfo docInfo)
        {
        }

        public void OnSave(IndexerViewModel indexer)
        {
        }

        public void ValidateData(IndexerViewModel indexer)
        {
        }

        public bool ValidateItem(ParentItemViewModel item)
        {
            //ComboBoxItemViewModel okruh = item.IndexerControl["Okruh", string.Empty] as ComboBoxItemViewModel;

            if (item.FieldName == "SearchText" && item is TextBoxItemViewModel)
            {
                lock (lockObject)
                {
                    plannedTimeToUpdateMinus400ms = DateTime.MaxValue;
                }

                TextBoxItemViewModel searchTextItem = item as TextBoxItemViewModel;

                if (searchTextItem != null)
                {
                    if (!ValidateSQLWhereCommand(searchTextItem.TextValue))
                    {
                        if (string.IsNullOrEmpty(searchTextItem.TextValue))
                        {
                            ClearClientData(searchTextItem.IndexerControl);
                        }

                        searchTextItem.ErrorMessageProperty = "Vyhľadávací text obsahuje nepovolené znaky alebo je prázdny!";

                        lock (lockObject)
                        {
                            lastValidatedText = searchTextItem.TextValue;
                        }

                        return false;
                    }
                    else
                    {
                        string searchText = GetSearchText(searchTextItem);

                        lock (lockObject)
                        {
                            if (!searchText.Equals(lastValidatedText))
                            {
                                lastValidatedText = searchText;
                                plannedTimeToUpdateMinus400ms = DateTime.Now;
                            }
                        }
                    }
                }
            }

            if (item.FieldName == "Okruh")
            {
                ComboBoxItemViewModel okruh = item as ComboBoxItemViewModel;

                if (okruh != null && !okruh.Hidden && !okruh.ReadOnly && okruh.Items.SelectedItem != null && !string.IsNullOrEmpty(okruh.Items.SelectedItem.Id))
                {
                    lastSelectedOkruh = okruh.Items.SelectedItem.Id;
                }
            }

            //if (item.FieldName == "CisloUverovejZmluvy" && item is ComboBoxItemViewModel)
            //{
            //   ComboBoxItemViewModel selectedClient = item as ComboBoxItemViewModel;                

            //    IndexerViewModel indexer = null;

            //    if (selectedClient != null)
            //    {
            //        indexer = selectedClient.IndexerControl;
            //    }

            //    if (indexer != null)
            //    {
            //        if (selectedClient != null && selectedClient.Items.SelectedItem != null && !string.IsNullOrEmpty(selectedClient.Items.SelectedItem.Id))
            //        {
            //            string clientString = selectedClient.Items.SelectedItem.Tag;

            //            try
            //            {
            //                XmlDocument doc = new XmlDocument();
            //                doc.LoadXml(clientString);
            //                Client client = ObjectSerializer.ObjectSerializer.Load<Client>(doc);

            //                UpdateClientData(okruh, indexer, client);
            //            }
            //            catch
            //            {
            //                selectedClient.Items.CanSendChangeSelectionEvent = false;
            //                ClearSelectedItems(selectedClient);

            //                ClearClientData(indexer);
            //            }
            //            finally
            //            {
            //                selectedClient.Items.CanSendChangeSelectionEvent = true;
            //            }
            //        }
            //        else
            //        {
            //            ClearClientData(indexer);
            //        }
            //    }
            //}

            return true;
        }

        private static void UpdateClientData(IndexerViewModel indexer, Client client)
        {
            canUseSelectedItemFromClient = false;
            try
            {
                if (indexer != null)
                {
                    ComboBoxItemViewModel okruh = indexer["Okruh", string.Empty] as ComboBoxItemViewModel;
                    TextBoxItemViewModel docName = indexer["NazovDokumentu", string.Empty] as TextBoxItemViewModel;

                    ComboBoxItemViewModel documentType = indexer["TypDokumentu", string.Empty] as ComboBoxItemViewModel;

                    string documentTypeString = "Dokumentácia";

                    if (documentType != null && documentType.Items != null && documentType.Items.SelectedItem != null && !string.IsNullOrEmpty(documentType.Items.SelectedItem.Id))
                    {
                        documentTypeString = documentType.Items.SelectedItem.Text.Trim();
                    }

                    UpdateTextField(indexer, client.CisloUverovehoUctu, "CisloUverovehoUctuInfo");
                    UpdateTextField(indexer, client.MenoPriezvisko, "MenoAPriezvisko");
                    UpdateTextField(indexer, client.ObchodneMeno, "ObchodneMeno");
                    UpdateTextField(indexer, client.Sidlo, "Sidlo");
                    UpdateTextField(indexer, client.IDdlznika, "IDDlznika");
                    UpdateTextField(indexer, client.ICO, "ICO");
                    UpdateTextField(indexer, client.RCdlznika, "RodneCisloDlznika");
                    UpdateDateField(indexer, client.DatumNarodenia, "DatumNarodenia");

                    if (docName != null && !string.IsNullOrEmpty(docName.PDFTemplateFieldMapping) && string.IsNullOrEmpty(docName.Tag1))
                    {
                        string newDocName = docName.PDFTemplateFieldMapping.
                            Replace("[TypDokumentu]", documentTypeString).
                            Replace("[Client.Povod]", client.OKRUH).
                            Replace("[Client.CisloUverovehoUctu]", client.CisloUverovehoUctu).
                            Replace("[Client.DatumNarodenia]", client.DatumNarodenia.HasValue ? client.DatumNarodenia.Value.ToString("dd.MM.yyyy") : string.Empty).
                            Replace("[Client.ICO]", client.ICO).
                            Replace("[Client.ID]", client.ID).
                            Replace("[Client.IDdlznika]", client.IDdlznika).
                            Replace("[Client.MenoPriezvisko]", client.MenoPriezvisko).
                            Replace("[Client.Mesto]", client.Mesto).
                            Replace("[Client.Miestnost]", client.Miestnost).
                            Replace("[Client.ObchodneMeno]", client.ObchodneMeno).
                            Replace("[Client.Okres]", client.Okres).
                            Replace("[Client.OKRUH]", client.OKRUH).
                            Replace("[Client.OkruhHmID]", client.OkruhHmID.ToString()).
                            Replace("[Client.PocetPohl]", client.PocetPohl).
                            Replace("[Client.Pole]", client.Pole).
                            Replace("[Client.Polica]", client.Polica).
                            Replace("[Client.PovodSK]", client.PovodSK).
                            Replace("[Client.Pridelene]", client.Pridelene).
                            Replace("[Client.Psc]", client.Psc).
                            Replace("[Client.RCdlznika]", client.RCdlznika).
                            Replace("[Client.Regal]", client.Regal).
                            Replace("[Client.Sidlo]", client.Sidlo).
                            Replace("[Client.Ulica]", client.Ulica).
                            Replace("[Client.Vlna]", client.Vlna);

                        docName.TextValue = newDocName;
                    }

                    string okruhIDToSearch = string.Empty;


                    if (string.IsNullOrEmpty(lastSelectedOkruh))
                    {
                        okruhIDToSearch = client.OkruhHmID.ToString();
                    }
                    else
                    {
                        if (okruh != null && (okruh.Hidden || okruh.ReadOnly))
                        {
                            okruhIDToSearch = client.OkruhHmID.ToString();
                        }
                        else
                        {
                            okruhIDToSearch = lastSelectedOkruh;
                        }
                    }


                    if (okruh != null)
                    {
                        DataValueItem found = null;

                        foreach (var itm in okruh.Items)
                        {
                            if (okruhIDToSearch == itm.Id)
                            {
                                found = itm;
                                break;
                            }
                        }

                        if (found != null)
                        {
                            okruh.Items.SelectedItem = found;
                        }
                        else
                        {
                            okruh.Items.ClearSelectedItems();
                        }
                    }
                    else
                    {

                    }
                }
            }
            finally
            {
                canUseSelectedItemFromClient = true;
            }
        }

        private static void ClearSelectedItems(ComboBoxItemViewModel selectedClient)
        {
            for (int i = selectedClient.Items.Count - 1; i > 0; i--)
            {
                selectedClient.Items.RemoveAt(i);
            }

            if (selectedClient.Items.Count == 1)
            {
                if (!string.IsNullOrEmpty(selectedClient.Items[0].Id))
                {
                    selectedClient.Items.RemoveAt(0);
                }
                else
                {
                    selectedClient.Items[0].IsSelected = true;
                }
            }
        }

        static private void Timer_Elapsed(object sender, System.Timers.ElapsedEventArgs e)
        {
            lock (lockObject)
            {
                if (DateTime.Now > plannedTimeToUpdateMinus400ms && (DateTime.Now - plannedTimeToUpdateMinus400ms).TotalMilliseconds >= 2000)
                {
                    plannedTimeToUpdateMinus400ms = DateTime.MaxValue;

                    if (currentDispatcher != null)
                    {
                        currentDispatcher.BeginInvoke(new Action(() =>
                        {
                            SearchItems(lastValidatedText, false, currentIndexer);

                        }), DispatcherPriority.ApplicationIdle);
                    }
                }
            }
        }

        static private void ClearClientData(IndexerViewModel indexer)
        {
            canUseSelectedItemFromClient = false;

            try
            {
                if (indexer != null)
                {
                    UpdateTextField(indexer, string.Empty, "CisloUverovehoUctuInfo");
                    UpdateTextField(indexer, string.Empty, "MenoAPriezvisko");
                    UpdateTextField(indexer, string.Empty, "ObchodneMeno");
                    UpdateTextField(indexer, string.Empty, "Sidlo");
                    UpdateTextField(indexer, string.Empty, "IDDlznika");
                    UpdateTextField(indexer, string.Empty, "ICO");
                    UpdateTextField(indexer, string.Empty, "RodneCisloDlznika");
                    UpdateDateField(indexer, null, "DatumNarodenia");

                    if (indexer != null)
                    {
                        ComboBoxItemViewModel okruh = indexer["Okruh", string.Empty] as ComboBoxItemViewModel;

                        if (okruh != null)
                        {
                            okruh.Items.ClearSelectedItems();

                            if (okruh.Items.Count > 0 && string.IsNullOrEmpty(okruh.Items[0].Id))
                            {
                                okruh.Items.SelectedItem = okruh.Items[0];
                            }
                        }
                    }

                    ComboBoxItemViewModel selectedClient = indexer["CisloUverovejZmluvy", string.Empty] as ComboBoxItemViewModel;
                    TextBoxItemViewModel docName = indexer["NazovDokumentu", string.Empty] as TextBoxItemViewModel;

                    if (selectedClient != null)
                    {
                        ClearSelectedItems(selectedClient);
                    }

                    if (docName != null)
                    {
                        docName.TextValue = string.Empty;
                    }
                }
            }
            finally
            {
                canUseSelectedItemFromClient = true;
            }
        }

        static private void UpdateTextField(IndexerViewModel indexer, string text, string fieldName)
        {
            TextBoxItemViewModel textBox = indexer[fieldName, string.Empty] as TextBoxItemViewModel;

            if (textBox != null)
            {
                textBox.TextValue = text;

                if (string.IsNullOrEmpty(text))
                {
                    textBox.Hidden = true;
                }
                else
                {
                    textBox.Hidden = false;
                }
            }
        }

        static private void UpdateDateField(IndexerViewModel indexer, DateTime? date, string fieldName)
        {
            DateTimeItemViewModel dateTimeItem = indexer[fieldName, string.Empty] as DateTimeItemViewModel;

            if (dateTimeItem != null)
            {
                dateTimeItem.Date = date;

                if (!date.HasValue || date.Value == DateTime.MinValue || date.Value <= (DateTime)SqlDateTime.MinValue)
                {
                    dateTimeItem.Hidden = true;
                }
                else
                {
                    dateTimeItem.Hidden = false;
                }
            }
        }

        public static List<KeyValuePair<string, Dictionary<string, string>>> ReadStringTable(string tableName, string keyColumnName, int top, List<string> columnNames, string whereCommand)
        {
            return ReadStringTable(tableName, keyColumnName, top, columnNames, BatchPlugin.ConfigurationData.OleDBConnectString, whereCommand);
        }

        public static List<KeyValuePair<string, Dictionary<string, string>>> ReadStringTable(string tableName, string keyColumnName, int top, List<string> columnNames, string oleDbConnectString, string whereCommand)
        {
            List<KeyValuePair<string, Dictionary<string, string>>> ret = new List<KeyValuePair<string, Dictionary<string, string>>>();

            using (OleDbConnection connection = new OleDbConnection(oleDbConnectString))
            {
                connection.Open();

                using (OleDbCommand command = new OleDbCommand(
                    BatchPlugin.CreateSelectString(keyColumnName, columnNames, tableName, top, whereCommand),
                    connection))
                {
                    command.CommandTimeout = 60;

                    using (OleDbDataReader reader = command.ExecuteReader())
                    {
                        if (reader.HasRows)
                        {
                            while (reader.Read())
                            {
                                Dictionary<string, string> columnsData = new Dictionary<string, string>();

                                foreach (var colName in columnNames)
                                {
                                    string tempColName = colName.Trim(new char[] { '[', ']' });

                                    object val = reader[tempColName];

                                    if (val != null)
                                    {
                                        if (val is DateTime)
                                        {
                                            columnsData.Add(tempColName, ((DateTime)val).ToString("s"));
                                        }
                                        else
                                        {
                                            if (val.ToString().ToUpper() == "NULL" || val.ToString() == "?")
                                            {
                                                columnsData.Add(tempColName, string.Empty);
                                            }
                                            else
                                            {
                                                columnsData.Add(tempColName, val.ToString().Trim());
                                            }
                                        }
                                    }
                                    else
                                    {
                                        columnsData.Add(tempColName, string.Empty);
                                    }
                                }

                                KeyValuePair<string, Dictionary<string, string>> newItem =
                                    new KeyValuePair<string, Dictionary<string, string>>(reader[keyColumnName.Trim(new char[] { '[', ']' })].ToString().Trim(), columnsData);

                                ret.Add(newItem);
                            }
                        }
                    }
                }
            }

            return ret;
        }
    }
}
