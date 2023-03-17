using Indexer.GScanExtension;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GScanInterfaces;
using Indexer.GScanExtension.Export;
using System.Xml;
using System.Data.OleDb;
using System.IO;
using GScanEnterprise.ViewModelSupport;
using Gradient.OCR.FreeText;
using Gradient.GScan.Konsolidacna.Plugin.DBLookups;

namespace Gradient.GScan.Konsolidacna.Plugin
{
    public class BatchPlugin : IBatchExport, IBatchSetup
    {
        BatchObjectData currentBatchObjectData = null;
        static ConfigurationData configurationData = null;

        public static ConfigurationData ConfigurationData
        {
            get { return configurationData; }
        }

        public bool ExportLinksSupported
        {
            get
            {
                return false;
            }
        }

        public string PluginName
        {
            get
            {
                return "Konsolidacna - skenovanie archivu";
            }
        }

        public void InitializeBatch(FullBatchInfo batchInfo, BatchObjectData batchObjectData, string pluginConfigurationString)
        {
            currentBatchObjectData = batchObjectData;

            configurationData = DeserializeConfigurationData(pluginConfigurationString);

            if (configurationData == null)
            {
                throw new Exception("InitializeBatch - Plugin nie je skonfigurovaný!");
            }
        }

        public void InitializeBatchBeforeCreating(BatchObjectData batchObjectData, string pluginConfigurationString)
        {
            currentBatchObjectData = batchObjectData;
        }

        public void OnAfterExportDocuments(FullBatchInfo batchInfo, BatchObjectData batchObjectData, string pluginConfigurationString, List<KeyValuePair<string, ExportObject>> exports, List<IBatchExport> previousPlugins)
        {
            configurationData = DeserializeConfigurationData(pluginConfigurationString);

            if (configurationData == null)
            {
                throw new Exception("OnAfterExportDocuments - Plugin nie je skonfigurovaný!");
            }

            List<string> headerFields = new List<string>()
                { "Application", "DocName","Date","Type","DocType","Batch_ID","ICO","ObchodneMeno","Ulica","Psc","Mesto","Okres","PocetPohl","Miestnost","Regal","Pole","Polica","CisloUverovehoUctu","Pridelene","ImagePath","ScanOperator","VerifierOperator","ProtocolOperator","IDdlznika", "RCdlznika", "DatumNarodenia", "MenoPriezvisko", "Vlna", "PovodSK", "Okruh", "OkruhID", "OkruhHM", "PocetStran" };

            string exportPath = batchObjectData.GetExportPath(batchInfo.BatchName);

            if (exports.Count > 0)
            {
                exportPath = Path.GetDirectoryName(exports[0].Key);
            }

            string headerBatchPath = Path.Combine(exportPath, "pcdocsImport.txt");

            StringBuilder line = new StringBuilder();

            CreateOutputTextLine(headerFields, ref line);

            Client firstClient = null;

            foreach (var export in exports)
            {
                ExportObject exportObject = export.Value;

                SelectedItems selectedItem = exportObject["CisloUverovejZmluvy"] as SelectedItems;

                StringItem docName = exportObject["NazovDokumentu"] as StringItem;
                DateItem date = exportObject["Datum"] as DateItem;
                StringItem hmDocType = exportObject["HMDocumentType"] as StringItem;
                SelectedItems okruh = exportObject["Okruh"] as SelectedItems;

                if (selectedItem != null && selectedItem.Values.Count == 1 && docName != null && date != null && hmDocType != null && okruh != null && okruh.Values.Count == 1)
                {
                    XmlDocument doc = new XmlDocument();
                    doc.LoadXml(selectedItem.Values[0].Tag);

                    Client client = ObjectSerializer.ObjectSerializer.Load<Client>(doc);

                    if (firstClient == null)
                    {
                        firstClient = client;
                    }

                    foreach (var imageFile in exportObject.ImageFiles)
                    {
                        string application = string.Empty;

                        switch (Path.GetExtension(imageFile.FilePath).ToUpper())
                        {
                            case ".PDF":
                                application = "ACROBAT";
                                break;

                            case ".DOCX":
                            case ".DOC":
                                application = "MS WORD";
                                break;

                            case ".XLSX":
                            case ".XLS":
                                application = "MS EXCEL";
                                break;

                            default:
                                application = "DOCSIMAGE";
                                break;
                        }

                        List<string> cellFields = new List<string>();

                        cellFields.Add(application);
                        cellFields.Add(docName.Value);
                        cellFields.Add((date.Value.HasValue) ? date.Value.Value.ToString("dd.MM.yyyy") : string.Empty);
                        cellFields.Add("Type");
                        cellFields.Add(hmDocType.Value);
                        cellFields.Add(batchInfo.BatchName);

                        cellFields.Add(client.ICO);
                        cellFields.Add(client.ObchodneMeno);
                        cellFields.Add(client.Ulica);
                        cellFields.Add(client.Psc);
                        cellFields.Add(client.Mesto);
                        cellFields.Add(client.Okres);
                        cellFields.Add(client.PocetPohl);
                        cellFields.Add(client.Miestnost);
                        cellFields.Add(client.Regal);
                        cellFields.Add(client.Pole);
                        cellFields.Add(client.Polica);
                        cellFields.Add(client.CisloUverovehoUctu);
                        cellFields.Add(client.Pridelene);

                        cellFields.Add(imageFile.FilePath);
                        cellFields.Add(batchInfo.UserName);
                        cellFields.Add(string.Empty);
                        cellFields.Add(string.Empty);

                        cellFields.Add(client.IDdlznika);
                        cellFields.Add(client.RCdlznika);
                        cellFields.Add((client.DatumNarodenia.HasValue) ? client.DatumNarodenia.Value.ToString("dd.MM.yyyy") : string.Empty);
                        cellFields.Add(client.MenoPriezvisko);
                        cellFields.Add(client.Vlna);
                        cellFields.Add(client.PovodSK);
                        cellFields.Add(client.OKRUH);
                        cellFields.Add(okruh.Values[0].Id);
                        cellFields.Add(okruh.Values[0].Value);

                        cellFields.Add(imageFile.PagesCount.ToString());

                        CreateOutputTextLine(cellFields, ref line);
                    }
                }
                else
                {
                    throw new Exception("Klient nie je zadefinovaný!");
                }
            }

            if (firstClient != null)
            {
                File.WriteAllText(headerBatchPath, line.ToString(), UTF8Encoding.UTF8);

                string insertbatchStringPattern =
                     "INSERT INTO[dbo].[Batches] ([Batch_ID],[Klient_ID],[State],[Created],[BatchPath],[GScanBatchPath],[BatchType],[ScanOperator]) " +
                     "VALUES ('{0}',{1},6,'{2}','{3}','{3}','{4}','{5}')";

                string batchType = exports[0].Value["BatchType"] is StringItem ? ((StringItem)exports[0].Value["BatchType"]).Value : "A";

                if (batchType.Length > 1)
                {
                    batchType = batchType.Substring(0, 1);
                }

                string insertbatchString = string.Format(insertbatchStringPattern,
                    batchInfo.BatchName,
                    firstClient.ID,
                    batchInfo.CreatedTime.ToString("s"),
                    Path.GetDirectoryName(exports[0].Key),
                    batchType,
                    batchInfo.UserName);

                using (OleDbConnection connection = new OleDbConnection(configurationData.OleDBConnectString))
                {
                    connection.Open();

                    using (OleDbTransaction transaction = connection.BeginTransaction(System.Data.IsolationLevel.ReadCommitted))
                    {
                        try
                        {
                            using (OleDbCommand command = new OleDbCommand(
                                   insertbatchString,
                                   connection,
                                   transaction))
                            {

                                if (command.ExecuteNonQuery() != 1)
                                {
                                    throw new Exception("Problem insert batch to the DB!");
                                }
                            }

                            transaction.Commit();
                        }
                        catch
                        {
                            transaction.Rollback();
                            throw;
                        }
                    }
                }
            }
            else
            {
                throw new Exception("No client exists during an export process!");
            }
        }

        private static void CreateOutputTextLine(List<string> values, ref StringBuilder outputLine)
        {
            outputLine.Append("'");

            for (int i = 0; i < values.Count; i++)
            {
                outputLine.Append(values[i].Trim().Replace("','", "\",\""));

                if (i != values.Count - 1)
                {
                    outputLine.Append("','");
                }
            }

            outputLine.Append("'");

            outputLine.AppendLine();
        }

        public void OnBeforeConfirmBatch(FullBatchInfo batchInfo, BatchObjectData batchObjectData, string pluginConfigurationString)
        {
        }

        public void OnBeforeExportDocuments(FullBatchInfo batchInfo, BatchObjectData batchObjectData, string pluginConfigurationString)
        {
        }

        public void OnExportFailed(FullBatchInfo batchInfo, BatchObjectData batchObjectData, string pluginConfigurationString)
        {
        }

        public string Setup(BatchObjectData batchConfiguration, string configurationString, MainProperties mainProperties, List<IBatchExport> previousPlugins)
        {
            ConfigurationData dt = DeserializeConfigurationData(configurationString);

            if (dt == null)
            {
                dt = new Plugin.ConfigurationData();
            }

            ConfigurationDlg dlg = new Plugin.ConfigurationDlg()
            {
                ConfigurationData = dt
            };

            if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {
                return Gradient.ObjectSerializer.ObjectSerializer.Save<ConfigurationData>(dlg.ConfigurationData).InnerXml;
            }

            return configurationString;
        }

        private ConfigurationData DeserializeConfigurationData(string configurationString)
        {
            ConfigurationData dt = null;

            if (!string.IsNullOrEmpty(configurationString))
            {
                try
                {
                    XmlDocument doc = new XmlDocument();

                    doc.LoadXml(configurationString);

                    dt = Gradient.ObjectSerializer.ObjectSerializer.Load<ConfigurationData>(doc);
                }
                catch
                {
                    dt = null;
                }
            }

            return dt;
        }

        public static string CreateSelectString(string keyColumnName, List<string> columns, string tableName, int top, string whereCommand)
        {
            string values = string.Empty;

            foreach (var col in columns)
            {
                if (string.IsNullOrEmpty(values))
                {
                    values = col;
                }
                else
                {
                    values = values + ", " + col;
                }
            }

            string where = string.Empty;

            if (!string.IsNullOrEmpty(whereCommand))
            {
                where = string.Format(" WHERE {0}", whereCommand);
            }

            return string.Format("SELECT {0} {1}, {2} From {3} {4}",
                top > 0 ? string.Format("TOP {0}", top) : string.Empty,
                (keyColumnName == null) ? string.Empty : keyColumnName,
                values,
                (tableName == null) ? string.Empty : tableName,
                where);
        }        

        public static List<DataRow> ReadStringTable(string tableName, string keyColumnName, int top, List<string> columnNames, string whereCommand)
        {
            TimeSpan timeout = new TimeSpan(2 / 60, 2 % 60, 0);

            using (DBLookupClient client = DBLookupClient.CreateClient(DBLookupClient.GetServerUri(ExekucieBatchPlugin.ConfigurationDataStatic.LookupDBServerAndPortName), timeout, 10485760, 10485760))
            {
                try
                {
                    return client.ReadStringTable(tableName, keyColumnName, top, columnNames, whereCommand);
                }
                catch (Exception ex)
                {
                    client.Abort();
                    throw ex;
                }
            }
        }

        public static void TestConnection(string connectionString)
        {
            TimeSpan timeout = new TimeSpan(2 / 60, 2 % 60, 0);

            using (DBLookupClient client = DBLookupClient.CreateClient(DBLookupClient.GetServerUri(connectionString), timeout, 10485760, 10485760))
            {
                try
                {
                    client.GetAllData(SearchTypeGetAll.Sudy);
                }
                catch (Exception ex)
                {
                    client.Abort();
                    throw ex;
                }
            }
        }

        public static string FindDBValueByText(List<Plugin.DBLookups.DataRow> tableData, string searchColumnName, string textToFind)
        {
            TimeSpan timeout = new TimeSpan(2 / 60, 2 % 60, 0);

            using (DBLookupClient client = DBLookupClient.CreateClient(DBLookupClient.GetServerUri(ExekucieBatchPlugin.ConfigurationDataStatic.LookupDBServerAndPortName), timeout, 10485760, 10485760))
            {
                try
                {
                    return client.GetDbRowIdByText(tableData, searchColumnName, textToFind);
                }
                catch (Exception ex)
                {
                    client.Abort();
                    throw ex;
                }
            }
        }

        public static List<string> GetPartnerIdaBySubIBAN(string subIban)
        {
            TimeSpan timeout = new TimeSpan(2 / 60, 2 % 60, 0);

            using (DBLookupClient client = DBLookupClient.CreateClient(DBLookupClient.GetServerUri(ExekucieBatchPlugin.ConfigurationDataStatic.LookupDBServerAndPortName), timeout, 10485760, 10485760))
            {
                try
                {
                    return client.GetPartnerIdaBySubIBAN(subIban);
                }
                catch (Exception ex)
                {
                    client.Abort();
                    throw ex;
                }
            }
        }

        static public List<Plugin.DBLookups.DataRow> AdvanceFind(string searchText, SearchTypeAdvanceFind searchType)
        {
            TimeSpan timeout = new TimeSpan(2 / 60, 2 % 60, 0);

            using (DBLookupClient client = DBLookupClient.CreateClient(DBLookupClient.GetServerUri(ExekucieBatchPlugin.ConfigurationDataStatic.LookupDBServerAndPortName), timeout, 10485760, 10485760))
            {
                try
                {
                    return client.AdvanceFind(searchText, searchType);
                }
                catch (Exception ex)
                {
                    client.Abort();
                    throw ex;
                }
            }
        }

        static public List<Plugin.DBLookups.DataRow> AdvanceFind(string searchText, SearchTypeAdvanceFind searchType, int maxCount)
        {
            TimeSpan timeout = new TimeSpan(2 / 60, 2 % 60, 0);

            using (DBLookupClient client = DBLookupClient.CreateClient(DBLookupClient.GetServerUri(ExekucieBatchPlugin.ConfigurationDataStatic.LookupDBServerAndPortName), timeout, 10485760, 10485760))
            {
                try
                {
                    return client.AdvanceFindWithMaxCount(searchText, searchType, maxCount);
                }
                catch (Exception ex)
                {
                    client.Abort();
                    throw ex;
                }
            }
        }

        static public string GetPartnerIdByIBAN(string iban)
        {
            TimeSpan timeout = new TimeSpan(2 / 60, 2 % 60, 0);

            using (DBLookupClient client = DBLookupClient.CreateClient(DBLookupClient.GetServerUri(ExekucieBatchPlugin.ConfigurationDataStatic.LookupDBServerAndPortName), timeout, 10485760, 10485760))
            {
                try
                {
                    return client.GetPartnerIdByIBAN(iban);
                }
                catch (Exception ex)
                {
                    client.Abort();
                    throw ex;
                }
            }
        }

        static public List<DataRow> GetAllData(SearchTypeGetAll searchType)
        {
            TimeSpan timeout = new TimeSpan(2 / 60, 2 % 60, 0);

            using (DBLookupClient client = DBLookupClient.CreateClient(DBLookupClient.GetServerUri(ExekucieBatchPlugin.ConfigurationDataStatic.LookupDBServerAndPortName), timeout, 10485760, 10485760))
            {
                try
                {
                    return client.GetAllData(searchType);
                }
                catch (Exception ex)
                {
                    client.Abort();
                    throw ex;
                }
            }
        }

        static public DataRow GetPovinnyByID(string povinnyID)
        {
            TimeSpan timeout = new TimeSpan(2 / 60, 2 % 60, 0);

            using (DBLookupClient client = DBLookupClient.CreateClient(DBLookupClient.GetServerUri(ExekucieBatchPlugin.ConfigurationDataStatic.LookupDBServerAndPortName), timeout, 10485760, 10485760))
            {
                try
                {
                    return client.GetPovinnyByID(povinnyID);
                }
                catch (Exception ex)
                {
                    client.Abort();
                    throw ex;
                }
            }
        }

        //public static List<KeyValuePair<string, Dictionary<string, string>>> ReadStringTable(string tableName, string keyColumnName, int top, List<string> columnNames, string oleDbConnectString, string whereCommand)
        //{
        //    List<KeyValuePair<string, Dictionary<string, string>>> ret = new List<KeyValuePair<string, Dictionary<string, string>>>();

        //    using (OleDbConnection connection = new OleDbConnection(oleDbConnectString))
        //    {
        //        connection.Open();

        //        using (OleDbCommand command = new OleDbCommand(
        //            CreateSelectString(keyColumnName, columnNames, tableName, top, whereCommand),
        //            connection))
        //        {
        //            command.CommandTimeout = 60;

        //            using (OleDbDataReader reader = command.ExecuteReader())
        //            {
        //                if (reader.HasRows)
        //                {
        //                    while (reader.Read())
        //                    {
        //                        Dictionary<string, string> columnsData = new Dictionary<string, string>();

        //                        foreach (var colName in columnNames)
        //                        {
        //                            string tempColName = colName.Trim(new char[] { '[', ']' });

        //                            object val = reader[tempColName];

        //                            if (val != null)
        //                            {
        //                                if (val is DateTime)
        //                                {
        //                                    columnsData.Add(tempColName, ((DateTime)val).ToString("s"));
        //                                }
        //                                else
        //                                {
        //                                    if (val.ToString().ToUpper() == "NULL" || val.ToString() == "?")
        //                                    {
        //                                        columnsData.Add(tempColName, string.Empty);
        //                                    }
        //                                    else
        //                                    {
        //                                        columnsData.Add(tempColName, val.ToString().Trim());
        //                                    }
        //                                }
        //                            }
        //                            else
        //                            {
        //                                columnsData.Add(tempColName, string.Empty);
        //                            }
        //                        }

        //                        KeyValuePair<string, Dictionary<string, string>> newItem =
        //                            new KeyValuePair<string, Dictionary<string, string>>(reader[keyColumnName.Trim(new char[] { '[', ']' })].ToString().Trim(), columnsData);

        //                        ret.Add(newItem);
        //                    }
        //                }
        //            }
        //        }
        //    }

        //    return ret;
        //}

        //public static Dictionary<string, string> GetTableRowById(string id, List<KeyValuePair<string, Dictionary<string, string>>> table)
        //{
        //    if (!string.IsNullOrEmpty(id))
        //    {
        //        foreach (var row in table)
        //        {
        //            if (row.Key == id)
        //            {
        //                return row.Value;
        //            }
        //        }
        //    }

        //    return null;
        //}

        //static public string FindDBValueByText(string itemTextToSearch, Dictionary<string, string> searchDB, List<KeyValuePair<string, Dictionary<string, string>>> ignoreWordsTable, bool ignoreSpace, int minWordsToFind, int minWordLength)
        //{
        //    Dictionary<string, int> alternatives = new Dictionary<string, int>();
        //    int maxCount = 0;
        //    int minDiff = int.MaxValue;

        //    string searchedKey = string.Empty;

        //    string textToSearch = TextSupport.RemoveDiacritics(itemTextToSearch.ToLower().Trim(), false);
        //    string text = textToSearch;

        //    //foreach (var word in ignoreWordsTable)
        //    //{
        //    //    text = text.Replace(word.Key.ToLower(), " ");
        //    //}

        //    text = text.Replace(".", " ").Replace(",", " ");

        //    //if (!ignoreSpace)
        //    {
        //        int len = text.Length;
        //        text = text.Replace("  ", " ");

        //        while (len != text.Length)
        //        {
        //            len = text.Length;
        //            text = text.Replace("  ", " ");
        //        }
        //    }

        //    text = TextSupport.RemoveDiacritics(text, false);

        //    List<string> words = new List<string>(text.Trim().Split(' '));

        //    for (int i = words.Count - 1; i >= 0; i--)
        //    {
        //        foreach (var word in ignoreWordsTable)
        //        {
        //            if (word.Key.Replace(',', '.').Trim('.') == words[i])
        //            {
        //                words.RemoveAt(i);
        //                break;
        //            }
        //        }
        //    }

        //    if (ignoreSpace)
        //    {
        //        string tempWord = string.Empty;

        //        foreach (var word in words)
        //        {
        //            tempWord += word;
        //        }

        //        words.Clear();
        //        words.Add(tempWord);
        //    }

        //    foreach (var dbAlt in searchDB)
        //    {
        //        int countOfWords = 0;
        //        int diffOfWords = 0;

        //        List<string> phraseWords = new List<string>(dbAlt.Value.Split(' '));

        //        //string[] parts = textToSearch.Split(' ');

        //        foreach (var word in words)
        //        {
        //            int maxDiff = 3;

        //            if (word.Length < minWordLength)
        //            {
        //                continue;
        //            }

        //            if (ignoreSpace && word.Length > 8)
        //            {
        //                maxDiff = 4;
        //            }

        //            if (ignoreSpace && word.Length > 10)
        //            {
        //                maxDiff = 5;
        //            }

        //            if (ignoreSpace && word.Length > 12)
        //            {
        //                maxDiff = 6;
        //            }

        //            string wordToRemove = string.Empty;

        //            foreach (var phraseWord in phraseWords)
        //            {
        //                if (phraseWord.Length < minWordLength)
        //                {
        //                    continue;
        //                }

        //                int diff = PhrasesBrowser.CheckStringDifference(word, phraseWord, maxDiff);

        //                if (diff >= 0 && diff <= maxDiff && diff <= Math.Ceiling(word.Length / 2.0) && diff <= Math.Ceiling(phraseWord.Length / 2.0))
        //                {
        //                    countOfWords++;
        //                    diffOfWords += diff;

        //                    wordToRemove = phraseWord;

        //                    break;
        //                }
        //            }

        //            phraseWords.Remove(wordToRemove);

        //            if (countOfWords >= 2 || (countOfWords > 0 && ignoreSpace))
        //            {
        //                if (maxCount < countOfWords || (maxCount == countOfWords && minDiff > diffOfWords))
        //                {
        //                    maxCount = countOfWords;
        //                    minDiff = diffOfWords;

        //                    searchedKey = dbAlt.Key;
        //                }
        //            }
        //        }
        //    }

        //    if (!string.IsNullOrEmpty(searchedKey) && (double)minDiff / (double)textToSearch.Length <= 0.4)
        //    {
        //        return searchedKey;
        //    }

        //    return string.Empty;
        //}

        //static public Dictionary<string, string> FindDBRowByText(string itemTextToSearch, List<KeyValuePair<string, Dictionary<string, string>>> mainTable, Dictionary<string, string> searchDB, List<KeyValuePair<string, Dictionary<string, string>>> ignoreWordsTable, bool ignoreSpace, int minWordsToFind, int minWordLength)
        //{
        //    return BatchPlugin.GetTableRowById(
        //                        BatchPlugin.FindDBValueByText(itemTextToSearch, searchDB, ignoreWordsTable, ignoreSpace, minWordsToFind, minWordLength),
        //                        mainTable);
        //}

        //public static Dictionary<string, string> AdvanceFindDBRowById(
        //    string itemTextToSearch,
        //    List<KeyValuePair<string, Dictionary<string, string>>> mainTable,
        //    List<KeyValuePair<string, Dictionary<string, string>>> ignoreWordsTable,
        //    Dictionary<string, string> mainSearchTable,
        //    Dictionary<string, string> reverseTableNoSpaces,
        //    Dictionary<string, string> reverseTableNoSpacesReversed,
        //    int minWordsToFind,
        //    int minWordLength)
        //{
        //    Dictionary<string, string> row = FindDBRowByText(itemTextToSearch, mainTable, mainSearchTable, ignoreWordsTable, false, minWordsToFind, minWordLength);

        //    if (row == null)
        //    {
        //        row = FindDBRowByText(itemTextToSearch, mainTable, reverseTableNoSpaces, ignoreWordsTable, true, 1, minWordLength);

        //        if (row == null)
        //        {
        //            row = FindDBRowByText(itemTextToSearch, mainTable, reverseTableNoSpacesReversed, ignoreWordsTable, true, 1, minWordLength);
        //        }
        //    }

        //    return row;
        //}

        static public Dictionary<string, string> CreateSearchDB(
            List<KeyValuePair<string, Dictionary<string, string>>> dbTable,
            List<KeyValuePair<string, Dictionary<string, string>>> dbTableIgnoreWords,
            string searchColumnName,
            string searchColumnNameIgnoreDB,
            bool ignoreSpace)
        {
            Dictionary<string, string> vyhladavanie = new Dictionary<string, string>();

            foreach (var item in dbTable)
            {
                string id = item.Key;

                string text = item.Value[searchColumnName].ToLower().Trim();

                text = TextSupport.RemoveDiacritics(text, false);

                foreach (var word in dbTableIgnoreWords)
                {
                    text = text.Replace(word.Value[searchColumnNameIgnoreDB].ToLower(), " ");
                }

                text = text.Replace(".", " ").Replace(",", " ");

                if (!ignoreSpace)
                {
                    int len = text.Length;
                    text = text.Replace("  ", " ");

                    while (len != text.Length)
                    {
                        len = text.Length;
                        text = text.Replace("  ", " ");
                    }
                }
                else
                {
                    text = text.Replace(" ", "");
                }

                if (string.IsNullOrEmpty(text.Trim()))
                {
                    continue;
                }

                if (!vyhladavanie.ContainsKey(item.Key))
                {
                    vyhladavanie.Add(item.Key, text.Trim());
                }
            }

            return vyhladavanie;
        }

        static public Dictionary<string, string> CreateSearchDB(
            List<KeyValuePair<string, Dictionary<string, string>>> dbTable,
            List<KeyValuePair<string, Dictionary<string, string>>> dbTableIgnoreWords,
            string searchColumnName1,
            string searchColumnName2,
            string searchColumnNameIgnoreDB,
            bool ignoreSpace)
        {
            Dictionary<string, string> vyhladavanie = new Dictionary<string, string>();

            foreach (var item in dbTable)
            {
                string id = item.Key;

                string text1 = item.Value[searchColumnName1].ToLower().Trim();
                string text2 = item.Value[searchColumnName2].ToLower().Trim();

                text1 = TextSupport.RemoveDiacritics(text1, false);
                text2 = TextSupport.RemoveDiacritics(text2, false);

                string text = string.Format("{0} {1}", text1, text2).Trim();

                foreach (var word in dbTableIgnoreWords)
                {
                    text = text.Replace(word.Value[searchColumnNameIgnoreDB].ToLower(), " ");
                }

                text = text.Replace(".", " ").Replace(",", " ");

                if (!ignoreSpace)
                {
                    int len = text.Length;
                    text = text.Replace("  ", " ");

                    while (len != text.Length)
                    {
                        len = text.Length;
                        text = text.Replace("  ", " ");
                    }
                }
                else
                {
                    text = text.Replace(" ", "");
                }

                if (string.IsNullOrEmpty(text.Trim()))
                {
                    continue;
                }

                if (!vyhladavanie.ContainsKey(item.Key))
                {
                    vyhladavanie.Add(item.Key, text.Trim());
                }
            }

            return vyhladavanie;
        }
    }
}
