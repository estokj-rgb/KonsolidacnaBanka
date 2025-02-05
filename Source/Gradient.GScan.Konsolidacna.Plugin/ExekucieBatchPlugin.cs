using Indexer.GScanExtension;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GScanInterfaces;
using Indexer.GScanExtension.Export;
using System.Xml;
using Indexer.GScanExtension.ViewModel;
using System.Diagnostics;
using Gradient.GScan.Konsolidacna.Plugin.ViewModel;
using Gradient.GScan.Konsolidacna.Plugin.View;
using System.Security.Cryptography;
using System.IO;
using Gradient.GScan.Konsolidacna.Plugin.DBLookups;
using Gradient.GScan.Konsolidacna.Plugin.MisRegistratura;
using Gradient.GScan.Konsolidacna.Plugin.MisSystem;
using Gradient.GScan.Konsolidacna.Plugin.Registratura;
using System.Collections;
using System.Text.RegularExpressions;
using System.Windows;

namespace Gradient.GScan.Konsolidacna.Plugin
{

    // pre skuinove FA RefundaciaIDOdosielatela ????????? line: 833

    public class ExekucieBatchPlugin : IBatchExport, IBatchGeyserSupport, IBatchSetup
    {
        static System.Security.Cryptography.AesCryptoServiceProvider privateKey = null;
        static Dictionary<string, List<ExportObject>> lastExportedObjects = new Dictionary<string, List<ExportObject>>();

        static public ConfigurationDataExekucie ConfigurationDataStatic { get; set; }

        Gradient.Invoice.Validation.Plugin.BatchPlugin invoiceBatchPlugin = new Gradient.Invoice.Validation.Plugin.BatchPlugin();

        public bool ExportLinksSupported
        {
            get
            {
                return false;
            }
        }

        static public Dictionary<string, List<ExportObject>> LastExportedObjects
        {
            get
            {
                return lastExportedObjects;
            }
        }

        public string PluginName
        {
            get
            {
                return "Konsolidacna - skenovanie exekucii";
            }
        }

        static ExekucieBatchPlugin()
        {
            privateKey = new AesCryptoServiceProvider();

            privateKey.KeySize = 256;
            privateKey.BlockSize = 128;

            Rfc2898DeriveBytes key = new Rfc2898DeriveBytes("Dsdfsf455dDFGHDE678#@%$", new byte[] { 185, 52, 255, 0, 10, 54, 12, 69, 94, 58 });

            privateKey.Key = key.GetBytes(privateKey.KeySize / 8);
            privateKey.IV = key.GetBytes(privateKey.BlockSize / 8);
            privateKey.Mode = CipherMode.CBC;
            privateKey.Padding = PaddingMode.PKCS7;
        }

        public int ChangeBatchPriority(FullBatchInfo batchInfo, BatchObjectData batchObjectData, string pluginConfigurationString)
        {
            foreach (var doc in batchInfo.Documents)
            {
                try
                {
                    string indexerFilePath = Indexer.GScanExtension.DocumentObject.GetDataFilePath(doc);

                    XmlDocument xmlDoc = new XmlDocument();

                    IOSupport.RepeatingXMLDocumentLoad(indexerFilePath, ref xmlDoc);

                    IndexerViewModel indexerData = ObjectSerializer.ObjectSerializer.Load<IndexerViewModel>(xmlDoc);

                    TextBoxItemViewModel isPriorityItem = indexerData["IsPriorityDoc", null] as TextBoxItemViewModel;

                    if (isPriorityItem != null && !string.IsNullOrEmpty(isPriorityItem.TextValue) && isPriorityItem.TextValue.ToLower() == "true")
                    {
                        batchInfo.Priority = batchInfo.Priority > 1 ? batchInfo.Priority - 1 : batchInfo.Priority;
                        break;
                    }
                }
                catch
                {
                }
            }

            return batchInfo.Priority;
        }

        public void InitializeBatch(FullBatchInfo batchInfo, BatchObjectData batchObjectData, string pluginConfigurationString)
        {
            ConfigureObject(pluginConfigurationString);

            ExekucieDocPlugin.ConfigureStaticVariables(batchObjectData);

            invoiceBatchPlugin.InitializeBatch(batchInfo, batchObjectData, ConfigurationDataStatic.InvoicePluginConfigurationString);
        }

        public void InitializeBatchBeforeCreating(BatchObjectData batchObjectData, string pluginConfigurationString)
        {
            ConfigureObject(pluginConfigurationString);

            ExekucieDocPlugin.ConfigureStaticVariables(batchObjectData);

            invoiceBatchPlugin.InitializeBatchBeforeCreating(batchObjectData, ConfigurationDataStatic.InvoicePluginConfigurationString);

            ExekucieDocPlugin temp = new ExekucieDocPlugin();
            temp.Configuration = batchObjectData;
        }

        private void ConfigureObject(string pluginConfigurationString)
        {
            if (ConfigurationDataStatic == null)
            {
                ConfigurationDataStatic = GetConfigurationData(pluginConfigurationString);

                if (ConfigurationDataStatic == null)
                {
                    throw new Exception("InitializeBatch - Plugin nie je skonfigurovaný!");
                }
            }
        }

        public void OnAfterExportDocuments(FullBatchInfo batchInfo, BatchObjectData batchObjectData, string pluginConfigurationString, List<KeyValuePair<string, ExportObject>> exports, List<IBatchExport> previousPlugins)
        {
            string batchPathLogExp = Path.Combine(batchInfo.BatchesPath, batchInfo.BatchName, "ExpLog.txt");

            if (File.Exists(batchPathLogExp))
            {
                IOSupport.RepeatingFileDelete(batchPathLogExp);
            }

            ConfigureObject(pluginConfigurationString);

            ExekucieDocPlugin.ConfigureStaticVariables(batchObjectData);

            invoiceBatchPlugin.OnAfterExportDocuments(batchInfo, batchObjectData, ConfigurationDataStatic.InvoicePluginConfigurationString, exports, previousPlugins);

            string batchName = batchInfo.BatchName.ToLower();

            lock (ExekucieBatchPlugin.LastExportedObjects)
            {
                if (LastExportedObjects.ContainsKey(batchName))
                {
                    LastExportedObjects.Remove(batchName);
                }
            }

            List<KeyValuePair<string, ExportObject>> tempExp = new List<KeyValuePair<string, ExportObject>>(exports);

            List<List<KeyValuePair<string, ExportObject>>> newExports = new List<List<KeyValuePair<string, ExportObject>>>();

            try
            {
                File.AppendAllText(batchPathLogExp, DateTime.Now.ToLongTimeString() + ": Start export");
            }
            catch
            {
            }

            foreach (var export in tempExp)
            {
                ExportObject exportObj = export.Value;

                if (exportObj.IndexerName == "Invoices")
                {
                    TableItem table = exportObj["InvoiceLineItems"] as TableItem;

                    if (table != null)
                    {
                        // transform table to the output
                        List<KeyValuePair<string, ExportObject>> tempExps = new List<KeyValuePair<string, ExportObject>>();
                        tempExps.Add(export);

                        newExports.Add(tempExps);

                        if (table.Rows.Count > 0)
                        {
                            for (int i = 0; i < table.Rows.Count - 1; i++)
                            {
                                KeyValuePair<string, ExportObject> tempNewExp =
                                    new KeyValuePair<string, ExportObject>(export.Key, ObjectSerializer.ObjectSerializer.DeepClone<ExportObject>(export.Value));

                                tempExps.Add(tempNewExp);

                                TableItem tableNew = tempNewExp.Value["InvoiceLineItems"] as TableItem;

                                // necha sa len aktualny riadok;
                                tableNew.Rows.Clear();
                                tableNew.Rows.Add(table.Rows[i + 1]);

                                if (i % 100 == 0)
                                {
                                    try
                                    {
                                        File.AppendAllText(batchPathLogExp, DateTime.Now.ToLongTimeString() + ": Append 100 lines");
                                    }
                                    catch
                                    {
                                    }
                                }
                            }
                        }
                    }
                }

                if (exportObj.IndexerName == "Refundacie" || exportObj.IndexerName == "RefundacieSP")
                {
                    TableItem table = exportObj["InvoiceLineItems"] as TableItem;

                    if (table != null)
                    {
                        // transform table to the output
                        List<KeyValuePair<string, ExportObject>> tempExps = new List<KeyValuePair<string, ExportObject>>();
                        tempExps.Add(export);

                        newExports.Add(tempExps);

                        if (table.Rows.Count > 0)
                        {
                            for (int i = 0; i < table.Rows.Count - 1; i++)
                            {
                                KeyValuePair<string, ExportObject> tempNewExp =
                                    new KeyValuePair<string, ExportObject>(export.Key, ObjectSerializer.ObjectSerializer.DeepClone<ExportObject>(export.Value));

                                tempExps.Add(tempNewExp);

                                TableItem tableNew = tempNewExp.Value["InvoiceLineItems"] as TableItem;

                                // necha sa len aktualny riadok;
                                tableNew.Rows.Clear();
                                tableNew.Rows.Add(table.Rows[i + 1]);

                                if (i % 100 == 0)
                                {
                                    try
                                    {
                                        File.AppendAllText(batchPathLogExp, DateTime.Now.ToLongTimeString() + ": Append 100 lines");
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

            try
            {
                File.AppendAllText(batchPathLogExp, DateTime.Now.ToLongTimeString() + ": duplicating rows finished");
            }
            catch
            {
            }

            string refundaciaExekutorICO = null;

            foreach (var invoiceExps in newExports)
            {
                if (invoiceExps[0].Value.IndexerName == "Invoices")
                {
                    TransformInvoiceLineData(exports, invoiceExps);
                }

                if (invoiceExps[0].Value.IndexerName == "Refundacie" || invoiceExps[0].Value.IndexerName == "RefundacieSP")
                {
                    TransformRefundaciaLineData(exports, invoiceExps, ref refundaciaExekutorICO);
                }
            }

            List<ExportObject> invoices = new List<ExportObject>();
            List<ExportObject> others = new List<ExportObject>();
            List<ExportObject> refundacieMVSR_SP = new List<ExportObject>();

            try
            {
                File.AppendAllText(batchPathLogExp, DateTime.Now.ToLongTimeString() + ": recounting rows finished");
            }
            catch
            {
            }

            foreach (var exportObject in exports)
            {
                if (exportObject.Value.IndexerName == "Invoices")
                {
                    invoices.Add(exportObject.Value);
                }
                else
                {
                    if (exportObject.Value.IndexerName == "Refundacie" || exportObject.Value.IndexerName == "RefundacieSP")
                    {
                        refundacieMVSR_SP.Add(exportObject.Value);
                    }
                    else
                    {
                        others.Add(exportObject.Value);
                    }
                }

                int mailxID = -1;

                if (exportObject.Value["OriginalFileName"] != null && exportObject.Value["OriginalFileName"] is StringItem)
                {
                    StringItem tempFileName = exportObject.Value["OriginalFileName"] as StringItem;

                    if (!string.IsNullOrEmpty(tempFileName.Value))
                    {
                        string fileName = tempFileName.Value;

                        if (!int.TryParse(fileName, out mailxID))
                        {
                            mailxID = -1;
                        }
                    }
                }

                IntegerItem rzID = exportObject.Value["RZId"] as IntegerItem;
                if (rzID != null)
                {
                    rzID.Value = mailxID;
                }
            }

            bool exportToPodatelnaOnly = true;
            bool ignoreRZExportState = false;

            bool checkBoxExportToPodatelna = false;

            DataRow povinnyDataOthersIfOnlyOne = null;
            DataRow povinnyDataInvoicesIfOnlyOne = null;
            bool duplicitPovinnyDataOthers = false;
            bool duplicitPovinnyDataInvoices = false;

            List<IntegerItem> documentTypes = new List<IntegerItem>();
            List<int> documentTypesHash = new List<int>();
            Dictionary<ExportObject, DataRow> invoicesToPovinny = new Dictionary<ExportObject, DataRow>();

            string invoiceNumber = string.Empty;
            string variableSymbol = string.Empty;

            string exekutorICO = string.Empty;

            foreach (var exportObject in others)
            {
                if (exportObject["ContainerSenderId"] != null)
                {
                    StringItem exekutorIDItem = exportObject["ContainerSenderId"] as StringItem;

                    if (exekutorIDItem != null && !string.IsNullOrEmpty(exekutorIDItem.Value) && exekutorIDItem.Value.Trim().Length > 10 && exekutorIDItem.Value.Trim().ToLower().StartsWith(@"ico://sk/"))
                    {
                        exekutorICO = exekutorIDItem.Value.Substring(9).Replace(" ", "").Trim().ToUpper();
                    }
                }

                if (exportObject["SendToPodatelnaCheck"] != null)
                {
                    BoolItem sendToPodatalnaCheck = exportObject["SendToPodatelnaCheck"] as BoolItem;

                    if (sendToPodatalnaCheck != null && sendToPodatalnaCheck.Value)
                    {
                        checkBoxExportToPodatelna = true;
                    }
                }

                if (exportObject["IgnoreRZExport"] != null)
                {
                    BoolItem ignoreRZExport = exportObject["IgnoreRZExport"] as BoolItem;

                    if (ignoreRZExport != null && ignoreRZExport.Value)
                    {
                        ignoreRZExportState = true;
                    }
                }

                if (exportObject.IndexerName.ToLower() != "priloha" &&
                    exportObject.IndexerName.ToLower() != "dolozka")
                {
                    exportToPodatelnaOnly = false;
                }

                if (exportObject["DlznikOutID"] != null && exportObject["DlznikOutID"] is IntegerItem)
                {
                    IntegerItem dlznikId = exportObject["DlznikOutID"] as IntegerItem;


                    if (dlznikId != null && dlznikId.Value.HasValue)
                    {
                        string idPovinnny = dlznikId.Value.Value.ToString();

                        DataRow povinnyData = BatchPlugin.GetPovinnyByID(idPovinnny);
                        SelectedItems fopoItem = exportObject["Fopo"] as SelectedItems;

                        string fopoVal = "FO";

                        if (fopoItem != null && fopoItem.Values != null && fopoItem.Values.Count > 0 && !string.IsNullOrEmpty(fopoItem.Values[0].Id))
                        {
                            if (fopoItem.Values[0].Id == "FO" ||
                                fopoItem.Values[0].Id == "PO" ||
                                fopoItem.Values[0].Id == "ZL")
                            {
                                fopoVal = fopoItem.Values[0].Id;
                            }
                        }

                        povinnyData.Columns.Add("FopoVal");
                        povinnyData.Cells.Add(fopoVal);

                        if (!duplicitPovinnyDataOthers)
                        {
                            if (povinnyDataOthersIfOnlyOne == null)
                            {
                                povinnyDataOthersIfOnlyOne = povinnyData;
                            }
                            else
                            {
                                if (povinnyDataOthersIfOnlyOne.ID != povinnyData.ID)
                                {
                                    povinnyDataOthersIfOnlyOne = null;
                                    duplicitPovinnyDataOthers = true;
                                }
                            }
                        }
                    }
                }

                IntegerItem docType1 = exportObject["TypDokumentuOutID"] as IntegerItem;
                IntegerItem docType2 = exportObject["TypDokumentuOutID2"] as IntegerItem;
                IntegerItem docType3 = exportObject["TypDokumentuOutID3"] as IntegerItem;

                if (docType1 != null && docType1.Value.HasValue && !documentTypesHash.Contains(docType1.Value.Value))
                {
                    documentTypesHash.Add(docType1.Value.Value);
                    documentTypes.Add(docType1);
                }

                if (docType2 != null && docType2.Value.HasValue && !documentTypesHash.Contains(docType2.Value.Value))
                {
                    documentTypesHash.Add(docType2.Value.Value);
                    documentTypes.Add(docType2);
                }

                if (docType3 != null && docType3.Value.HasValue && !documentTypesHash.Contains(docType3.Value.Value))
                {
                    documentTypesHash.Add(docType3.Value.Value);
                    documentTypes.Add(docType3);
                }
            }



            if (invoices.Count > 0 || refundacieMVSR_SP.Count > 0)
            {
                exportToPodatelnaOnly = false;
            }

            foreach (var exportObject in invoices)
            {
                if (exportObject["ContainerSenderId"] != null)
                {
                    StringItem exekutorIDItem = exportObject["ContainerSenderId"] as StringItem;

                    if (exekutorIDItem != null && !string.IsNullOrEmpty(exekutorIDItem.Value) && exekutorIDItem.Value.Trim().Length > 10 && exekutorIDItem.Value.Trim().ToLower().StartsWith(@"ico://sk/"))
                    {
                        exekutorICO = exekutorIDItem.Value.Substring(9).Replace(" ", "").Trim().ToUpper();
                    }
                }

                if (exportObject["SendToPodatelnaCheck"] != null)
                {
                    BoolItem sendToPodatalnaCheck = exportObject["SendToPodatelnaCheck"] as BoolItem;

                    if (sendToPodatalnaCheck != null && sendToPodatalnaCheck.Value)
                    {
                        checkBoxExportToPodatelna = true;
                    }
                }

                if (exportObject["IgnoreRZExport"] != null)
                {
                    BoolItem ignoreRZExport = exportObject["IgnoreRZExport"] as BoolItem;

                    if (ignoreRZExport != null && ignoreRZExport.Value)
                    {
                        ignoreRZExportState = true;
                    }
                }

                DataRow povinnyData = null;

                if (exportObject["DlznikOutID"] != null && exportObject["DlznikOutID"] is IntegerItem)
                {
                    IntegerItem dlznikId = exportObject["DlznikOutID"] as IntegerItem;

                    if (dlznikId != null && dlznikId.Value.HasValue)
                    {
                        string idPovinnny = dlznikId.Value.Value.ToString();

                        povinnyData = BatchPlugin.GetPovinnyByID(idPovinnny);

                        SelectedItems fopoItem = exportObject["Fopo"] as SelectedItems;
                        string fopoVal = "FO";

                        if (fopoItem != null && fopoItem.Values != null && fopoItem.Values.Count > 0 && !string.IsNullOrEmpty(fopoItem.Values[0].Id))
                        {
                            if (fopoItem.Values[0].Id == "FO" ||
                                fopoItem.Values[0].Id == "PO" ||
                                fopoItem.Values[0].Id == "ZL")
                            {
                                fopoVal = fopoItem.Values[0].Id;
                            }
                        }

                        povinnyData.Columns.Add("FopoVal");
                        povinnyData.Cells.Add(fopoVal);

                        if (!duplicitPovinnyDataInvoices)
                        {
                            if (povinnyDataInvoicesIfOnlyOne == null)
                            {
                                povinnyDataInvoicesIfOnlyOne = povinnyData;
                            }
                            else
                            {
                                povinnyDataInvoicesIfOnlyOne = null;
                                duplicitPovinnyDataInvoices = true;
                            }
                        }
                    }
                }

                invoicesToPovinny.Add(exportObject, povinnyData);

                if (povinnyData == null || string.IsNullOrEmpty(povinnyData.ID))
                {
                    // rezijna FA

                    IntegerItem invoiceDocType = exportObject["InvoiceDocType"] as IntegerItem;

                    if (invoiceDocType != null && invoiceDocType.Value.HasValue && invoiceDocType.Value.Value == 0)
                    {
                        invoiceDocType.Value = 6;
                    }
                }

                IntegerItem docType1 = exportObject["TypDokumentuOutID"] as IntegerItem;
                IntegerItem docType2 = exportObject["TypDokumentuOutID2"] as IntegerItem;
                IntegerItem docType3 = exportObject["TypDokumentuOutID3"] as IntegerItem;

                if (docType1 != null && docType1.Value.HasValue && !documentTypesHash.Contains(docType1.Value.Value))
                {
                    documentTypesHash.Add(docType1.Value.Value);
                    documentTypes.Add(docType1);
                }

                if (docType2 != null && docType2.Value.HasValue && !documentTypesHash.Contains(docType2.Value.Value))
                {
                    documentTypesHash.Add(docType2.Value.Value);
                    documentTypes.Add(docType2);
                }

                if (docType3 != null && docType3.Value.HasValue && !documentTypesHash.Contains(docType3.Value.Value))
                {
                    documentTypesHash.Add(docType3.Value.Value);
                    documentTypes.Add(docType3);
                }
            }

            if (invoices.Count > 0)
            {
                StringItem invoiceNumberItm = invoices[0]["Invoicenumber"] as StringItem;
                StringItem variableSymbolItm = invoices[0]["VariabileSymbol"] as StringItem;

                if (invoiceNumberItm != null && !string.IsNullOrEmpty(invoiceNumberItm.Value))
                {
                    invoiceNumber = invoiceNumberItm.Value;
                }

                if (variableSymbolItm != null && !string.IsNullOrEmpty(variableSymbolItm.Value))
                {
                    variableSymbol = variableSymbolItm.Value;
                }
            }

            foreach (var exportObject in refundacieMVSR_SP)
            {
                DataRow povinnyData = null;

                if (exportObject["DlznikOutID"] != null && exportObject["DlznikOutID"] is IntegerItem)
                {
                    IntegerItem dlznikId = exportObject["DlznikOutID"] as IntegerItem;

                    if (dlznikId != null && dlznikId.Value.HasValue)
                    {
                        string idPovinnny = dlznikId.Value.Value.ToString();

                        povinnyData = BatchPlugin.GetPovinnyByID(idPovinnny);

                        SelectedItems fopoItem = exportObject["Fopo"] as SelectedItems;
                        string fopoVal = "FO";

                        if (fopoItem != null && fopoItem.Values != null && fopoItem.Values.Count > 0 && !string.IsNullOrEmpty(fopoItem.Values[0].Id))
                        {
                            if (fopoItem.Values[0].Id == "FO" ||
                                fopoItem.Values[0].Id == "PO" ||
                                fopoItem.Values[0].Id == "ZL")
                            {
                                fopoVal = fopoItem.Values[0].Id;
                            }
                        }

                        povinnyData.Columns.Add("FopoVal");
                        povinnyData.Cells.Add(fopoVal);

                        if (!duplicitPovinnyDataInvoices)
                        {
                            if (povinnyDataInvoicesIfOnlyOne == null)
                            {
                                povinnyDataInvoicesIfOnlyOne = povinnyData;
                            }
                            else
                            {
                                povinnyDataInvoicesIfOnlyOne = null;
                                duplicitPovinnyDataInvoices = true;
                            }
                        }
                    }
                }

                invoicesToPovinny.Add(exportObject, povinnyData);

                if (povinnyData != null && !string.IsNullOrEmpty(povinnyData.ID))
                {
                    // rezijna FA

                    IntegerItem invoiceDocType = exportObject["InvoiceDocType"] as IntegerItem;

                    if (invoiceDocType != null && invoiceDocType.Value.HasValue && invoiceDocType.Value.Value == 0)
                    {
                        invoiceDocType.Value = 6;
                    }
                }

                IntegerItem docType1 = exportObject["TypDokumentuOutID"] as IntegerItem;
                IntegerItem docType2 = exportObject["TypDokumentuOutID2"] as IntegerItem;
                IntegerItem docType3 = exportObject["TypDokumentuOutID3"] as IntegerItem;

                if (docType1 != null && docType1.Value.HasValue && !documentTypesHash.Contains(docType1.Value.Value))
                {
                    documentTypesHash.Add(docType1.Value.Value);
                    documentTypes.Add(docType1);
                }

                if (docType2 != null && docType2.Value.HasValue && !documentTypesHash.Contains(docType2.Value.Value))
                {
                    documentTypesHash.Add(docType2.Value.Value);
                    documentTypes.Add(docType2);
                }

                if (docType3 != null && docType3.Value.HasValue && !documentTypesHash.Contains(docType3.Value.Value))
                {
                    documentTypesHash.Add(docType3.Value.Value);
                    documentTypes.Add(docType3);
                }
            }

            if (refundacieMVSR_SP.Count > 0)
            {
                StringItem invoiceNumberItm = refundacieMVSR_SP[0]["Invoicenumber"] as StringItem;
                StringItem variableSymbolItm = refundacieMVSR_SP[0]["VariabileSymbol"] as StringItem;

                if (invoiceNumberItm != null && !string.IsNullOrEmpty(invoiceNumberItm.Value))
                {
                    invoiceNumber = invoiceNumberItm.Value;
                }

                if (variableSymbolItm != null && !string.IsNullOrEmpty(variableSymbolItm.Value))
                {
                    variableSymbol = variableSymbolItm.Value;
                }
            }

            if (!ignoreRZExportState)
            {
                if (povinnyDataOthersIfOnlyOne == null && others.Count > 0 && !duplicitPovinnyDataOthers &&
                    !duplicitPovinnyDataInvoices && povinnyDataInvoicesIfOnlyOne != null)
                {
                    povinnyDataOthersIfOnlyOne = povinnyDataInvoicesIfOnlyOne;
                }

                if (povinnyDataOthersIfOnlyOne == null && others.Count > 0)
                {
                    exportToPodatelnaOnly = true;
                }

                if (invoices.Count > 0)
                {
                    bool containsInvoice = false;

                    if (documentTypes != null &&
                        documentTypes.Count > 0)
                    {
                        foreach (var docType in documentTypes)
                        {
                            if (docType.Value.HasValue &&
                                docType.Value.Value == ConfigurationDataStatic.InvoiceSubDocTypeID)
                            {
                                containsInvoice = true;
                                break;
                            }
                        }
                    }

                    if (!containsInvoice)
                    {
                        if (documentTypes == null)
                        {
                            documentTypes = new List<IntegerItem>();
                        }

                        documentTypes.Add(new IntegerItem()
                        {
                            Name = "Faktúra",
                            Value = ConfigurationDataStatic.InvoiceSubDocTypeID
                        });
                    }
                }

                if (refundacieMVSR_SP.Count > 0)
                {
                    bool containsRefundacia = false;

                    if (documentTypes != null &&
                        documentTypes.Count > 0)
                    {
                        foreach (var docType in documentTypes)
                        {
                            if (docType.Value.HasValue &&
                                (docType.Value.Value == ConfigurationDataStatic.RefundaciaSubDocTypeID || docType.Value.Value == ConfigurationDataStatic.RefundaciaSubDocTypeSPID))
                            {
                                containsRefundacia = true;
                                break;
                            }
                        }
                    }

                    if (!containsRefundacia)
                    {
                        if (documentTypes == null)
                        {
                            documentTypes = new List<IntegerItem>();
                        }

                        if (refundacieMVSR_SP[0].IndexerName == "RefundacieSP")
                        {
                            documentTypes.Add(new IntegerItem()
                            {
                                Name = "Refundácia SP",
                                Value = ConfigurationDataStatic.RefundaciaSubDocTypeSPID
                            });
                        }
                        else
                        {
                            documentTypes.Add(new IntegerItem()
                            {
                                Name = "Refundácia MV",
                                Value = ConfigurationDataStatic.RefundaciaSubDocTypeID
                            });
                        }
                    }
                }

                if (others.Count > 0 && (invoices.Count <= 0 || refundacieMVSR_SP.Count <= 0))
                {
                    StringBuilder logData = new StringBuilder();

                    try
                    {
                        ExportToRegistry(batchInfo, others[0], povinnyDataOthersIfOnlyOne, exportToPodatelnaOnly || checkBoxExportToPodatelna, checkBoxExportToPodatelna, documentTypes, invoiceNumber, variableSymbol, exekutorICO, -1, logData, true);

                        foreach (var other in others)
                        {
                            IntegerItem zapisane = other["Zapisane"] as IntegerItem;

                            if (zapisane != null)
                            {
                                zapisane.Value = 1;
                            }
                        }
                    }
                    finally
                    {
                        MainProperties.FormatMessageTextToLog(logData.ToString(), true, true, null, MainProperties.MainPropertiesGlobal.LogDirectory, Environment.UserName, false);
                    }
                }

                try
                {
                    File.AppendAllText(batchPathLogExp, DateTime.Now.ToLongTimeString() + ": MIS export of non-invoices finished");
                }
                catch
                {
                }

                int exportCounter = 0;

                MainProperties.FormatMessageTextToLog("START", true, true, null, MainProperties.MainPropertiesGlobal.LogDirectory, Environment.UserName, false);

                foreach (var invoice in invoices)
                {
                    IntegerItem invoiceDocType = invoice["InvoiceDocType"] as IntegerItem;

                    if (exportCounter == 0 || !(/*exportToPodatelnaOnly ||*/ checkBoxExportToPodatelna) || (invoiceDocType != null && invoiceDocType.Value.HasValue && invoiceDocType.Value.Value != 0))
                    {
                        StringBuilder logData = new StringBuilder();

                        if (invoice == null)
                        {
                            throw new Exception("invoice == null");
                        }

                        if (invoicesToPovinny == null)
                        {
                            throw new Exception("invoicesToPovinny == null");
                        }

                        int invoiceSubDocType = -1;

                        if (invoiceDocType != null && invoiceDocType.Value.HasValue && invoiceDocType.Value.Value != 0)
                        {
                            invoiceSubDocType = invoiceDocType.Value.Value;
                        }

                        BoolItem newRZInvoice = invoice["CreateNewRZ"] as BoolItem;

                        if (newRZInvoice != null && newRZInvoice.Value)
                        {
                            int? attMailxIDRefundacia = -1;
                            string attCisloRZ;
                            string infoFilePath = invoice.ImageFiles[0].FilePath + ".reg.done";
                            int idOdosielatela = 0;

                            IntegerItem exekutorOutID = invoice["ExekutorOutID"] as IntegerItem;

                            if (exekutorOutID != null && exekutorOutID.Value.HasValue)
                            {
                                idOdosielatela = exekutorOutID.Value.Value;
                            }

                            RegistraturaSVC svc = new RegistraturaSVC()
                            {
                                IgnoreCredentials = ExekucieBatchPlugin.ConfigurationDataStatic.IgnoreCredetials,
                                RegistraturaUrl = ExekucieBatchPlugin.ConfigurationDataStatic.GetRegistryUrl(),
                                SystemUrl = ExekucieBatchPlugin.ConfigurationDataStatic.GetSystemUrl(),
                                LogonName = ExekucieBatchPlugin.ConfigurationDataStatic.LogonName,
                                Password = ExekucieBatchPlugin.ConfigurationDataStatic.Password,
                                Domain = ExekucieBatchPlugin.ConfigurationDataStatic.Domain
                            };

                            CreateNewRecordToRegistry(
                                out attMailxIDRefundacia,
                                out attCisloRZ,
                                infoFilePath,
                                idOdosielatela,
                                svc,
                                invoice,
                                logData);

                            string inputFolderPath = Path.GetDirectoryName(invoice.ImageFiles[0].FilePath);
                            string mainPDFFilePath = invoice.ImageFiles[0].FilePath;

                            logData.AppendLine(string.Format("InputFolderPath: {0}, mainPDFFilePath: {1}, idOdosielatela: {2}", inputFolderPath, mainPDFFilePath, idOdosielatela));

                            AddAttachmentFile(batchInfo, attMailxIDRefundacia, inputFolderPath, svc, logData, mainPDFFilePath, null);
                        }

                        // do podatelne staci raz
                        try
                        {
                            ExportToRegistry(batchInfo, invoice, invoicesToPovinny[invoice], /*exportToPodatelnaOnly ||*/ checkBoxExportToPodatelna, checkBoxExportToPodatelna, documentTypes, invoiceNumber, variableSymbol, exekutorICO, invoiceSubDocType, logData, true);
                        }
                        finally
                        {
                            MainProperties.FormatMessageTextToLog(logData.ToString(), true, true, null, MainProperties.MainPropertiesGlobal.LogDirectory, Environment.UserName, false);
                        }
                    }

                    foreach (var other in others)
                    {
                        IntegerItem zapisane = other["Zapisane"] as IntegerItem;

                        if (zapisane != null)
                        {
                            zapisane.Value = 1;
                        }
                    }

                    MainProperties.FormatMessageTextToLog("4", true, true, null, MainProperties.MainPropertiesGlobal.LogDirectory, Environment.UserName, false);

                    if (exportCounter % 100 == 0)
                    {
                        try
                        {
                            File.AppendAllText(batchPathLogExp, DateTime.Now.ToLongTimeString() + ": next 100 invoices exported!");
                        }
                        catch
                        {
                        }
                    }

                    exportCounter++;
                }

                try
                {
                    File.AppendAllText(batchPathLogExp, DateTime.Now.ToLongTimeString() + ": MIS export of invoices finished");
                }
                catch
                {
                }

                if (refundacieMVSR_SP != null && refundacieMVSR_SP.Count > 0)
                {
                    ExportRefundacieToRegistry(batchInfo, batchPathLogExp, refundaciaExekutorICO, others, refundacieMVSR_SP, documentTypes, invoicesToPovinny, invoiceNumber, variableSymbol);
                }
            }
        }

        private static void ExportRefundacieToRegistry(FullBatchInfo batchInfo, string batchPathLogExp, string refundaciaExekutorICO, List<ExportObject> others, List<ExportObject> refundacieMVSR, List<IntegerItem> documentTypes, Dictionary<ExportObject, DataRow> invoicesToPovinny, string invoiceNumber, string variableSymbol)
        {
            int exportCounter = 0;

            string inputFolderFilePath = Path.Combine(batchInfo.BatchesPath, batchInfo.BatchName, "ImportInfoFolder", "ImportFolder.txt");
            string inputFolderPath = File.ReadAllText(inputFolderFilePath).Trim();

            string[] csvFiles = Directory.GetFiles(inputFolderPath, "*.csv");

            string csvFilePath = string.Empty;
            string mainPDFFilePath = string.Empty;
            string registryInfoFilePath = string.Empty;

            if (csvFiles != null && csvFiles.Length == 1)
            {
                csvFilePath = csvFiles[0];

                mainPDFFilePath = Path.Combine(inputFolderPath, Path.GetFileNameWithoutExtension(csvFilePath)) + ".pdf.pdf";

                if (!File.Exists(mainPDFFilePath))
                {
                    mainPDFFilePath = Path.Combine(inputFolderPath, Path.GetFileNameWithoutExtension(csvFilePath)) + ".pdf";

                    if (!File.Exists(mainPDFFilePath))
                    {
                        throw new Exception("Main PDF File missing (refundacia): " + batchInfo.BatchName);
                    }
                }
            }
            else
            {
                throw new Exception("CSV File missing (refundacia): " + batchInfo.BatchName);
            }

            registryInfoFilePath = mainPDFFilePath + ".reg.done";

            RegistraturaSVC svc = new RegistraturaSVC()
            {
                IgnoreCredentials = ExekucieBatchPlugin.ConfigurationDataStatic.IgnoreCredetials,
                RegistraturaUrl = ExekucieBatchPlugin.ConfigurationDataStatic.GetRegistryUrl(),
                SystemUrl = ExekucieBatchPlugin.ConfigurationDataStatic.GetSystemUrl(),
                LogonName = ExekucieBatchPlugin.ConfigurationDataStatic.LogonName,
                Password = ExekucieBatchPlugin.ConfigurationDataStatic.Password,
                Domain = ExekucieBatchPlugin.ConfigurationDataStatic.Domain
            };

            int refundaciaIDOdosielatela = ExekucieBatchPlugin.ConfigurationDataStatic.RefundaciaIDOdosielatela;

            bool isRefundaciaSP = false;

            if (refundacieMVSR.Count > 0)
            {
                if (refundacieMVSR[0].IndexerName == "RefundacieSP")
                {
                    isRefundaciaSP = true;

                    refundaciaIDOdosielatela = ExekucieBatchPlugin.ConfigurationDataStatic.RefundaciaIDOdosielatelaSP;
                }
            }

            string mainCisloRZ = string.Empty;
            int? mainMailxIDRefundacia = -1;

            foreach (var refundacia in refundacieMVSR)
            {
                IntegerItem refundaciaDocType = refundacia["InvoiceDocType"] as IntegerItem;

                StringBuilder logData = new StringBuilder();

                try
                {
                    if (exportCounter == 0) // !(/*exportToPodatelnaOnly ||*/ checkBoxExportToPodatelna) || (refundaciaDocType != null && refundaciaDocType.Value.HasValue && refundaciaDocType.Value.Value != 0))
                    {
                        string obsahRZ = "Obsah hlavny dokument";

                        CreateNewRecordToRegistryRefundacia(out mainMailxIDRefundacia, out mainCisloRZ, registryInfoFilePath, refundaciaIDOdosielatela, obsahRZ, svc, refundacia, logData);

                        AddAttachmentFile(batchInfo, mainMailxIDRefundacia, inputFolderPath, svc, logData, mainPDFFilePath, null);
                        AddAttachmentFile(batchInfo, mainMailxIDRefundacia, inputFolderPath, svc, logData, csvFilePath, null);

                        ExportToRegistry(batchInfo, refundacia, null, false, false, documentTypes, invoiceNumber, variableSymbol, refundaciaExekutorICO, refundaciaDocType.Value.Value, logData, false);
                    }

                    StringItem attachmentItem = refundacia["AttachmentName"] as StringItem;

                    string attachmentName = attachmentItem.Value.Trim();

                    string attachmentFilePath = Path.Combine(inputFolderPath, attachmentName + ".pdf.pdf");

                    if (!File.Exists(attachmentFilePath))
                    {
                        attachmentFilePath = Path.Combine(inputFolderPath, attachmentName + ".pdf");

                        if (!File.Exists(attachmentFilePath))
                        {
                            throw new Exception("Attachment not found: " + attachmentName + ", BatchName: " + batchInfo.BatchName);
                        }
                    }

                    int? attMailxIDRefundacia = -1;
                    string attCisloRZ;
                    string attRegistryInfoFilePath = attachmentFilePath + ".reg.done";

                    if (isRefundaciaSP)
                    {
                        attRegistryInfoFilePath = Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(attRegistryInfoFilePath)), Path.GetFileName(attRegistryInfoFilePath));
                    }

                    string obsahRZAtt = string.Format("Faktura Cislo RZ: {0}, VS: {1}", mainCisloRZ, variableSymbol);

                    CreateNewRecordToRegistryRefundacia(out attMailxIDRefundacia, out attCisloRZ, attRegistryInfoFilePath, refundaciaIDOdosielatela, obsahRZAtt, svc, refundacia, logData);

                    attachmentItem.Value = Path.GetFileName(attachmentFilePath);

                    if (refundacia["HeaderClass"] != null && refundacia["HeaderClass"] is StringItem)
                    {
                        StringItem headerClass = refundacia["HeaderClass"] as StringItem;
                        headerClass.Value = !string.IsNullOrEmpty(mainCisloRZ) ? mainCisloRZ : "-1";
                    }

                    if (refundacia["HeaderCorrelationId"] != null && refundacia["HeaderCorrelationId"] is StringItem)
                    {
                        StringItem headerCorrelationId = refundacia["HeaderCorrelationId"] as StringItem;
                        headerCorrelationId.Value = mainMailxIDRefundacia.HasValue ? mainMailxIDRefundacia.Value.ToString() : "-1";
                    }

                    StringItem attachmentIDItem = refundacia["AttachmentId"] as StringItem;

                    AddAttachmentFile(batchInfo, attMailxIDRefundacia, inputFolderPath, svc, logData, attachmentFilePath, attachmentIDItem);

                    // do podatelne to musi ist za kazde - kopia na vedomie
                    List<IntegerItem> attDocTypes = new List<IntegerItem>()
                    {
                        new IntegerItem()
                        {
                            Value = refundacia.IndexerName == "Refundacie" ? ConfigurationDataStatic.RefundaciaAttSubDocTypeID : ConfigurationDataStatic.RefundaciaAttSubDocTypeSPID
                        }
                    };

                    string tempIndexerName = refundacia.IndexerName;

                    try
                    {
                        refundacia.IndexerName = "TEMP" + refundacia.IndexerName;

                        ExportToRegistry(batchInfo, refundacia, invoicesToPovinny[refundacia], false, false, attDocTypes, invoiceNumber, variableSymbol, refundaciaExekutorICO, refundaciaDocType.Value.Value, logData, true);
                    }
                    finally
                    {
                        refundacia.IndexerName = tempIndexerName;
                    }

                    // + kazda priloha ide ako attachment

                    foreach (var other in others)
                    {
                        IntegerItem zapisane = other["Zapisane"] as IntegerItem;

                        if (zapisane != null)
                        {
                            zapisane.Value = 1;
                        }
                    }

                    if (exportCounter % 100 == 0)
                    {
                        try
                        {
                            File.AppendAllText(batchPathLogExp, DateTime.Now.ToLongTimeString() + ": next 100 invoices exported!");
                        }
                        catch
                        {
                        }
                    }

                    exportCounter++;
                }
                finally
                {
                    MainProperties.FormatMessageTextToLog(logData.ToString(), true, true, null, MainProperties.MainPropertiesGlobal.LogDirectory, Environment.UserName, false);
                }
            }
        }

        private static void CreateNewRecordToRegistryRefundacia(out int? mailxIDRefundacia, out string cisloRZ, string registryInfoFilePath, int idOdosielatela, string obsah, RegistraturaSVC svc, ExportObject refundacia, StringBuilder logData)
        {
            string idUzivatela = ExekucieBatchPlugin.ConfigurationDataStatic.UserCode;
            string zdrojUzivatela = ExekucieBatchPlugin.ConfigurationDataStatic.UserIDSource;
            string kodExtAplikacie = ExekucieBatchPlugin.ConfigurationDataStatic.ExternAppCode;

            if (!File.Exists(registryInfoFilePath))
            {
                //vytvorenie zaznamu                           
                using (MIS_Registratura_WSService regSVC = svc.GetMisRegistraturaWS())
                {
                    using (MIS_System_WSService sysSVC = svc.GetMisSystemWS())
                    {
                        //int? iKkontakt = null;

                        string error = VytvorRZFaktura(regSVC, idUzivatela, zdrojUzivatela, kodExtAplikacie,
                            ExekucieBatchPlugin.ConfigurationDataStatic.PracoviskoIDInvoice,
                            ExekucieBatchPlugin.ConfigurationDataStatic.PracovnikIDInvoice,
                            idOdosielatela,
                            obsah,
                            0,
                            out mailxIDRefundacia);

                        if (error != null && error.ToUpper() != "OK")
                        {
                            logData.AppendLine("RZ_vytvor, error: " + error);

                            throw new Exception("RZ_vytvor: " + error);
                        }


                        if (refundacia["OriginalFileName"] != null && refundacia["OriginalFileName"] is StringItem)
                        {
                            StringItem tempFileName = refundacia["OriginalFileName"] as StringItem;
                            tempFileName.Value = mailxIDRefundacia.ToString();
                        }

                        if (refundacia["RZId"] != null && refundacia["RZId"] is IntegerItem)
                        {
                            IntegerItem tempFileName = refundacia["RZId"] as IntegerItem;
                            tempFileName.Value = mailxIDRefundacia;
                        }

                        if (refundacia["OriginalFileName"] != null && refundacia["OriginalFileName"] is StringItem)
                        {
                            StringItem tempFileName = refundacia["OriginalFileName"] as StringItem;
                            tempFileName.Value = mailxIDRefundacia.ToString();
                        }

                        NAJDIZAZNAM_ttKriteriaRow[] idPracovnikaList = new NAJDIZAZNAM_ttKriteriaRow[]
                        {
                                    new NAJDIZAZNAM_ttKriteriaRow()
                                    {
                                        cHodnota = ExekucieBatchPlugin.ConfigurationDataStatic.PracoviskoIDInvoice.ToString(),
                                        cOperator = "=",
                                        cPole = "s_PersID"
                                    },
                                    new NAJDIZAZNAM_ttKriteriaRow()
                                    {
                                        cHodnota = mailxIDRefundacia.Value.ToString(),
                                        cOperator = "=",
                                        cPole = "iMailxID"
                                    }
                        };

                        int? pocetZaznamov = 0;
                        NAJDIZAZNAM_ttZaznamyRow[] zaznamyRow = null;
                        NAJDIZAZNAM_ttHodnotyRow[] hodnotyRow = null;

                        NAJDIZAZNAM_ttTriedenieRow[] triedenie = new NAJDIZAZNAM_ttTriedenieRow[0];

                        error = sysSVC.NAJDIZAZNAM(idUzivatela, zdrojUzivatela, kodExtAplikacie, "RZ", idPracovnikaList, triedenie, 1, "iCisloxx,iRokRegi", out pocetZaznamov, out zaznamyRow, out hodnotyRow);

                        if (error != null && error.ToUpper() != "OK")
                        {
                            logData.AppendLine("NAJDIZAZNAM vytvor RZ, error: " + error);

                            throw new Exception("NAJDIZAZNAM vytvor RZ: " + error);
                        }

                        string cisloRZID = string.Empty;
                        string cisloRZRok = string.Empty;

                        for (int i = 0; i < hodnotyRow.Length; i++)
                        {
                            if (hodnotyRow[i].cPole == "iCisloXx")
                            {
                                cisloRZID = hodnotyRow[i].cHodnota;
                            }

                            if (hodnotyRow[i].cPole == "iRokRegi")
                            {
                                cisloRZRok = hodnotyRow[i].cHodnota;
                            }
                        }

                        cisloRZ = string.Format("{0}/{1}", cisloRZID, cisloRZRok);

                        if (refundacia["CisloRZ"] != null && refundacia["CisloRZ"] is StringItem)
                        {
                            StringItem tempFileName = refundacia["CisloRZ"] as StringItem;
                            tempFileName.Value = cisloRZ;
                        }
                    }
                }

                RZData rzData = new RZData()
                {
                    CisloRZ = cisloRZ,
                    IDRZ = mailxIDRefundacia.Value
                };

                ObjectSerializer.ObjectSerializer.Save<RZData>(registryInfoFilePath, rzData);

                logData.AppendLine("MIS created of invoices finished: " + mailxIDRefundacia.ToString());
            }
            else
            {
                RZData rzData = ObjectSerializer.ObjectSerializer.Load<RZData>(registryInfoFilePath);

                cisloRZ = rzData.CisloRZ.Trim();
                mailxIDRefundacia = rzData.IDRZ;

                if (refundacia["OriginalFileName"] != null && refundacia["OriginalFileName"] is StringItem)
                {
                    StringItem tempFileName = refundacia["OriginalFileName"] as StringItem;
                    tempFileName.Value = mailxIDRefundacia.ToString();
                }

                if (refundacia["RZId"] != null && refundacia["RZId"] is IntegerItem)
                {
                    IntegerItem tempFileName = refundacia["RZId"] as IntegerItem;
                    tempFileName.Value = mailxIDRefundacia;
                }

                if (refundacia["CisloRZ"] != null && refundacia["CisloRZ"] is StringItem)
                {
                    StringItem tempFileName = refundacia["CisloRZ"] as StringItem;
                    tempFileName.Value = cisloRZ;
                }

                logData.AppendLine("MIS RZ found: " + mailxIDRefundacia.ToString() + ", RZ:" + cisloRZ.ToString());
            }
        }

        private static void CreateNewRecordToRegistry(out int? mailxIDRefundacia, out string cisloRZ, string registryInfoFilePath, int idOdosielatela, RegistraturaSVC svc, ExportObject invoice, StringBuilder logData)
        {
            string idUzivatela = ExekucieBatchPlugin.ConfigurationDataStatic.UserCode;
            string zdrojUzivatela = ExekucieBatchPlugin.ConfigurationDataStatic.UserIDSource;
            string kodExtAplikacie = ExekucieBatchPlugin.ConfigurationDataStatic.ExternAppCode;

            if (!File.Exists(registryInfoFilePath))
            {
                string originalCisloRZ = string.Empty;
                string originalCisloIDRZ = string.Empty;
                string obsah = string.Empty;

                if (invoice["CisloRZ"] != null && invoice["CisloRZ"] is StringItem)
                {
                    StringItem tempFileName = invoice["CisloRZ"] as StringItem;
                    originalCisloRZ = tempFileName.Value;

                    obsah = string.Format("Faktura Cislo RZ: {0}", originalCisloRZ);
                }

                if (invoice["OriginalFileName"] != null && invoice["OriginalFileName"] is StringItem)
                {
                    StringItem tempFileName = invoice["OriginalFileName"] as StringItem;
                    originalCisloIDRZ = tempFileName.Value;
                }

                if (invoice["AttachmentName"] != null && invoice["AttachmentName"] is StringItem)
                {
                    StringItem attachmentNameText = invoice["AttachmentName"] as StringItem;

                    attachmentNameText.Value = originalCisloRZ;
                }

                if (invoice["AttachmentId"] != null && invoice["AttachmentId"] is StringItem)
                {
                    StringItem attachmentIdText = invoice["AttachmentId"] as StringItem;

                    attachmentIdText.Value = originalCisloIDRZ;
                }

                //vytvorenie zaznamu                           
                using (MIS_Registratura_WSService regSVC = svc.GetMisRegistraturaWS())
                {
                    using (MIS_System_WSService sysSVC = svc.GetMisSystemWS())
                    {
                        //int? iKkontakt = null;

                        string error = VytvorRZFaktura(regSVC, idUzivatela, zdrojUzivatela, kodExtAplikacie,
                            ExekucieBatchPlugin.ConfigurationDataStatic.PracoviskoIDInvoice,
                            ExekucieBatchPlugin.ConfigurationDataStatic.PracovnikIDInvoice,
                            idOdosielatela,
                            obsah,
                            ConfigurationDataStatic.PracovnikIDInvoice,
                            out mailxIDRefundacia);

                        if (error != null && error.ToUpper() != "OK")
                        {
                            logData.AppendLine("RZ_vytvor, error: " + error);

                            throw new Exception("RZ_vytvor: " + error);
                        }


                        if (invoice["OriginalFileName"] != null && invoice["OriginalFileName"] is StringItem)
                        {
                            StringItem tempFileName = invoice["OriginalFileName"] as StringItem;
                            tempFileName.Value = mailxIDRefundacia.ToString();
                        }

                        if (invoice["RZId"] != null && invoice["RZId"] is IntegerItem)
                        {
                            IntegerItem tempFileName = invoice["RZId"] as IntegerItem;
                            tempFileName.Value = mailxIDRefundacia;
                        }

                        if (invoice["OriginalFileName"] != null && invoice["OriginalFileName"] is StringItem)
                        {
                            StringItem tempFileName = invoice["OriginalFileName"] as StringItem;
                            tempFileName.Value = mailxIDRefundacia.ToString();
                        }

                        NAJDIZAZNAM_ttKriteriaRow[] idPracovnikaList = new NAJDIZAZNAM_ttKriteriaRow[]
                        {
                                    new NAJDIZAZNAM_ttKriteriaRow()
                                    {
                                        cHodnota = ExekucieBatchPlugin.ConfigurationDataStatic.PracoviskoIDInvoice.ToString(),
                                        cOperator = "=",
                                        cPole = "s_PersID"
                                    },
                                    new NAJDIZAZNAM_ttKriteriaRow()
                                    {
                                        cHodnota = mailxIDRefundacia.Value.ToString(),
                                        cOperator = "=",
                                        cPole = "iMailxID"
                                    }
                        };

                        int? pocetZaznamov = 0;
                        NAJDIZAZNAM_ttZaznamyRow[] zaznamyRow = null;
                        NAJDIZAZNAM_ttHodnotyRow[] hodnotyRow = null;

                        NAJDIZAZNAM_ttTriedenieRow[] triedenie = new NAJDIZAZNAM_ttTriedenieRow[0];

                        error = sysSVC.NAJDIZAZNAM(idUzivatela, zdrojUzivatela, kodExtAplikacie, "RZ", idPracovnikaList, triedenie, 1, "iCisloxx,iRokRegi", out pocetZaznamov, out zaznamyRow, out hodnotyRow);

                        if (error != null && error.ToUpper() != "OK")
                        {
                            logData.AppendLine("NAJDIZAZNAM vytvor RZ, error: " + error);

                            throw new Exception("NAJDIZAZNAM vytvor RZ: " + error);
                        }

                        string cisloRZID = string.Empty;
                        string cisloRZRok = string.Empty;

                        for (int i = 0; i < hodnotyRow.Length; i++)
                        {
                            if (hodnotyRow[i].cPole == "iCisloXx")
                            {
                                cisloRZID = hodnotyRow[i].cHodnota;
                            }

                            if (hodnotyRow[i].cPole == "iRokRegi")
                            {
                                cisloRZRok = hodnotyRow[i].cHodnota;
                            }
                        }

                        cisloRZ = string.Format("{0}/{1}", cisloRZID, cisloRZRok);

                        if (invoice["CisloRZ"] != null && invoice["CisloRZ"] is StringItem)
                        {
                            StringItem tempFileName = invoice["CisloRZ"] as StringItem;
                            tempFileName.Value = cisloRZ;
                        }
                    }
                }

                RZData rzData = new RZData()
                {
                    CisloRZ = cisloRZ,
                    IDRZ = mailxIDRefundacia.Value
                };

                ObjectSerializer.ObjectSerializer.Save<RZData>(registryInfoFilePath, rzData);

                logData.AppendLine("MIS created of invoices finished: " + mailxIDRefundacia.ToString());
            }
            else
            {
                RZData rzData = ObjectSerializer.ObjectSerializer.Load<RZData>(registryInfoFilePath);

                cisloRZ = rzData.CisloRZ.Trim();
                mailxIDRefundacia = rzData.IDRZ;

                if (invoice["OriginalFileName"] != null && invoice["OriginalFileName"] is StringItem)
                {
                    StringItem tempFileName = invoice["OriginalFileName"] as StringItem;
                    tempFileName.Value = mailxIDRefundacia.ToString();
                }

                if (invoice["RZId"] != null && invoice["RZId"] is IntegerItem)
                {
                    IntegerItem tempFileName = invoice["RZId"] as IntegerItem;
                    tempFileName.Value = mailxIDRefundacia;
                }

                if (invoice["CisloRZ"] != null && invoice["CisloRZ"] is StringItem)
                {
                    StringItem tempFileName = invoice["CisloRZ"] as StringItem;
                    tempFileName.Value = cisloRZ;
                }

                logData.AppendLine("MIS RZ found: " + mailxIDRefundacia.ToString() + ", RZ:" + cisloRZ.ToString());
            }
        }

        private static void AddAttachmentFile(FullBatchInfo batchInfo, int? mailxIDRefundacia, string inputFolderPath, RegistraturaSVC svc, StringBuilder logData, string attachmentFilePath, StringItem attachmentIDItem)
        {
            string idUzivatela = ExekucieBatchPlugin.ConfigurationDataStatic.UserCode;
            string zdrojUzivatela = ExekucieBatchPlugin.ConfigurationDataStatic.UserIDSource;
            string kodExtAplikacie = ExekucieBatchPlugin.ConfigurationDataStatic.ExternAppCode;

            string doneAttPath = Path.Combine(inputFolderPath, Path.GetFileName(attachmentFilePath) + ".done.txt");

            if (!File.Exists(doneAttPath))
            {
                int? idAttachment = null;

                using (MIS_Registratura_WSService regSVC = svc.GetMisRegistraturaWS())
                {
                    string error = InsertRZAttachment(regSVC, idUzivatela, zdrojUzivatela, kodExtAplikacie, mailxIDRefundacia.Value,
                        Path.GetFileName(attachmentFilePath),
                        File.ReadAllBytes(attachmentFilePath),
                        string.Empty,
                        out idAttachment);

                    if (error != null && error.ToUpper() != "OK")
                    {
                        logData.AppendLine("InsertRZAttachment: " + batchInfo.BatchName + ", " + Path.GetFileName(attachmentFilePath) + "error: " + error);

                        throw new Exception("InsertRZAttachment: " + batchInfo.BatchName + ", " + Path.GetFileName(attachmentFilePath) + "error: " + error);
                    }

                    logData.AppendLine("Attachment inserted: " + Path.GetFileName(attachmentFilePath) + ", ID: " + idAttachment.ToString());

                    if (attachmentIDItem != null)
                    {
                        attachmentIDItem.Value = idAttachment.ToString();
                    }

                    File.WriteAllText(doneAttPath, attachmentIDItem == null ? "MAIN" : attachmentIDItem.Value);
                }
            }
            else
            {
                if (attachmentIDItem != null)
                {
                    attachmentIDItem.Value = IOSupport.RepeatingReadAllText(doneAttPath);
                }
            }
        }

        private static void TransformRefundaciaLineData(List<KeyValuePair<string, ExportObject>> exports, List<KeyValuePair<string, ExportObject>> refundacieExps, ref string exekutorICO)
        {
            bool noDlznik = true;

            int indexOfExport = exports.IndexOf(refundacieExps[0]);
            exports.Remove(refundacieExps[0]);

            //bool hromadnaFA = false;

            for (int i = 0; i < refundacieExps.Count; i++)
            {
                var export = refundacieExps[i];

                TableItem table = export.Value["InvoiceLineItems"] as TableItem;
                // do exportu pojdu data iba z kontretneho riadku

                // vzdy prvy riadok
                List<ExportItem> cells = table.Rows[0];
                StringItem exCol = null;
                SelectedItems dlznikCol = null;
                DateItem dlznikDatumNarodeniaCol = null;
                DecimalItem withoutVatCol = null;
                DecimalItem vatRateCol = null;
                DecimalItem vatCol = null;
                DecimalItem amountCol = null;
                SelectedItems fopoCol = null;
                SelectedItems exekutorCol = null;

                StringItem idZmluvyCol = null;
                StringItem cisloVarkyCol = null;
                DateItem datumVarkyCol = null;
                StringItem idpuCol = null;
                StringItem attachmentCol = null;

                GetOutputLinePerRefundacia(table, 0, ref exCol, ref dlznikCol, ref dlznikDatumNarodeniaCol, ref withoutVatCol, ref vatRateCol, ref vatCol, ref amountCol, ref fopoCol, ref exekutorCol, ref idZmluvyCol, ref cisloVarkyCol, ref datumVarkyCol, ref idpuCol, ref attachmentCol);

                StringItem ex = export.Value["SpisovaZnackaEX"] as StringItem;
                StringItem er = export.Value["SpisovaZnackaEREk"] as StringItem;
                IntegerItem dlznikId = export.Value["DlznikOutID"] as IntegerItem;
                StringItem dlznikText = export.Value["DlznikOutText"] as StringItem;
                DateItem datumNarodenia = export.Value["DlznikDatumNarodenia"] as DateItem;
                SelectedItems fopoItem = export.Value["Fopo"] as SelectedItems;


                StringItem idZmluvy = export.Value["IDZmluvy"] as StringItem;
                StringItem cisloVarky = export.Value["CisloVarky"] as StringItem;
                DateItem datumVarky = export.Value["DatumVarky"] as DateItem;
                StringItem idpu = export.Value["IDPU"] as StringItem;

                IntegerItem exekutorID = export.Value["ExekutorOutID"] as IntegerItem;
                StringItem exekutorText = export.Value["ExekutorOutText"] as StringItem;

                StringItem attachmentNameText = export.Value["AttachmentName"] as StringItem;

                idZmluvy.Value = idZmluvyCol.Value;
                cisloVarky.Value = cisloVarkyCol.Value;
                datumVarky.Value = datumVarkyCol.Value;
                idpu.Value = idpuCol.Value;
                attachmentNameText.Value = attachmentCol.Value;

                foreach (var exekutorItem in exekutorCol.Values)
                {
                    if (exekutorItem != null && !string.IsNullOrEmpty(exekutorItem.Id))
                    {
                        int exekutorIDNum = -1;

                        if (int.TryParse(exekutorItem.Id, out exekutorIDNum))
                        {
                            exekutorID.Value = exekutorIDNum;
                        }

                        exekutorText.Value = exekutorItem.Value;

                        break;
                    }
                }

                if (string.IsNullOrEmpty(exekutorICO) && exekutorCol != null && exekutorCol.Values != null && exekutorCol.Values.Count > 0)
                {
                    foreach (var exekutorItem in exekutorCol.Values)
                    {
                        if (exekutorItem != null && !string.IsNullOrEmpty(exekutorItem.Id))
                        {
                            foreach (var item in ExekucieDocPlugin.Exekutori)
                            {
                                if (exekutorItem.Id == item.ID)
                                {
                                    exekutorICO = item["s_ico"];

                                    break;
                                }
                            }

                            if (!string.IsNullOrEmpty(exekutorICO))
                            {
                                break;
                            }
                        }
                    }
                }

                if (dlznikCol.Values != null && dlznikCol.Values.Count > 0 && !string.IsNullOrEmpty(dlznikCol.Values[0].Id))
                {
                    dlznikId.Value = int.Parse(dlznikCol.Values[0].Id);
                    dlznikText.Value = dlznikCol.Values[0].Value;
                }

                if (dlznikCol.Values != null && dlznikCol.Values.Count > 0 && !string.IsNullOrEmpty(dlznikCol.Values[0].Id))
                {
                    noDlznik = false;
                }

                if (fopoItem == null)
                {
                    fopoItem = new SelectedItems() { Name = "Fopo" };

                    export.Value.ExportItems.Add(fopoItem);
                }

                if (fopoCol != null && fopoCol.Values != null && fopoCol.Values.Count > 0)
                {
                    fopoItem.Values.AddRange(ObjectSerializer.ObjectSerializer.DeepClone<List<SelectedItem>>(fopoCol.Values));
                    fopoItem.Tag1 = fopoCol.Tag1;
                    fopoItem.Tag2 = fopoCol.Tag2;
                    fopoItem.Tag3 = fopoCol.Tag3;
                    fopoItem.Exportable = fopoCol.Exportable;
                    fopoItem.OriginalItemData = fopoCol.OriginalItemData;
                }

                datumNarodenia.Value = dlznikDatumNarodeniaCol.Value;
                ex.Value = exCol.Value;

                //ObjectSerializer.ObjectSerializer.Save<ExportObject>("c:\\temp\\" + i.ToString() + ".xml", export.Value);

                //if (!noDlznik && refundacieExps.Count > 1)
                //{
                //    // standardne sumy
                //    hromadnaFA = true;
                //}
            }

            decimal dph = 0;
            decimal zakladDane = 0;

            for (int i = 0; i < refundacieExps.Count; i++)
            {
                var export = refundacieExps[i];

                StringItem exCol = null;
                SelectedItems dlznikCol = null;
                DateItem dlznikDatumNarodeniaCol = null;
                DecimalItem withoutVatCol = null;
                DecimalItem vatRateCol = null;
                DecimalItem vatCol = null;
                DecimalItem amountCol = null;
                SelectedItems fopoCol = null;
                SelectedItems exekutorCol = null;

                StringItem idZmluvyCol = null;
                StringItem cisloVarkyCol = null;
                DateItem datumVarkyCol = null;
                StringItem idpuCol = null;
                StringItem attachmentCol = null;

                BoolItem hormadnaFAItm = export.Value["HromadnaFA"] as BoolItem;

                if (hormadnaFAItm != null)
                {
                    hormadnaFAItm.Value = false;
                }

                {
                    exports.Insert(indexOfExport, export);
                    indexOfExport++;

                    TableItem table = export.Value["InvoiceLineItems"] as TableItem;
                    // do exportu pojdu data iba z kontretneho riadku

                    GetOutputLinePerRefundacia(table, 0, ref exCol, ref dlznikCol, ref dlznikDatumNarodeniaCol, ref withoutVatCol, ref vatRateCol, ref vatCol, ref amountCol, ref fopoCol, ref exekutorCol, ref idZmluvyCol, ref cisloVarkyCol, ref datumVarkyCol, ref idpuCol, ref attachmentCol);

                    withoutVatCol.Value = amountCol.Value;
                    vatCol.Value = 0;
                    vatRateCol.Value = 0;

                    DecimalItem zakladZaD = export.Value["ZakladZaD"] as DecimalItem;
                    DecimalItem zakladZnD = export.Value["ZakladZnD"] as DecimalItem;
                    DecimalItem zakladBez = export.Value["ZakladBez"] as DecimalItem;
                    DecimalItem dPH_ZaD = export.Value["DPH_ZaD"] as DecimalItem;
                    DecimalItem dPH_ZnD = export.Value["DPH_ZnD"] as DecimalItem;

                    DateItem vatDate = export.Value["VATDate"] as DateItem;

                    zakladZaD.Value = 0;
                    zakladZnD.Value = 0;
                    zakladBez.Value = 0;
                    dPH_ZaD.Value = 0;
                    dPH_ZnD.Value = 0;

                    bool found = false;

                    if (vatRateCol.Value.HasValue && vatRateCol.Value == 0)
                    {
                        zakladBez.Value = withoutVatCol.Value;

                        zakladDane += withoutVatCol.Value.HasValue ? withoutVatCol.Value.Value : 0;

                        found = true;
                    }

                    if (vatRateCol.Value.HasValue && vatRateCol.Value == ConfigurationDataStatic.GetZnizenaDan(vatDate?.Value))
                    {
                        zakladZnD.Value = withoutVatCol.Value;
                        dPH_ZnD.Value = vatCol.Value;

                        dph += vatCol.Value.HasValue ? vatCol.Value.Value : 0;
                        zakladDane += zakladZnD.Value.HasValue ? zakladZnD.Value.Value : 0;

                        found = true;
                    }

                    if (vatRateCol.Value.HasValue && vatRateCol.Value == ConfigurationDataStatic.GetZvysenaDan(vatDate?.Value))
                    {
                        zakladZaD.Value = withoutVatCol.Value;
                        dPH_ZaD.Value = vatCol.Value;

                        dph += vatCol.Value.HasValue ? vatCol.Value.Value : 0;
                        zakladDane += zakladZaD.Value.HasValue ? zakladZaD.Value.Value : 0;

                        found = true;
                    }

                    if (!found)
                    {
                        throw new Exception("Sadzba DPH nebola nájdená: " + (string)(vatRateCol.Value.HasValue ? vatRateCol.Value.Value.ToString() : "NaN"));
                    }
                }
            }


            for (int i = 0; i < refundacieExps.Count; i++)
            {
                var export = refundacieExps[i];

                DecimalItem dphFAItm = export.Value["DPH"] as DecimalItem;
                DecimalItem zakladDaneFAItm = export.Value["ZakladDane"] as DecimalItem;

                if (dphFAItm == null)
                {
                    dphFAItm = new DecimalItem() { Name = "DPH" };

                    export.Value.ExportItems.Add(dphFAItm);
                }

                if (zakladDaneFAItm == null)
                {
                    zakladDaneFAItm = new DecimalItem() { Name = "ZakladDane" };

                    export.Value.ExportItems.Add(zakladDaneFAItm);
                }

                //if (hromadnaFA)
                {
                    zakladDaneFAItm.Value = zakladDane;
                    dphFAItm.Value = dph;
                }
            }
        }


        private static void TransformInvoiceLineData(List<KeyValuePair<string, ExportObject>> exports, List<KeyValuePair<string, ExportObject>> invoiceExps)
        {
            bool noDlznik = true;

            int indexOfExport = exports.IndexOf(invoiceExps[0]);
            exports.Remove(invoiceExps[0]);

            bool hromadnaFA = false;

            for (int i = 0; i < invoiceExps.Count; i++)
            {
                var export = invoiceExps[i];

                TableItem table = export.Value["InvoiceLineItems"] as TableItem;
                // do exportu pojdu data iba z kontretneho riadku

                // vzdy prvy riadok
                List<ExportItem> cells = table.Rows[0];
                StringItem exCol = null;
                StringItem erCol = null;
                SelectedItems dlznikCol = null;
                DateItem dlznikDatumNarodeniaCol = null;
                DecimalItem withoutVatCol = null;
                DecimalItem vatRateCol = null;
                DecimalItem vatCol = null;
                SelectedItems fopoCol = null;

                GetOutputLinePerInvoice(table, 0, ref exCol, ref erCol, ref dlznikCol, ref dlznikDatumNarodeniaCol, ref withoutVatCol, ref vatRateCol, ref vatCol, ref fopoCol);

                StringItem ex = export.Value["SpisovaZnackaEX"] as StringItem;
                StringItem er = export.Value["SpisovaZnackaEREk"] as StringItem;
                IntegerItem dlznikId = export.Value["DlznikOutID"] as IntegerItem;
                StringItem dlznikText = export.Value["DlznikOutText"] as StringItem;
                DateItem datumNarodenia = export.Value["DlznikDatumNarodenia"] as DateItem;
                SelectedItems fopoItem = export.Value["Fopo"] as SelectedItems;

                if (dlznikCol.Values != null && dlznikCol.Values.Count > 0 && !string.IsNullOrEmpty(dlznikCol.Values[0].Id))
                {
                    dlznikId.Value = int.Parse(dlznikCol.Values[0].Id);
                    dlznikText.Value = dlznikCol.Values[0].Value;
                }

                if (dlznikCol.Values != null && dlznikCol.Values.Count > 0 && !string.IsNullOrEmpty(dlznikCol.Values[0].Id))
                {
                    noDlznik = false;
                }

                if (fopoItem == null)
                {
                    fopoItem = new SelectedItems() { Name = "Fopo" };

                    export.Value.ExportItems.Add(fopoItem);
                }

                if (fopoCol != null && fopoCol.Values != null && fopoCol.Values.Count > 0)
                {
                    fopoItem.Values.AddRange(ObjectSerializer.ObjectSerializer.DeepClone<List<SelectedItem>>(fopoCol.Values));
                    fopoItem.Tag1 = fopoCol.Tag1;
                    fopoItem.Tag2 = fopoCol.Tag2;
                    fopoItem.Tag3 = fopoCol.Tag3;
                    fopoItem.Exportable = fopoCol.Exportable;
                    fopoItem.OriginalItemData = fopoCol.OriginalItemData;
                }

                datumNarodenia.Value = dlznikDatumNarodeniaCol.Value;
                ex.Value = exCol.Value;
                er.Value = erCol.Value;

                if (!noDlznik && invoiceExps.Count > 1)
                {
                    // standardne sumy
                    hromadnaFA = true;
                }
            }

            decimal dph = 0;
            decimal zakladDane = 0;

            for (int i = 0; i < invoiceExps.Count; i++)
            {
                var export = invoiceExps[i];

                StringItem exCol = null;
                StringItem erCol = null;
                SelectedItems dlznikCol = null;
                DateItem dlznikDatumNarodeniaCol = null;
                DecimalItem withoutVatCol = null;
                DecimalItem vatRateCol = null;
                DecimalItem vatCol = null;
                SelectedItems fopoCol = null;

                BoolItem hormadnaFAItm = export.Value["HromadnaFA"] as BoolItem;

                if (hormadnaFAItm != null)
                {
                    hormadnaFAItm.Value = hromadnaFA;
                }

                if (!hromadnaFA)
                {
                    exports.Insert(indexOfExport, export);
                    indexOfExport++;

                    int rowsCount = invoiceExps.Count;

                    TableItem table = export.Value["InvoiceLineItems"] as TableItem;

                    DecimalItem zakladZaD = export.Value["ZakladZaD"] as DecimalItem;
                    DecimalItem zakladZnD = export.Value["ZakladZnD"] as DecimalItem;
                    DecimalItem zakladBez = export.Value["ZakladBez"] as DecimalItem;
                    DecimalItem dPH_ZaD = export.Value["DPH_ZaD"] as DecimalItem;
                    DecimalItem dPH_ZnD = export.Value["DPH_ZnD"] as DecimalItem;

                    DateItem vatDate = export.Value["VATDate"] as DateItem;

                    zakladZaD.Value = 0;
                    zakladZnD.Value = 0;
                    zakladBez.Value = 0;
                    dPH_ZaD.Value = 0;
                    dPH_ZnD.Value = 0;

                    for (int j = 0; j < rowsCount; j++)
                    {
                        GetOutputLinePerInvoice(table, j, ref exCol, ref erCol, ref dlznikCol, ref dlznikDatumNarodeniaCol, ref withoutVatCol, ref vatRateCol, ref vatCol, ref fopoCol);

                        bool found = false;

                        if (vatRateCol.Value.HasValue && vatRateCol.Value == 0)
                        {
                            zakladBez.Value += withoutVatCol.Value;

                            found = true;
                        }

                        if (vatRateCol.Value.HasValue && vatRateCol.Value == ConfigurationDataStatic.GetZnizenaDan(vatDate?.Value))
                        {
                            zakladZnD.Value += withoutVatCol.Value;
                            dPH_ZnD.Value += vatCol.Value;

                            found = true;
                        }

                        if (vatRateCol.Value.HasValue && vatRateCol.Value == ConfigurationDataStatic.GetZvysenaDan(vatDate?.Value))
                        {
                            zakladZaD.Value += withoutVatCol.Value;
                            dPH_ZaD.Value += vatCol.Value;

                            found = true;
                        }

                        if (!found)
                        {
                            throw new Exception("Sadzba DPH nebola nájdená: " + (string)(vatRateCol.Value.HasValue ? vatRateCol.Value.Value.ToString() : "NaN"));
                        }
                    }

                    break;
                }
                else
                {
                    exports.Insert(indexOfExport, export);
                    indexOfExport++;

                    TableItem table = export.Value["InvoiceLineItems"] as TableItem;
                    // do exportu pojdu data iba z kontretneho riadku

                    GetOutputLinePerInvoice(table, 0, ref exCol, ref erCol, ref dlznikCol, ref dlznikDatumNarodeniaCol, ref withoutVatCol, ref vatRateCol, ref vatCol, ref fopoCol);

                    DecimalItem zakladZaD = export.Value["ZakladZaD"] as DecimalItem;
                    DecimalItem zakladZnD = export.Value["ZakladZnD"] as DecimalItem;
                    DecimalItem zakladBez = export.Value["ZakladBez"] as DecimalItem;
                    DecimalItem dPH_ZaD = export.Value["DPH_ZaD"] as DecimalItem;
                    DecimalItem dPH_ZnD = export.Value["DPH_ZnD"] as DecimalItem;

                    DateItem vatDate = export.Value["VATDate"] as DateItem;

                    zakladZaD.Value = 0;
                    zakladZnD.Value = 0;
                    zakladBez.Value = 0;
                    dPH_ZaD.Value = 0;
                    dPH_ZnD.Value = 0;

                    bool found = false;

                    if (vatRateCol.Value.HasValue && vatRateCol.Value == 0)
                    {
                        zakladBez.Value = withoutVatCol.Value;

                        zakladDane += withoutVatCol.Value.HasValue ? withoutVatCol.Value.Value : 0;

                        found = true;
                    }

                    if (vatRateCol.Value.HasValue && vatRateCol.Value == ConfigurationDataStatic.GetZnizenaDan(vatDate?.Value))
                    {
                        zakladZnD.Value = withoutVatCol.Value;
                        dPH_ZnD.Value = vatCol.Value;

                        dph += vatCol.Value.HasValue ? vatCol.Value.Value : 0;
                        zakladDane += zakladZnD.Value.HasValue ? zakladZnD.Value.Value : 0;

                        found = true;
                    }

                    if (vatRateCol.Value.HasValue && vatRateCol.Value == ConfigurationDataStatic.GetZvysenaDan(vatDate ?.Value))
                    {
                        zakladZaD.Value = withoutVatCol.Value;
                        dPH_ZaD.Value = vatCol.Value;

                        dph += vatCol.Value.HasValue ? vatCol.Value.Value : 0;
                        zakladDane += zakladZaD.Value.HasValue ? zakladZaD.Value.Value : 0;

                        found = true;
                    }

                    if (!found)
                    {
                        throw new Exception("Sadzba DPH nebola nájdená: " + (string)(vatRateCol.Value.HasValue ? vatRateCol.Value.Value.ToString() : "NaN"));
                    }
                }
            }


            for (int i = 0; i < invoiceExps.Count; i++)
            {
                var export = invoiceExps[i];

                DecimalItem dphFAItm = export.Value["DPH"] as DecimalItem;
                DecimalItem zakladDaneFAItm = export.Value["ZakladDane"] as DecimalItem;

                if (dphFAItm == null)
                {
                    dphFAItm = new DecimalItem() { Name = "DPH" };

                    export.Value.ExportItems.Add(dphFAItm);
                }

                if (zakladDaneFAItm == null)
                {
                    zakladDaneFAItm = new DecimalItem() { Name = "ZakladDane" };

                    export.Value.ExportItems.Add(zakladDaneFAItm);
                }

                if (hromadnaFA)
                {
                    zakladDaneFAItm.Value = zakladDane;
                    dphFAItm.Value = dph;
                }
            }
        }

        private static void GetOutputLinePerInvoice(TableItem table, int rowIndex, ref StringItem exCol, ref StringItem erCol, ref SelectedItems dlznikCol, ref DateItem dlznikDatumNarodeniaCol, ref DecimalItem withoutVatCol, ref DecimalItem vatRateCol, ref DecimalItem vatCol, ref SelectedItems fopoCol)
        {
            List<ExportItem> cells = table.Rows[rowIndex];

            exCol = null;
            erCol = null;
            dlznikCol = null;
            dlznikDatumNarodeniaCol = null;
            withoutVatCol = null;
            vatRateCol = null;
            vatCol = null;
            fopoCol = null;

            foreach (var cell in cells)
            {
                if (cell.Name == "ExCol")
                {
                    exCol = cell as StringItem;
                }
                if (cell.Name == "ErCol")
                {
                    erCol = cell as StringItem;
                }
                if (cell.Name == "MappedDlznikCol")
                {
                    dlznikCol = cell as SelectedItems;
                }
                if (cell.Name == "DlznikDatumNarodeniaCol")
                {
                    dlznikDatumNarodeniaCol = cell as DateItem;
                }
                if (cell.Name == "WithoutVATCol")
                {
                    withoutVatCol = cell as DecimalItem;
                }
                if (cell.Name == "VATRateCol")
                {
                    vatRateCol = cell as DecimalItem;
                }
                if (cell.Name == "VAT")
                {
                    vatCol = cell as DecimalItem;
                }
                if (cell.Name == "DlznikDruhCol")
                {
                    fopoCol = cell as SelectedItems;
                }
            }
        }

        private static void GetOutputLinePerRefundacia(TableItem table, int rowIndex, ref StringItem exCol, ref SelectedItems dlznikCol, ref DateItem dlznikDatumNarodeniaCol, ref DecimalItem withoutVatCol, ref DecimalItem vatRateCol, ref DecimalItem vatCol, ref DecimalItem amount, ref SelectedItems fopoCol, ref SelectedItems exekutorCol, ref StringItem idZmluvy, ref StringItem cisloVarky, ref DateItem datumVarky, ref StringItem idpu, ref StringItem attachmentName)
        {
            List<ExportItem> cells = table.Rows[rowIndex];

            exCol = null;
            dlznikCol = null;
            dlznikDatumNarodeniaCol = null;
            withoutVatCol = null;
            vatRateCol = null;
            vatCol = null;
            fopoCol = null;
            exekutorCol = null;
            amount = null;

            idZmluvy = null;
            cisloVarky = null;
            datumVarky = null;
            idpu = null;

            attachmentName = null;

            foreach (var cell in cells)
            {
                if (cell.Name == "ExCol")
                {
                    exCol = cell as StringItem;
                }
                if (cell.Name == "MappedDlznikCol")
                {
                    dlznikCol = cell as SelectedItems;
                }
                if (cell.Name == "DlznikDatumNarodeniaCol")
                {
                    dlznikDatumNarodeniaCol = cell as DateItem;
                }
                if (cell.Name == "WithoutVATCol")
                {
                    withoutVatCol = cell as DecimalItem;
                }
                if (cell.Name == "VATRateCol")
                {
                    vatRateCol = cell as DecimalItem;
                }
                if (cell.Name == "VAT")
                {
                    vatCol = cell as DecimalItem;
                }
                if (cell.Name == "SumWithVATCol")
                {
                    amount = cell as DecimalItem;
                }
                if (cell.Name == "DlznikDruhCol")
                {
                    fopoCol = cell as SelectedItems;
                }
                if (cell.Name == "ExekutorCol")
                {
                    exekutorCol = cell as SelectedItems;
                }

                if (cell.Name == "IdZmluvyCol")
                {
                    idZmluvy = cell as StringItem;
                }

                if (cell.Name == "IdVarkyCol")
                {
                    cisloVarky = cell as StringItem;
                }

                if (cell.Name == "DatumVarkyCol")
                {
                    datumVarky = cell as DateItem;
                }

                if (cell.Name == "IdpuCol")
                {
                    idpu = cell as StringItem;
                }

                if (cell.Name == "AttachmentNameCol")
                {
                    attachmentName = cell as StringItem;
                }
            }

            if (vatRateCol == null)
            {
                vatRateCol = new DecimalItem()
                {
                    Exportable = true,
                    Name = "VATRateCol"
                };

                cells.Add(vatRateCol);
            }

            if (vatCol == null)
            {
                vatCol = new DecimalItem()
                {
                    Exportable = true,
                    Name = "VAT"
                };

                cells.Add(vatCol);
            }

            if (withoutVatCol == null)
            {
                withoutVatCol = new DecimalItem()
                {
                    Exportable = true,
                    Name = "WithoutVATCol"
                };

                cells.Add(withoutVatCol);
            }
        }

        public void OnBeforeConfirmBatch(FullBatchInfo batchInfo, BatchObjectData batchObjectData, string pluginConfigurationString)
        {
            ConfigureObject(pluginConfigurationString);

            ExekucieDocPlugin.ConfigureStaticVariables(batchObjectData);

            invoiceBatchPlugin.OnBeforeConfirmBatch(batchInfo, batchObjectData, ConfigurationDataStatic.InvoicePluginConfigurationString);
        }

        public void OnBeforeExportDocuments(FullBatchInfo batchInfo, BatchObjectData batchObjectData, string pluginConfigurationString)
        {
            ExekucieDocPlugin docPlugin = new ExekucieDocPlugin();
            docPlugin.Configuration = batchObjectData;

            ConfigureObject(pluginConfigurationString);

            ExekucieDocPlugin.ConfigureStaticVariables(batchObjectData);

            invoiceBatchPlugin.OnBeforeExportDocuments(batchInfo, batchObjectData, ConfigurationDataStatic.InvoicePluginConfigurationString);

            // reorder documents
            int indexOfCorrectIndexer = 0;

            for (int i = 0; i < batchInfo.Documents.Count; i++)
            {
                string dataFilePath = DocumentObject.GetDataFilePath(batchInfo.Documents[i]);

                if (File.Exists(dataFilePath))
                {
                    IndexerViewModel indexer = ObjectSerializer.ObjectSerializer.Load<IndexerViewModel>(dataFilePath);

                    if (indexer.Name.ToLower() != "priloha" &&
                        indexer.Name.ToLower() != "dolozka")
                    {
                        indexOfCorrectIndexer = i;
                        break;
                    }
                }
            }

            if (indexOfCorrectIndexer > 0)
            {
                DocumentInfo docInfo = batchInfo.Documents[indexOfCorrectIndexer];
                batchInfo.Documents.Remove(docInfo);
                batchInfo.Documents.Insert(0, docInfo);

                int index = 0;

                foreach (var doc in batchInfo.Documents)
                {
                    doc.Index = index;
                    index++;
                }
            }
        }

        public void OnExportFailed(FullBatchInfo batchInfo, BatchObjectData batchObjectData, string pluginConfigurationString)
        {
            ConfigureObject(pluginConfigurationString);

            ExekucieDocPlugin.ConfigureStaticVariables(batchObjectData);

            invoiceBatchPlugin.OnExportFailed(batchInfo, batchObjectData, ConfigurationDataStatic.InvoicePluginConfigurationString);
        }

        public string Setup(BatchObjectData batchConfiguration, string configurationString, MainProperties mainProperties, List<IBatchExport> previousPlugins)
        {
            try
            {
                ConfigurationDataExekucie dt = GetConfigurationData(configurationString);

                if (dt == null)
                {
                    dt = new ConfigurationDataExekucie();
                }

                ConfigurationExekucieViewModel model = new ConfigurationExekucieViewModel(batchConfiguration, mainProperties, previousPlugins, invoiceBatchPlugin);
                ConfigurationExekucieView view = new ConfigurationExekucieView();

                model.ConfigurationData = dt;

                view.DataContext = model;

                bool? ret = view.ShowDialog();

                if (ret != null && ret.HasValue && ret.Value)
                {
                    return CryptConfigurationDataToString(model.ConfigurationData);
                }
            }
            catch (Exception ex)
            {
                GScanEnterprise.Assets.Dialogs.MyMessageBox.Show(ex.ToString(), "GScan", true);
            }

            return configurationString;
        }

        private string CryptConfigurationDataToString(ConfigurationDataExekucie data)
        {
            return AESEncrypt(Gradient.ObjectSerializer.ObjectSerializer.Save<ConfigurationDataExekucie>(data).InnerXml);
        }

        static public string AESEncrypt(string dataToEncrypt)
        {
            List<string> ret = new List<string>();

            byte[] binaryData = System.Text.UTF8Encoding.UTF8.GetBytes(dataToEncrypt);

            using (MemoryStream ms = new MemoryStream())
            {
                using (var cs = new CryptoStream(ms, privateKey.CreateEncryptor(), CryptoStreamMode.Write))
                {
                    cs.Write(binaryData, 0, binaryData.Length);
                    cs.Close();
                }

                return Convert.ToBase64String(ms.ToArray());
            }
        }

        public static ConfigurationDataExekucie GetConfigurationData(string configurationString)
        {
            ConfigurationDataExekucie data = null;

            if (!string.IsNullOrEmpty(configurationString))
            {
                try
                {
                    data = CreateConfigurationDataFromCryptedString(configurationString);
                }
                catch
                {
                    // spatna kompatibilita
                    try
                    {
                        XmlDocument doc = new XmlDocument();
                        doc.LoadXml(configurationString);

                        data = ObjectSerializer.ObjectSerializer.Load<ConfigurationDataExekucie>(doc);
                    }
                    catch
                    {
                        data = new ConfigurationDataExekucie();
                    }
                }
            }
            else
            {
                data = new ConfigurationDataExekucie();
            }

            if (data.IDDocTypesToKeepZamestnavatel == null || data.IDDocTypesToKeepZamestnavatel.Count == 0)
            {
                data.IDDocTypesToKeepZamestnavatel = new List<int>()
                {
                    1,2,3,4,5,6,7,8,44
                };

            }

            return data;
        }

        static public ConfigurationDataExekucie CreateConfigurationDataFromCryptedString(string configurationString)
        {
            XmlDocument doc = new XmlDocument();
            doc.LoadXml(AESDecrypt(configurationString));

            return ObjectSerializer.ObjectSerializer.Load<ConfigurationDataExekucie>(doc);
        }

        static public string AESDecrypt(string dataToDecrypt)
        {
            byte[] binaryData = Convert.FromBase64String(dataToDecrypt);

            using (MemoryStream ms = new MemoryStream())
            {
                using (var cs = new CryptoStream(ms, privateKey.CreateDecryptor(), CryptoStreamMode.Write))
                {
                    cs.Write(binaryData, 0, binaryData.Length);
                    cs.Close();
                }

                return System.Text.UTF8Encoding.UTF8.GetString(ms.ToArray());
            }
        }

        #region SPISOVKA

        static internal void ExportToRegistry(FullBatchInfo batchInfo, ExportObject exportObject, DataRow povinnyData, bool exportToPodatelnaOnly, bool checkWasChecked, List<IntegerItem> documentTypes, string invoiceNumber, string variableSymbol, string exekutorICO, int invoiceDocType, StringBuilder logData, bool kopiaNaVedomie)
        {
            if (exportObject["SpisovaSluzbaErrorID"] == null)
            {
                IntegerItem notExistsNew = new IntegerItem()
                {
                    Name = "SpisovaSluzbaErrorID",
                    Exportable = true,
                    Value = 0
                };

                exportObject.ExportItems.Add(notExistsNew);
            }

            logData.AppendLine("ExportToRegistry: " + batchInfo.BatchName);

            bool tryToSendToPodatelna = exportToPodatelnaOnly;

            string idUzivatela = ExekucieBatchPlugin.ConfigurationDataStatic.UserCode;
            string zdrojUzivatela = ExekucieBatchPlugin.ConfigurationDataStatic.UserIDSource;
            string kodExtAplikacie = ExekucieBatchPlugin.ConfigurationDataStatic.ExternAppCode;

            int mailxID = -1;
            string fileName = string.Empty;

            if (exportObject["OriginalFileName"] != null && exportObject["OriginalFileName"] is StringItem)
            {
                StringItem tempFileName = exportObject["OriginalFileName"] as StringItem;

                if (!string.IsNullOrEmpty(tempFileName.Value))
                {
                    fileName = tempFileName.Value;

                    if (!int.TryParse(fileName, out mailxID))
                    {
                        mailxID = -1;
                    }
                }
            }

            RegistraturaSVC svc = new RegistraturaSVC()
            {
                IgnoreCredentials = ExekucieBatchPlugin.ConfigurationDataStatic.IgnoreCredetials,
                RegistraturaUrl = ExekucieBatchPlugin.ConfigurationDataStatic.GetRegistryUrl(),
                SystemUrl = ExekucieBatchPlugin.ConfigurationDataStatic.GetSystemUrl(),
                LogonName = ExekucieBatchPlugin.ConfigurationDataStatic.LogonName,
                Password = ExekucieBatchPlugin.ConfigurationDataStatic.Password,
                Domain = ExekucieBatchPlugin.ConfigurationDataStatic.Domain
            };

            using (MIS_Registratura_WSService regSVC = svc.GetMisRegistraturaWS())
            {
                using (MIS_System_WSService sysSVC = svc.GetMisSystemWS())
                {
                    int? iKkontakt = null;
                    int? iSpisxID = null;
                    string kodUzivatela = null;
                    int? dlznikID = null;
                    int pracoviskoID = 0;
                    int pracoviskoIDInvoice = 0;
                    int? pracovnikID = 0;
                    int pracovnikIDInvoice = 0;
                    string error = string.Empty;
                    DAJZAZNAM_ttHodnotyRow[] rowsDajZaznam = null;
                    int? pocetZaznamovNajdiZaznam = 0;
                    NAJDIZAZNAM_ttZaznamyRow[] rowsNajdiZaznam = null;
                    NAJDIZAZNAM_ttHodnotyRow[] valuesNajdiZaznam = null;

                    string header = exportObject["Popis"] != null && exportObject["Popis"] is StringItem ? (exportObject["Popis"] as StringItem).Value : string.Empty;
                    string comment = exportObject["Poznamka"] != null && exportObject["Poznamka"] is StringItem ? (exportObject["Poznamka"] as StringItem).Value : string.Empty;

                    string typZodpovednejOsoby = "správca";

                    bool containsDolozka = false;

                    string headerCommnent = string.Empty;

                    if (!string.IsNullOrEmpty(header))
                    {
                        headerCommnent = header;
                        header = string.Empty;
                    }

                    if (string.IsNullOrEmpty(header))
                    {
                        string rc = string.Empty;
                        string datumNarodenia = string.Empty;
                        string menoPovinneho = string.Empty;
                        string ico = string.Empty;

                        if (povinnyData != null)
                        {
                            rc = povinnyData["s_rc"];
                            DateTime? datumNarodeniaDate = GetDatumNarodenia(rc);
                            if (datumNarodeniaDate.HasValue)
                            {
                                datumNarodenia = datumNarodeniaDate.Value.ToString("dd.MM.yyyy");
                            }

                            menoPovinneho = (string.IsNullOrEmpty(povinnyData["s_partner_nazov"]) ? povinnyData["s_priezvisko"] : povinnyData["s_partner_nazov"]);

                            ico = string.IsNullOrEmpty(povinnyData["s_ico"]) ? string.Empty : povinnyData["s_ico"];
                        }

                        header = GetHeaderByDocTypeID(batchInfo, documentTypes, menoPovinneho, rc, datumNarodenia, invoiceNumber, variableSymbol, ico, invoiceDocType, out typZodpovednejOsoby, out containsDolozka, exportObject);

                        if (string.IsNullOrEmpty(header))
                        {
                            throw new Exception("Empty header: " + (povinnyData == null ? "NULL" : (string.IsNullOrEmpty(povinnyData.ID) ? "EMPTY" : povinnyData.ID.ToString())));
                        }
                    }
                    else
                    {
                        throw new Exception("Not empty header");
                    }

                    if (!exportToPodatelnaOnly)
                    {
                        // RZ_uprav_polia
                        error = AktualizaciaZaznamu(regSVC, idUzivatela, zdrojUzivatela, kodExtAplikacie, mailxID, header, (headerCommnent + " " + comment).Trim());

                        if (error != null && error.ToUpper() != "OK")
                        {
                            logData.AppendLine("RZ_uprav_polia, error: " + error);

                            if (error.StartsWith("1001"))
                            {
                                tryToSendToPodatelna = true;
                            }
                            else
                            {
                                throw new Exception("RZ_uprav_polia: " + error);
                            }
                        }
                        else
                        {
                            logData.AppendLine("RZ_uprav_polia, OK: " + header);
                        }

                        if (!tryToSendToPodatelna)
                        {
                            // KONTAKTY_VYTVOR - vytvorenie kontaktu
                            if (/*exportObject["DlznikOutID"] != null && exportObject["DlznikOutID"] is IntegerItem*/ povinnyData != null)
                            {
                                //IntegerItem dlznikId = exportObject["DlznikOutID"] as IntegerItem;

                                if (/*dlznikId != null && dlznikId.Value.HasValue*/ !string.IsNullOrEmpty(povinnyData.ID))
                                {
                                    string id = povinnyData.ID;

                                    //SelectedItems fopoItem = exportObject["Fopo"] as SelectedItems;

                                    string cOsoDruh = "FO";

                                    //if (fopoItem != null && fopoItem.Values != null && fopoItem.Values.Count > 0 && !string.IsNullOrEmpty(fopoItem.Values[0].Id))
                                    //{
                                    //    if (fopoItem.Values[0].Id == "FO" ||
                                    //        fopoItem.Values[0].Id == "PO" ||
                                    //        fopoItem.Values[0].Id == "ZL")
                                    //    {
                                    //        cOsoDruh = fopoItem.Values[0].Id;
                                    //    }
                                    //}

                                    if (!string.IsNullOrEmpty(povinnyData["FopoVal"]))
                                    {
                                        cOsoDruh = povinnyData["FopoVal"];
                                    }

                                    error = ExportContactToRegistry(regSVC, idUzivatela, zdrojUzivatela, kodExtAplikacie, id, ref povinnyData, cOsoDruh, out iKkontakt);

                                    if (povinnyData == null)
                                    {
                                        logData.AppendLine("KONTAKTY_VYTVOR (povinnyData == null)");

                                        throw new Exception("Džník nebol nájdený!");
                                    }

                                    string dlznikInfo = "ID: " + povinnyData["dlznik_id"] + ", " + (string.IsNullOrEmpty(povinnyData["s_partner_nazov"]) ? povinnyData["s_priezvisko"] : povinnyData["s_partner_nazov"]);

                                    if (error != null && error.ToUpper() != "OK")
                                    {
                                        logData.AppendLine("KONTAKTY_VYTVOR, error: " + error);

                                        throw new Exception("KONTAKTY_VYTVOR: " + error + "\n" + dlznikInfo);
                                    }

                                    int tempDlznikID = -1;

                                    if (!int.TryParse(povinnyData["dlznik_id"], out tempDlznikID))
                                    {
                                        logData.AppendLine("KONTAKTY_VYTVOR (dlznik_id missing)");

                                        throw new Exception("KONTAKTY_VYTVOR: dlznik_id missing, " + dlznikInfo);
                                    }

                                    dlznikID = tempDlznikID;

                                    if (exportObject.IndexerName == "Invoices" || exportObject.IndexerName == "Refundacie" || exportObject.IndexerName == "RefundacieSP")
                                    {
                                        // iba na spravcu
                                        kodUzivatela = povinnyData["nl_zamestnanec_id"];
                                    }
                                    else
                                    {
                                        if (containsDolozka)
                                        {
                                            // ak dolozka potom na spravcu
                                            kodUzivatela = povinnyData["nl_zamestnanec_id"];
                                        }
                                        else
                                        {
                                            if (typZodpovednejOsoby == "právnik")
                                            {
                                                kodUzivatela = povinnyData["nl_pravnik_id"];
                                            }
                                            else
                                            {
                                                kodUzivatela = povinnyData["nl_zamestnanec_id"];
                                            }
                                        }
                                    }

                                    logData.AppendLine("RZ_uprav_polia, OK: kodUzivatel = " + kodUzivatela);
                                }
                                else
                                {
                                    throw new Exception("Dlžník nie je nastavený!");
                                }
                            }
                            else
                            {
                                if (exportObject.IndexerName == "Invoices" || exportObject.IndexerName == "Refundacie" || exportObject.IndexerName == "RefundacieSP")
                                {

                                    logData.AppendLine("Iba na spravcu");
                                    // iba na spravcu
                                    kodUzivatela = null;
                                }
                                else
                                {
                                    throw new Exception("Dlžník nie je nájdený!");
                                }
                            }


                            if (exportObject.IndexerName != "Invoices" && exportObject.IndexerName != "Refundacie" && exportObject.IndexerName != "RefundacieSP")
                            {

                                // Spisy_SK_VytvorPodlaIDDlznika - vytvorenie spisu
                                error = VytvorPodlaIDDlznika(regSVC, idUzivatela, zdrojUzivatela, kodExtAplikacie, dlznikID, iKkontakt, kodUzivatela, out iSpisxID);

                                if (error != null && error.ToUpper() != "OK")
                                {
                                    logData.AppendLine("Spisy_SK_VytvorPodlaIDDlznika, error: " + error);

                                    if (error.StartsWith("1002") || error.StartsWith("1003") || error.StartsWith("1006"))
                                    {
                                        tryToSendToPodatelna = true;
                                    }
                                    else
                                    {
                                        throw new Exception("Spisy_SK_VytvorPodlaIDDlznika: " + error);
                                    }
                                }
                                else
                                {
                                    logData.AppendLine("Spisy_SK_VytvorPodlaIDDlznika, OK: " + header);
                                }

                                if (!tryToSendToPodatelna)
                                {
                                    // DAJZAZNAM - zistenie pracoviska
                                    error = DajZaznam(sysSVC, idUzivatela, zdrojUzivatela, kodExtAplikacie, iSpisxID, out rowsDajZaznam);

                                    if (error != null && error.ToUpper() != "OK")
                                    {
                                        logData.AppendLine("DAJZAZNAM, error: " + error);

                                        throw new Exception("DAJZAZNAM: " + error);
                                    }

                                    if (rowsDajZaznam == null || rowsDajZaznam.Length == 0)
                                    {
                                        logData.AppendLine("DAJZAZNAM, error: no rows returned!");

                                        throw new Exception("DAJZAZNAM: no rows returned!");
                                    }
                                    else
                                    {
                                        string pracoviskoIDString = rowsDajZaznam[0].cHodnota;

                                        if (string.IsNullOrEmpty(pracoviskoIDString))
                                        {
                                            logData.AppendLine("DAJZAZNAM, error: pracoviskoID is empty!");

                                            throw new Exception("DAJZAZNAM: pracoviskoID is empty!");
                                        }

                                        if (!int.TryParse(pracoviskoIDString, out pracoviskoID))
                                        {
                                            logData.AppendLine("DAJZAZNAM, error: pracoviskoID incorrect format!");

                                            throw new Exception("DAJZAZNAM: pracoviskoID incorrect format!");
                                        }
                                    }

                                    logData.AppendLine("DAJZAZNAM, OK: kodUzivatel = " + pracoviskoID.ToString());
                                }
                            }

                            if (!tryToSendToPodatelna)
                            {
                                if (!string.IsNullOrEmpty(kodUzivatela) || (exportObject.IndexerName != "Invoices" && exportObject.IndexerName != "Refundacie" && exportObject.IndexerName != "RefundacieSP"))
                                {
                                    // kod uzivatela moze byt prazdny iba pre faktury

                                    // NAJDIZAZNAM - zistenie pracovnika
                                    error = NajdiZaznam(sysSVC, idUzivatela, zdrojUzivatela, kodExtAplikacie, kodUzivatela, out pocetZaznamovNajdiZaznam, out rowsNajdiZaznam, out valuesNajdiZaznam);

                                    if (error != null && error.ToUpper() != "OK")
                                    {
                                        logData.AppendLine("NAJDIZAZNAM, error: " + error);

                                        throw new Exception("NAJDIZAZNAM: " + error);
                                    }

                                    if (rowsNajdiZaznam == null || rowsNajdiZaznam.Length == 0 || pocetZaznamovNajdiZaznam <= 0)
                                    {
                                        // throw new Exception("NAJDIZAZNAM: no rows returned!");

                                        pracovnikID = 0;
                                    }
                                    else
                                    {
                                        if (valuesNajdiZaznam == null || valuesNajdiZaznam.Length == 0)
                                        {
                                            logData.AppendLine("NAJDIZAZNAM, error: no values returned!");

                                            throw new Exception("NAJDIZAZNAM: no values returned!");
                                        }

                                        string pracovnikIDString = rowsNajdiZaznam[0].IDZaznamu;

                                        int pracovnikIDTemp = -1;

                                        if (!int.TryParse(pracovnikIDString, out pracovnikIDTemp))
                                        {
                                            logData.AppendLine("NAJDIZAZNAM, error: pracovnikID incorrect format!");

                                            throw new Exception("NAJDIZAZNAM: pracovnikID incorrect format!");
                                        }

                                        pracovnikID = pracovnikIDTemp;

                                        logData.AppendLine("NAJDIZAZNAM, OK: pracovnikID = " + pracovnikIDTemp.ToString());
                                    }
                                }
                                else
                                {
                                    pracovnikID = 0;
                                }

                                if (pracovnikID != 0 && (exportObject.IndexerName != "Invoices" && exportObject.IndexerName != "Refundacie" && exportObject.IndexerName != "RefundacieSP"))
                                {
                                    ORGANIZACNEJEDNOTKYUZIVATELA_DAJZOZNAM_ttOrganizacneJednotkyUzivatelaRow[] zoznamOrgJednotky = null;

                                    error = sysSVC.ORGANIZACNEJEDNOTKYUZIVATELA_DAJZOZNAM(
                                        idUzivatela,
                                        zdrojUzivatela,
                                        kodExtAplikacie,
                                        pracovnikID,
                                        out zoznamOrgJednotky);

                                    if (error != null && error.ToUpper() != "OK")
                                    {
                                        logData.AppendLine("ORGANIZACNEJEDNOTKYUZIVATELA_DAJZOZNAM, error: " + error);

                                        throw new Exception("ORGANIZACNEJEDNOTKYUZIVATELA_DAJZOZNAM: " + error);
                                    }

                                    logData.AppendLine("ORGANIZACNEJEDNOTKYUZIVATELA_DAJZOZNAM, OK");

                                    if (zoznamOrgJednotky != null && zoznamOrgJednotky.Length > 0)
                                    {
                                        foreach (var orgJednotka in zoznamOrgJednotky)
                                        {
                                            if (orgJednotka != null && !string.IsNullOrEmpty(orgJednotka.cPriznak) && orgJednotka.cPriznak.ToUpper().Contains("M"))
                                            {
                                                logData.AppendLine("ORGANIZACNEJEDNOTKYUZIVATELA_DAJZOZNAM, OK: zoznamOrgJednotky.s_GrouID = " + ((orgJednotka.s_GrouID != null && orgJednotka.s_GrouID.HasValue) ? orgJednotka.s_GrouID.ToString() : string.Empty) + ", zoznamOrgJednotky.cPriznak = " + (orgJednotka.cPriznak != null ? orgJednotka.cPriznak : string.Empty));

                                                if (orgJednotka.s_GrouID.HasValue && orgJednotka.s_GrouID.Value != pracoviskoID)
                                                {
                                                    pracoviskoID = orgJednotka.s_GrouID.Value;

                                                    error = regSVC.Spisy_uprav_poslinapracovisko(
                                                        idUzivatela,
                                                        zdrojUzivatela,
                                                        kodExtAplikacie,
                                                        iSpisxID,
                                                        pracoviskoID,
                                                        pracovnikID);

                                                    if (error != null && error.ToUpper() != "OK")
                                                    {
                                                        logData.AppendLine("Spisy_uprav_poslinapracovisko, error: " + error);

                                                        throw new Exception("Spisy_uprav_poslinapracovisko: " + error);
                                                    }

                                                    logData.AppendLine("Spisy_uprav_poslinapracovisko, OK");
                                                }

                                                break;
                                            }
                                        }
                                    }
                                }


                                if (exportObject.IndexerName != "Invoices" && exportObject.IndexerName != "Refundacie" && exportObject.IndexerName != "RefundacieSP")
                                {
                                    // RZ_uprav_poslinapracovisko - Odoslanie RZ na pracovisko
                                    error = PosliNaPracovisko(regSVC, idUzivatela, zdrojUzivatela, kodExtAplikacie, mailxID, pracoviskoID, pracovnikID);

                                    if (error != null && error.ToUpper() != "OK" && error.StartsWith("1005"))
                                    {
                                        logData.AppendLine("RZ_uprav_poslinapracovisko, error: " + error);

                                        error = PosliNaPracovisko(regSVC, idUzivatela, zdrojUzivatela, kodExtAplikacie, mailxID, pracoviskoID, 0);

                                        if (error != null && error.ToUpper() != "OK")
                                        {
                                            logData.AppendLine("RZ_uprav_poslinapracovisko (0), error: " + error);
                                        }
                                    }
                                    else
                                    {
                                        logData.AppendLine("RZ_uprav_poslinapracovisko, OK: pracovnikID = " + (pracovnikID.HasValue ? pracovnikID.ToString() : "NULL") + ", pracoviskoID = " + pracoviskoID.ToString());
                                    }
                                }
                                else
                                {
                                    // ID Odbor ekonomiky je 634(WS - ORGANIZACNEJEDNOTKY_DAJZOZNAM)
                                    // ID Šimoničová je 783(WS - ZOZNAMUZIVATELOV_DAJZOZNAM)
                                    pracoviskoIDInvoice = ExekucieBatchPlugin.ConfigurationDataStatic.PracoviskoIDInvoice;
                                    pracovnikIDInvoice = ExekucieBatchPlugin.ConfigurationDataStatic.PracovnikIDInvoice;

                                    if (invoiceDocType == 1) // danove doklady
                                    {
                                        pracovnikIDInvoice = 0;
                                    }

                                    // RZ_uprav_poslinapracovisko - Odoslanie RZ na pracovisko
                                    error = PosliNaPracovisko(regSVC, idUzivatela, zdrojUzivatela, kodExtAplikacie, mailxID, pracoviskoIDInvoice, pracovnikIDInvoice);

                                    if (error != null && error.ToUpper() != "OK")
                                    {
                                        logData.AppendLine("RZ_uprav_poslinapracovisko (invoice), error: " + error);
                                    }
                                    else
                                    {
                                        logData.AppendLine("RZ_uprav_poslinapracovisko (invoice), OK: pracovnikID = " + pracovnikIDInvoice.ToString() + ", pracoviskoID = " + pracoviskoIDInvoice.ToString());
                                    }
                                }

                                if (error != null && error.ToUpper() != "OK")
                                {
                                    throw new Exception("RZ_uprav_poslinapracovisko: " + error);
                                }

                                if (exportObject.IndexerName != "Invoices" && exportObject.IndexerName != "Refundacie" && exportObject.IndexerName != "RefundacieSP")
                                {
                                    // RZ_uprav_nastavspis - Zaspisovanie RZ
                                    error = NastavSpis(regSVC, idUzivatela, zdrojUzivatela, kodExtAplikacie, mailxID, iSpisxID);

                                    if (error != null && error.ToUpper() != "OK")
                                    {
                                        logData.AppendLine("RZ_uprav_nastavspis, error: " + error);

                                        throw new Exception("RZ_uprav_nastavspis: " + error);
                                    }

                                    logData.AppendLine("RZ_uprav_nastavspis: " + (iSpisxID.HasValue ? iSpisxID.ToString() : "NULL"));
                                }
                                else
                                {
                                    if (pracovnikID != null && pracovnikID.HasValue && kopiaNaVedomie && povinnyData != null && !string.IsNullOrEmpty(povinnyData.ID))
                                    {
                                        // RZ_kopia_na_vedomie - Kopia na vedomie
                                        error = KopiaNaVedomie(regSVC, idUzivatela, zdrojUzivatela, kodExtAplikacie, mailxID, pracovnikID);

                                        bool doPodatelne = false;

                                        if (error != null && error.Trim().StartsWith("1006 -"))
                                        {
                                            if (exportObject["SpisovaSluzbaErrorID"] != null)
                                            {
                                                IntegerItem notExists = exportObject["SpisovaSluzbaErrorID"] as IntegerItem;

                                                if (notExists != null)
                                                {
                                                    logData.AppendLine("RZ_kopia_na_vedomie - IGNORED ERROR, error: " + error);
                                                    notExists.Value = 1;
                                                }
                                            }
                                            else
                                            {
                                                throw new Exception("Field SpisovaSluzbaErrorID does no exist: " + error);
                                            }

                                            // kopia na vedomie na podatelnu
                                            error = KopiaNaVedomie(regSVC, idUzivatela, zdrojUzivatela, kodExtAplikacie, mailxID, ExekucieBatchPlugin.ConfigurationDataStatic.PracovnikIDPodatelna);

                                            doPodatelne = true;
                                        }

                                        if (error != null && error.ToUpper() != "OK")
                                        {
                                            logData.AppendLine("RZ_kopia_na_vedomie, error: " + error);

                                            throw new Exception("RZ_kopia_na_vedomie: " + error);
                                        }

                                        if (!doPodatelne)
                                        {
                                            logData.AppendLine("RZ_kopia_na_vedomie: " + (pracovnikID.HasValue ? pracovnikID.ToString() : "NULL"));
                                        }
                                        else
                                        {
                                            logData.AppendLine("RZ_kopia_na_vedomie: " + ExekucieBatchPlugin.ConfigurationDataStatic.PracovnikIDPodatelna.ToString());
                                        }
                                    }
                                }
                            }
                        }
                    }

                    if (tryToSendToPodatelna)
                    {
                        string status = "";

                        if (!checkWasChecked)
                        {
                            // RZ_uprav_poslinapracovisko - Odoslanie RZ na pracovisko
                            error = PosliNaPracovisko(regSVC, idUzivatela, zdrojUzivatela, kodExtAplikacie, mailxID, ExekucieBatchPlugin.ConfigurationDataStatic.PracoviskoIDPodatelna, ExekucieBatchPlugin.ConfigurationDataStatic.PracovnikIDPodatelna);

                            status = "Standard";
                        }
                        else
                        {
                            error = PosliNaPracovisko(regSVC, idUzivatela, zdrojUzivatela, kodExtAplikacie, mailxID, ExekucieBatchPlugin.ConfigurationDataStatic.PracoviskoIDPodatelnaCheckbox, ExekucieBatchPlugin.ConfigurationDataStatic.PracovnikIDPodatelnaCheckbox);

                            status = "CheckBox";
                        }


                        if (error != null && error.ToUpper() != "OK")
                        {
                            logData.AppendLine("RZ_uprav_poslinapracovisko: (" + status + "), error: " + error);

                            throw new Exception("RZ_uprav_poslinapracovisko (" + status + "): " + error);
                        }

                        logData.AppendLine("RZ_uprav_poslinapracovisko: (" + status + ")");
                    }

                    bool posliRZVybav = false;
                    bool isExekutor = false;

                    foreach (var exekutor in ExekucieDocPlugin.Exekutori)
                    {
                        if (!string.IsNullOrEmpty(exekutor["s_ico"]))
                        {
                            string tempICO = exekutor["s_ico"].Replace(" ", "").Trim().ToUpper();

                            if (tempICO == exekutorICO)
                            {
                                isExekutor = true;
                                break;
                            }
                        }
                    }

                    if (documentTypes != null)
                    {
                        if (documentTypes.Count == 1 &&
                            documentTypes[0].Value.HasValue &&
                            documentTypes[0].Value.Value == 47 /*Upovedomenie o zastaveni starej exekucie */)
                        {
                            posliRZVybav = true;
                        }
                        else
                        {
                            bool hasInvoice = false;
                            bool hasUpovedomenie47 = false;

                            foreach (var docType in documentTypes)
                            {
                                if (docType.Value.HasValue &&
                                    docType.Value.Value == 47 /*Upovedomenie o zastaveni starej exekucie */)
                                {
                                    hasUpovedomenie47 = true;
                                }

                                if (docType.Value.HasValue &&
                                    docType.Value.Value == ConfigurationDataStatic.InvoiceSubDocTypeID /*Faktura */)
                                {
                                    hasInvoice = true;
                                }
                            }

                            if (hasUpovedomenie47 && !hasInvoice)
                            {
                                posliRZVybav = true;
                            }
                        }
                    }

                    //if (isExekutor && posliRZVybav /*&& !string.IsNullOrEmpty(ExekucieBatchPlugin.ConfigurationDataStatic.ICOSocialnaPoistovna)*/)
                    //{
                    //    error = RZUpravVybav(regSVC, idUzivatela, zdrojUzivatela, kodExtAplikacie, mailxID, 1 /* ad acta */);

                    //    if (error != null && error.ToUpper() != "OK")
                    //    {
                    //        logData.AppendLine("RZ_uprav_vybav, error: " + error + ", iSposobVybavenia = 1");

                    //        throw new Exception("RZ_uprav_vybav: " + error);
                    //    }

                    //    logData.AppendLine("RZ_uprav_vybav, iSposobVybavenia = 1");
                    //}
                }
            }
        }

        static private string KopiaNaVedomie(MIS_Registratura_WSService regSVC, string idUzivatela, string zdrojUzivatela, string kodExtAplikacie, int mailxID, int? pracovnikDlznika)
        {
            return regSVC.RZ_kopia_na_vedomie(idUzivatela, zdrojUzivatela, kodExtAplikacie, mailxID, pracovnikDlznika, string.Empty, false, false, false);
        }

        static private string GetHeaderByDocTypeID(FullBatchInfo batchInfo, List<IntegerItem> docTypes, string menoPovinneho, string rc, string datumNarodenia, string invoiceNumber, string variableSymbol, string ico, int invoiceDocType, out string typZodpovednejOsoby, out bool containsDolozka, ExportObject exportObject)
        {
            typZodpovednejOsoby = null;
            containsDolozka = false;

            string stateFile = Path.Combine(batchInfo.BatchesPath, batchInfo.BatchName, "ObsahujeDolozkuPravoplatnosti.txt");

            if (File.Exists(stateFile))
            {
                containsDolozka = true;

                bool docTypesContainsDolozka = false;
                
                int dolozkaIDDokument = -1;

                foreach (var docType in docTypes)
                {
                    foreach (var doc in ExekucieDocPlugin.GetSubDocumentTypes(exportObject))
                    {
                        if (doc["id_hlavny_dokument"] == ConfigurationDataStatic.IdDolozka.ToString())
                        {
                            if( !int.TryParse(doc.ID, out dolozkaIDDokument) )
                            {
                                dolozkaIDDokument = -1;
                            }

                            if (doc.ID == docType.Value.Value.ToString())
                            {
                                docTypesContainsDolozka = true;

                                break;
                            }
                        }
                    }
                }

                if (!docTypesContainsDolozka && dolozkaIDDokument >= 0 )
                {
                    docTypes.Add(new IntegerItem() { Name = "TypDokumentuOutID", Value = dolozkaIDDokument });
                }
            }


            if (docTypes == null || docTypes.Count == 0 || !docTypes[0].Value.HasValue)
            {
                return string.Empty;
            }

            string header = string.Empty;

            foreach (var docType in docTypes)
            {
                foreach (var doc in ExekucieDocPlugin.GetSubDocumentTypes(exportObject))
                {
                    if (doc.ID == docType.Value.Value.ToString())
                    {
                        if (doc["id_hlavny_dokument"] == ConfigurationDataStatic.IdDolozka.ToString())
                        {
                            containsDolozka = true;
                        }

                        if (typZodpovednejOsoby == null)
                        {
                            typZodpovednejOsoby = doc["prideleny"].ToLower();
                        }

                        string vec = doc["vec"];

                        if (doc.ID == ConfigurationDataStatic.InvoiceSubDocTypeID.ToString()) // invoice
                        {
                            foreach (var invType in ExekucieDocPlugin.InvoiceDocTypes)
                            {
                                if (invType.ID == invoiceDocType.ToString())
                                {
                                    if (!string.IsNullOrEmpty(invType["HeaderReplaceText"]) && vec.ToUpper().StartsWith(invType["HeaderReplaceText"]))
                                    {
                                        vec = vec.Substring(invType["HeaderReplaceText"].Length).Trim();
                                    }

                                    if (!string.IsNullOrEmpty(invType["HeaderPrefix"]))
                                    {
                                        vec = invType["HeaderPrefix"] + " " + vec;
                                    }

                                    break;
                                }
                            }
                        }
                        
                        if (string.IsNullOrEmpty(header))
                        {
                            header = vec;
                        }
                        else
                        {
                            header += "; " + vec;
                        }

                        break;
                    }
                }
            }

            if (typZodpovednejOsoby == null)
            {
                typZodpovednejOsoby = "správca";
            }

            List<string> valuesToEliminate = new List<string>()
            {
                "%DATUM_NARODENIA%",
                "%RODNE_CISLO%",
                "%CISLO_FAKTURY%",
                "%FAKTURA_VS%",
                "%MENO_POVINNEHO%",
                "%ICO%"
            };

            header = header.Replace("#", "HASHTAG");

            foreach (var val in valuesToEliminate)
            {
                header = header.Replace(val, "#");

                int index = header.LastIndexOf("#");

                if (index > 0)
                {
                    for (int i = index - 1; i >= 0; i--)
                    {
                        if (header[i] == '#')
                        {
                            header = header.Remove(i, 1);
                        }
                    }
                }

                header = header.Replace("#", val);
            }

            header = header.Replace("HASHTAG", "#");

            header = header.Replace("////////", "").Replace("///////", "").Replace("//////", "").Replace("/////", "").Replace("////", "").Replace("///", "").Replace("//", "");

            header = header.Replace("\\\\\\\\\\\\\\\\", "").Replace("\\\\\\\\\\\\\\", "").Replace("\\\\\\\\\\\\", "").Replace("\\\\\\\\\\", "").Replace("\\\\\\\\", "").Replace("\\\\\\", "").Replace("\\\\", "");

            header = header.
                    Replace("%DATUM_NARODENIA%", datumNarodenia).
                    Replace("%RODNE_CISLO%", rc).
                    Replace("%CISLO_FAKTURY%", invoiceNumber).
                    Replace("%FAKTURA_VS%", variableSymbol).
                    Replace("%MENO_POVINNEHO%", menoPovinneho).
                    Replace("%ICO%", ico);

            header = header.Replace("////////", "/").Replace("///////", "/").Replace("//////", "/").Replace("/////", "/").Replace("////", "/").Replace("///", "/").Replace("//", "/");

            header = header.Replace("\\\\\\\\\\\\\\\\", "\\").Replace("\\\\\\\\\\\\\\", "\\").Replace("\\\\\\\\\\\\", "\\").Replace("\\\\\\\\\\", "\\").Replace("\\\\\\\\", "\\").Replace("\\\\\\", "\\").Replace("\\\\", "\\");

            return header.TrimEnd('\\').TrimEnd('/');
        }

        static private string NastavSpis(MIS_Registratura_WSService regSVC, string idUzivatela, string zdrojUzivatela, string kodExtAplikacie, int mailxID, int? spisID)
        {
            return regSVC.RZ_uprav_nastavspis(idUzivatela, zdrojUzivatela, kodExtAplikacie, mailxID, spisID);
        }

        static public string PosliNaPracovisko(MIS_Registratura_WSService regSVC, string idUzivatela, string zdrojUzivatela, string kodExtAplikacie, int mailxID, int idPracoviska, int? idPracovnika)
        {
            return regSVC.RZ_uprav_poslinapracovisko(idUzivatela, zdrojUzivatela, kodExtAplikacie, mailxID, idPracoviska, idPracovnika);
        }

        static public string RZUpravVybav(MIS_Registratura_WSService regSVC, string idUzivatela, string zdrojUzivatela, string kodExtAplikacie, int mailxID, int iSposobVybavenia)
        {
            return regSVC.RZ_uprav_vybav(idUzivatela, zdrojUzivatela, kodExtAplikacie, mailxID, iSposobVybavenia);
        }

        static private string NajdiZaznam(MIS_System_WSService sysSVC, string idUzivatela, string zdrojUzivatela, string kodExtAplikacie, string kodUzivatela, out int? pocetZaznamov, out NAJDIZAZNAM_ttZaznamyRow[] zaznamyRow, out NAJDIZAZNAM_ttHodnotyRow[] hodnotyRow)
        {
            NAJDIZAZNAM_ttKriteriaRow[] idPracovnikaList = new NAJDIZAZNAM_ttKriteriaRow[]
                {
                    new NAJDIZAZNAM_ttKriteriaRow()
                    {
                        cHodnota = kodUzivatela,
                        cOperator = "=",
                        cPole = "cSkratka"
                    }
                };
            NAJDIZAZNAM_ttTriedenieRow[] triedenie = new NAJDIZAZNAM_ttTriedenieRow[0];

            return sysSVC.NAJDIZAZNAM(idUzivatela, zdrojUzivatela, kodExtAplikacie, "Uzivatelia", idPracovnikaList, triedenie, 1, "s_persID", out pocetZaznamov, out zaznamyRow, out hodnotyRow);
        }

        static private string DajZaznam(MIS_System_WSService sysSVC, string idUzivatela, string zdrojUzivatela, string kodExtAplikacie, int? iSpisxID, out DAJZAZNAM_ttHodnotyRow[] rows)
        {
            return sysSVC.DAJZAZNAM(idUzivatela, zdrojUzivatela, kodExtAplikacie, "Spisy", iSpisxID.HasValue ? iSpisxID.Value.ToString() : null, "s_PersID", out rows);
        }

        static private string VytvorPodlaIDDlznika(MIS_Registratura_WSService regSVC, string idUzivatela, string zdrojUzivatela, string kodExtAplikacie, int? dlznikID, int? kontaktID, string kodUzivatela, out int? iSpisxID)
        {
            iSpisxID = null;
            return regSVC.Spisy_SK_VytvorPodlaIDDlznika(idUzivatela, zdrojUzivatela, kodExtAplikacie, dlznikID, kontaktID, kodUzivatela, out iSpisxID);
        }

        private static string AktualizaciaZaznamu(MIS_Registratura_WSService regSVC, string idUzivatela, string zdrojUzivatela, string kodExtAplikacie, int mailxID, string header, string comment)
        {
            List<RZ_uprav_polia_ttUpravyZaznamuRow> rows = new List<RZ_uprav_polia_ttUpravyZaznamuRow>();

            rows.Add(new RZ_uprav_polia_ttUpravyZaznamuRow()
            {
                cPole = "cPopisxx",
                cHodnota = header
            });

            rows.Add(new RZ_uprav_polia_ttUpravyZaznamuRow()
            {
                cPole = "cPoznamk",
                cHodnota = comment
            });

            return regSVC.RZ_uprav_polia(idUzivatela, zdrojUzivatela, kodExtAplikacie, mailxID, rows.ToArray());
        }

        static private string VytvorRZFaktura(MIS_Registratura_WSService regSVC, string idUzivatela, string zdrojUzivatela, string kodExtAplikacie,
            int? idOrganizacnaJednotka,
            int? idPracovnika,
            int? iPersIDO,
            string obsah,
            int? zodpovednaOsoba,
            out int? iMailxID)
        {
            iMailxID = null;

            return regSVC.RZ_vytvor(idUzivatela, zdrojUzivatela, kodExtAplikacie,
                idOrganizacnaJednotka,
                true,
                1, // externy RZ
                idPracovnika,
                iPersIDO,
                string.Empty,
                obsah,
                string.Empty,
                string.Empty,
                2,
                1,
                zodpovednaOsoba,
                DateTime.Today.Year,
                0,
                false,
                0,
                string.Empty,
                string.Empty,
                string.Empty,
                string.Empty,
                string.Empty,
                0,
                0,
                0,
                0,
                0,
                0,
                0,
                string.Empty,
                false,
                false,
                false,
                false,
                0,
                0,
                0,
                0,
                0,
                0,
                out iMailxID);
        }

        private static string ExportContactToRegistry(MIS_Registratura_WSService regSVC, string idUzivatela, string zdrojUzivatela, string kodExtAplikacie, string id, ref DataRow povinnyDataOut, string cOsoDruh, out int? iKontakt)
        {
            iKontakt = null;

            if (povinnyDataOut != null)
            {

                string ico = povinnyDataOut["s_ico"];
                string dic = povinnyDataOut["s_dic_2004"];
                string partnerNazov = povinnyDataOut["s_partner_nazov"];

                if (cOsoDruh == "FO")
                {
                    ico = string.Empty;
                    dic = string.Empty;
                    partnerNazov = string.Empty;
                }

                string rc = povinnyDataOut["s_rc"];
                DateTime? datumNarodenia = GetDatumNarodenia(rc);

                string ulica = povinnyDataOut["s_ulica"];
                string cislo = string.Empty;

                if (!string.IsNullOrEmpty(ulica))
                {
                    string[] parts = ulica.Split(' ');

                    if (parts.Length > 1)
                    {
                        ulica = parts[0];

                        for (int i = 1; i < parts.Length; i++)
                        {
                            var ulPart = parts[i];

                            if (ulPart.Contains("0") ||
                                ulPart.Contains("1") ||
                                ulPart.Contains("2") ||
                                ulPart.Contains("3") ||
                                ulPart.Contains("4") ||
                                ulPart.Contains("5") ||
                                ulPart.Contains("6") ||
                                ulPart.Contains("7") ||
                                ulPart.Contains("8") ||
                                ulPart.Contains("9"))
                            {
                                cislo += cislo + " " + ulPart;
                            }
                            else
                            {
                                ulica = ulica + " " + ulPart;
                            }
                        }
                    }
                }

                string iban = string.Empty;

                if (!string.IsNullOrEmpty(povinnyDataOut["s_iban"]))
                {
                    iban = povinnyDataOut["s_iban"];
                }
                else
                {
                    if (!string.IsNullOrEmpty(povinnyDataOut["s_bankovy_ucet"]) && !string.IsNullOrEmpty(povinnyDataOut["s_kod_banky"]))
                    {
                        string ucet = povinnyDataOut["s_bankovy_ucet"].Trim();
                        string kodBanky = povinnyDataOut["s_kod_banky"].Trim();

                        iban = GenerateSKK_IBANNumber(ucet.Replace(" ", ""), kodBanky.Replace(" ", ""));
                    }
                }

                return regSVC.KONTAKTY_VYTVOR(
                        idUzivatela,
                        zdrojUzivatela,
                        kodExtAplikacie,
                        string.Empty, // cCastObc,
                        string.Empty, // cCisBytu,
                        povinnyDataOut["s_mesto"],
                        string.Empty, // cPostaXx,
                        povinnyDataOut["s_psc"],
                        cislo.Trim(),
                        ulica,
                        povinnyDataOut["s_stat_oznacenie"],
                        cOsoDruh,
                        string.Empty, // cCisloOP,
                        datumNarodenia.HasValue ? datumNarodenia.Value.ToString("yyyy-MM-dd") : string.Empty,
                        dic,
                        ico,
                        povinnyDataOut["s_meno"],
                        partnerNazov,
                        povinnyDataOut["s_priezvisko"],
                        povinnyDataOut["s_rodne_priezvisko"],
                        povinnyDataOut["s_titul"],
                        povinnyDataOut["s_titul_za"],
                        povinnyDataOut["s_rc"],
                        iban,
                        string.Empty, // cOslovXx,
                        string.Empty, // cPoznamk,
                        null,
                        out iKontakt
                        );
            }

            return string.Empty;
        }

        internal static DateTime? GetDatumNarodenia(string rc)
        {
            DateTime? datumNarodenia = null;

            if (!string.IsNullOrEmpty(rc) && rc.Length == 9 || rc.Length == 10)
            {
                string y = rc.Substring(0, 2);
                string m = rc.Substring(2, 2);
                string d = rc.Substring(4, 2);

                int year, month, day;

                if (rc.Length == 9 || rc.Length == 10)
                {
                    if (int.TryParse(y, out year) && int.TryParse(m, out month) && int.TryParse(d, out day))
                    {
                        if (month > 50)
                        {
                            month = month - 50;
                        }

                        if (rc.Length == 9)
                        {
                            year += 1900;
                        }
                        else
                        {
                            if (year > 53)
                            {
                                year += 1900;
                            }
                            else
                            {
                                year += 2000;
                            }
                        }

                        try
                        {
                            datumNarodenia = new DateTime(year, month, day);
                        }
                        catch
                        {
                            datumNarodenia = null;
                        }
                    }
                }
            }

            return datumNarodenia;
        }

        static Hashtable convertTable = null;

        private static void CreateConvertTable()
        {
            if (convertTable != null)
            {
                return;
            }

            convertTable = new Hashtable();

            convertTable.Add('A', (string)"10");
            convertTable.Add('B', (string)"11");
            convertTable.Add('C', (string)"12");
            convertTable.Add('D', (string)"13");
            convertTable.Add('E', (string)"14");
            convertTable.Add('F', (string)"15");
            convertTable.Add('G', (string)"16");
            convertTable.Add('H', (string)"17");

            convertTable.Add('I', (string)"18");
            convertTable.Add('J', (string)"19");
            convertTable.Add('K', (string)"20");
            convertTable.Add('L', (string)"21");
            convertTable.Add('M', (string)"22");
            convertTable.Add('N', (string)"23");
            convertTable.Add('O', (string)"24");
            convertTable.Add('P', (string)"25");

            convertTable.Add('Q', (string)"26");
            convertTable.Add('R', (string)"27");
            convertTable.Add('S', (string)"28");
            convertTable.Add('T', (string)"29");
            convertTable.Add('U', (string)"30");
            convertTable.Add('V', (string)"31");
            convertTable.Add('W', (string)"32");
            convertTable.Add('X', (string)"33");

            convertTable.Add('Y', (string)"34");
            convertTable.Add('Z', (string)"35");
        }

        public static bool CheckSKKandCZKBankCodeFormat(string bankCode)
        {
            try
            {
                Regex regex = new Regex("[0-9]{4}");

                System.Text.RegularExpressions.Match m = regex.Match(bankCode);

                if (!m.Success || m.Value != bankCode)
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

        public static bool CheckSKKandCZKAccountNumberFormat(string accountNumber)
        {
            try
            {
                Regex regex = new Regex("[0-9]{1,6}[\\-][0-9]{2,10}|[0-9]{16}|[0-9]{2,10}");

                System.Text.RegularExpressions.Match m = regex.Match(accountNumber);

                if (!m.Success || m.Value != accountNumber)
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

        private static string GenerateSKK_IBANNumber(string accountNumber, string bankCode)
        {
            if (convertTable == null)
                CreateConvertTable();

            if (!CheckSKKandCZKAccountNumberFormat(accountNumber))
            {
                return null;
            }

            if (!CheckSKKandCZKBankCodeFormat(bankCode))
            {
                return null;
            }

            string accountNumberWithBankCode = "";
            string[] parts = accountNumber.Split('-');
            if (parts.Length < 0 && parts.Length > 2)
            {
                return null;
            }

            if (parts.Length == 1)
            {
                while (parts[0].Length < 16)
                {
                    parts[0] = '0' + parts[0];
                }

                accountNumberWithBankCode = bankCode + parts[0];
            }

            if (parts.Length == 2)
            {
                while (parts[0].Length < 6)
                {
                    parts[0] = '0' + parts[0];
                }

                while (parts[1].Length < 10)
                {
                    parts[1] = '0' + parts[1];
                }

                accountNumberWithBankCode = bankCode + parts[0] + parts[1];
            }

            string convertedIban = accountNumberWithBankCode + "282000";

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

            string rest = (98 - mod).ToString();
            while (rest.Length < 2)
            {
                rest = '0' + rest;
            }

            string iban = "SK" + rest + accountNumberWithBankCode;

            return iban;
        }

        static private string InsertRZAttachment(MIS_Registratura_WSService regSVC, string idUzivatela, string zdrojUzivatela, string kodExtAplikacie, int mailxID, string nazovDokumentu, byte[] fileBinaryData, string poznamka, out int? idNovyDokument)
        {
            return regSVC.RZ_uprav_dokumenty(idUzivatela, zdrojUzivatela, kodExtAplikacie, "novy", mailxID, 0, nazovDokumentu, poznamka, 1, 1, fileBinaryData, 0, string.Empty, string.Empty, out idNovyDokument);
        }

        #endregion
    }
}
