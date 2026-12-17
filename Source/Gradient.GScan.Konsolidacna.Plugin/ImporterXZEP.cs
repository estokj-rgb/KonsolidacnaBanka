using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using GScanInterfaces;
using Gradient.GScan.Konsolidacna.Plugin.ViewModel;
using Gradient.GScan.Konsolidacna.Plugin.View;
using System.Xml;
using GScanInterfaces.Geyser;
using System.Xml.Schema;
using System.Xml.Serialization;
using System.Globalization;
using Gradient.GScan.MainImportPlugin.ScanObject;
using System.Diagnostics;
using System.Text.RegularExpressions;
using Indexer.GScanExtension;
using Gradient.GScan.Konsolidacna.Plugin.Registratura;
using Gradient.GScan.Konsolidacna.Plugin.MisRegistratura;
using Gradient.GScan.Konsolidacna.Plugin.DBLookups;

namespace Gradient.GScan.Konsolidacna.Plugin
{
    public class ImporterXZEP : GScanInterfaces.IUniversalImportPlugin
    {
        bool isBackgroundProcessing = false;
        ConfigurationDataXZEPImport configurationData = null;
        static Dictionary<string, GScanInterfaces.Geyser.FileSystemDB> geyserImportFileSystemDBs = new Dictionary<string, FileSystemDB>();
        //static Dictionary<string, string> alreadyExportedImported = new Dictionary<string, string>();
        static Dictionary<string, Stream> lockedGeyserDocuments = new Dictionary<string, Stream>();

        static List<string> notProcessedNotSendToPodatelna = new List<string>();

        public bool GeyserMode { get; set; }

        private FileSystemDB GetBatchTypeAndDocTypeFileSystemDBName()
        {
            GScanInterfaces.Geyser.FileSystemDB ret = null;

            string fileSystemDBKey = configurationData.FileSystemFolder.ToUpper();

            lock (geyserImportFileSystemDBs)
            {
                if (!geyserImportFileSystemDBs.ContainsKey(fileSystemDBKey))
                {
                    string rootDBFolder = Path.Combine(configurationData.FileSystemFolder, "FileSystemDB", "XZEPImporter");

                    ret = new FileSystemDB(rootDBFolder, true);

                    geyserImportFileSystemDBs.Add(fileSystemDBKey, ret);
                }
                else
                {
                    ret = geyserImportFileSystemDBs[fileSystemDBKey];
                }

                return ret;
            }
        }

        private static DocumentImportToken LockFileForImport(FileSystemDB fileSystemDB, string imagesPathLocal, string filePathToImport)
        {
            lock (fileSystemDB)
            {

                string relativePath = filePathToImport;

                if (relativePath.StartsWith(imagesPathLocal.TrimEnd('\\'), StringComparison.CurrentCultureIgnoreCase))
                {
                    relativePath = relativePath.Substring(imagesPathLocal.TrimEnd('\\').Length);
                }

                DocumentImportToken importToken = new DocumentImportToken()
                {
                    Data = ObjectSerializer.ObjectSerializer.Save<string>(imagesPathLocal).InnerXml,
                    DocumentIdentifier = filePathToImport,
                    DocumentName = Path.GetFileName(filePathToImport),
                    DocumentRelativePath = relativePath,
                    BatchTypeFileName = string.Empty,
                    DocumentTypeName = string.Empty,
                    BatchID = string.Empty
                };

                string pathToToken = string.Empty;
                string pathToExistingToken = string.Empty;

                if (fileSystemDB.ExistsInDBByFullPath(importToken.DocumentIdentifier))
                {
                    FileSystemDBToken token = fileSystemDB.SearchFileInDBByFullPath(importToken.DocumentIdentifier);

                    pathToExistingToken = token.PathInFileSystemDB;
                }

                if (string.IsNullOrEmpty(pathToExistingToken))
                {
                    pathToToken = fileSystemDB.AppendTokenToTheFileSystemDB(importToken, FileSystemDBState.Imported, Path.GetFileName(importToken.DocumentIdentifier), importToken.DocumentIdentifier).ToLower();
                }
                else
                {
                    pathToToken = pathToExistingToken;
                }

                if (!lockedGeyserDocuments.ContainsKey(pathToToken.ToLower()))
                {
                    Stream fileStream = new FileStream(pathToToken, FileMode.Open, FileAccess.Read, FileShare.Read);
                    lockedGeyserDocuments.Add(pathToToken.ToLower(), fileStream);
                }

                return importToken;
            }
        }

        private static void RemoveReadOnlyFlag(string targetFileName)
        {
            System.IO.FileAttributes fileAtt = System.IO.File.GetAttributes(targetFileName);
            if (((long)fileAtt & (long)System.IO.FileAttributes.ReadOnly) > 0)
            {
                fileAtt = (System.IO.FileAttributes)((long)fileAtt - (long)System.IO.FileAttributes.ReadOnly);
                System.IO.File.SetAttributes(targetFileName, fileAtt);
            }
        }

        public bool IsBackgroundProcessing
        {
            get
            {
                return isBackgroundProcessing;
            }

            set
            {
                isBackgroundProcessing = value;
            }
        }

        public bool IsValidConnection
        {
            get
            {
                return configurationData != null;
            }
        }

        public string PluginName
        {
            get
            {
                return "Konsolidacna - XZEP importer";
            }
        }

        public string ConfigureImportDialog(object mainConfigurationData, string configurationString)
        {
            ImportSetupData mainConfig = mainConfigurationData as ImportSetupData;

            ConfigurationDataXZEPImport configData = null;

            if (!string.IsNullOrEmpty(configurationString))
            {
                try
                {
                    XmlDocument doc = new XmlDocument();
                    doc.LoadXml(configurationString);

                    configData = ObjectSerializer.ObjectSerializer.Load<Plugin.ConfigurationDataXZEPImport>(doc);
                }
                catch
                {
                    configData = new Plugin.ConfigurationDataXZEPImport();
                }
            }
            else
            {
                configData = new Plugin.ConfigurationDataXZEPImport();
            }

            ConfigurationViewModel model = new ViewModel.ConfigurationViewModel();
            ConfigurationView view = new ConfigurationView();

            model.ConfigurationData = configData;
            model.PDFResolution = mainConfig != null ? mainConfig.PdfResolution.ToString() : "200";

            view.DataContext = model;

            bool? ret = view.ShowDialog();

            if (ret != null && ret.HasValue && ret.Value)
            {
                if (mainConfig != null)
                {
                    int tempPDf = 0;

                    if (int.TryParse(model.PDFResolution, out tempPDf))
                    {
                        mainConfig.PdfResolution = tempPDf;
                    }
                }

                return ObjectSerializer.ObjectSerializer.Save<Plugin.ConfigurationDataXZEPImport>(model.ConfigurationData).InnerXml;
            }

            return configurationString;
        }

        public bool ConnectPlugin(string configurationString)
        {
            XmlDocument doc = new XmlDocument();
            doc.LoadXml(configurationString);

            configurationData = ObjectSerializer.ObjectSerializer.Load<ConfigurationDataXZEPImport>(doc);

            return true;
        }

        public ScanObjectInputMetadata GetConfiguredMetadata()
        {
            ScanObjectInputMetadata data = new ScanObjectInputMetadata();

            data.Metadata.Add(new ScanObjectMetadaObject()
            {
                Id = "OriginalInputFilePath",
                MetadataType = MetadataType.String,
                Name = "OriginalInputFilePath",
                Title = "Original input file path",
                Tag = ""
            });

            data.Metadata.Add(new ScanObjectMetadaObject()
            {
                Id = "OriginalInputRelativeFilePath",
                MetadataType = MetadataType.String,
                Name = "OriginalInputRelativeFilePath",
                Title = "Original input relative file path",
                Tag = ""
            });

            data.Metadata.Add(new ScanObjectMetadaObject()
            {
                Id = "OriginalInputFileName",
                MetadataType = MetadataType.String,
                Name = "OriginalInputFileName",
                Title = "Original input file name",
                Tag = ""
            });

            data.Metadata.Add(new ScanObjectMetadaObject()
            {
                Id = "HeaderClass",
                MetadataType = MetadataType.String,
                Name = "HeaderClass",
                Title = "Header Class",
                Tag = "/Message/Class"
            });

            data.Metadata.Add(new ScanObjectMetadaObject()
            {
                Id = "HeaderCorrelationId",
                MetadataType = MetadataType.String,
                Name = "HeaderCorrelationId",
                Title = "Header Correlation id",
                Tag = "/Message/CorrelationId"
            });

            data.Metadata.Add(new ScanObjectMetadaObject()
            {
                Id = "HeaderIdMessage",
                MetadataType = MetadataType.String,
                Name = "HeaderIdMessage",
                Title = "Header Id message",
                Tag = "/Message/IdMessage"
            });

            data.Metadata.Add(new ScanObjectMetadaObject()
            {
                Id = "HeaderTitle",
                MetadataType = MetadataType.String,
                Name = "HeaderTitle",
                Title = "Header Title",
                Tag = "/Message/Title"
            });

            data.Metadata.Add(new ScanObjectMetadaObject()
            {
                Id = "HeaderMessageId",
                MetadataType = MetadataType.String,
                Name = "HeaderMessageId",
                Title = "Header Message id",
                Tag = "/Message/MessageId"
            });

            data.Metadata.Add(new ScanObjectMetadaObject()
            {
                Id = "HeaderDateDelivery",
                MetadataType = MetadataType.DateTime,
                Name = "HeaderDateDelivery",
                Title = "Header Date delivery",
                Tag = "/Message/DateDelivery"
            });



            data.Metadata.Add(new ScanObjectMetadaObject()
            {
                Id = "MessageClass",
                MetadataType = MetadataType.String,
                Name = "MessageClass",
                Title = "Message Class",
                Tag = "/SKTalkMessage/Header/MessageInfo/Class"
            });

            data.Metadata.Add(new ScanObjectMetadaObject()
            {
                Id = "MessagePospID",
                MetadataType = MetadataType.String,
                Name = "MessagePospID",
                Title = "Message PospIDs",
                Tag = "/SKTalkMessage/Header/MessageInfo/PospID"
            });

            data.Metadata.Add(new ScanObjectMetadaObject()
            {
                Id = "MessagePospVersion",
                MetadataType = MetadataType.String,
                Name = "MessagePospVersion",
                Title = "Message Posp version",
                Tag = "/SKTalkMessage/Header/MessageInfo/PospVersion"
            });

            data.Metadata.Add(new ScanObjectMetadaObject()
            {
                Id = "MessageMessageID",
                MetadataType = MetadataType.String,
                Name = "MessageMessageID",
                Title = "Message Message ID",
                Tag = "/SKTalkMessage/Header/MessageInfo/MessageID"
            });

            data.Metadata.Add(new ScanObjectMetadaObject()
            {
                Id = "MessageCorrelationID",
                MetadataType = MetadataType.String,
                Name = "MessageCorrelationID",
                Title = "Message Correlation ID",
                Tag = "/SKTalkMessage/Header/MessageInfo/CorrelationID"
            });

            data.Metadata.Add(new ScanObjectMetadaObject()
            {
                Id = "MessageReferenceID",
                MetadataType = MetadataType.String,
                Name = "MessageReferenceID",
                Title = "Message Reference ID",
                Tag = "/SKTalkMessage/Header/MessageInfo/ReferenceID"
            });

            data.Metadata.Add(new ScanObjectMetadaObject()
            {
                Id = "SubjectFormattedName",
                MetadataType = MetadataType.String,
                Name = "SubjectFormattedName",
                Title = "Subject Formatted name",
                Tag = "/SKTalkMessage/Header/SenderInfo/Identity/Assertions/Subject.FormattedName"
            });

            data.Metadata.Add(new ScanObjectMetadaObject()
            {
                Id = "SubjectIdentityType",
                MetadataType = MetadataType.String,
                Name = "SubjectIdentityType",
                Title = "Subject Identity type",
                Tag = "/SKTalkMessage/Header/SenderInfo/Identity/Assertions/Subject.IdentityType"
            });

            data.Metadata.Add(new ScanObjectMetadaObject()
            {
                Id = "SubjectREIdentityId",
                MetadataType = MetadataType.String,
                Name = "SubjectREIdentityId",
                Title = "Subject RE identity id",
                Tag = "/SKTalkMessage/Header/SenderInfo/Identity/Assertions/Subject.REIdentityId"
            });




            data.Metadata.Add(new ScanObjectMetadaObject()
            {
                Id = "ContainerMessageId",
                MetadataType = MetadataType.String,
                Name = "ContainerMessageId",
                Title = "Container Message id",
                Tag = "/SKTalkMessage/Body/MessageContainer/MessageId"
            });

            data.Metadata.Add(new ScanObjectMetadaObject()
            {
                Id = "ContainerSenderId",
                MetadataType = MetadataType.String,
                Name = "ContainerSenderId",
                Title = "Container Sender id",
                Tag = "/SKTalkMessage/Body/MessageContainer/SenderId"
            });

            data.Metadata.Add(new ScanObjectMetadaObject()
            {
                Id = "ContainerRecipientId",
                MetadataType = MetadataType.String,
                Name = "ContainerRecipientId",
                Title = "Container Recipient id",
                Tag = "/SKTalkMessage/Body/MessageContainer/RecipientId"
            });

            data.Metadata.Add(new ScanObjectMetadaObject()
            {
                Id = "ContainerMessageType",
                MetadataType = MetadataType.String,
                Name = "ContainerMessageType",
                Title = "Container Message type",
                Tag = "/SKTalkMessage/Body/MessageContainer/MessageType"
            });

            data.Metadata.Add(new ScanObjectMetadaObject()
            {
                Id = "ContainerMessageSubject",
                MetadataType = MetadataType.String,
                Name = "ContainerMessageSubject",
                Title = "Container Message subject",
                Tag = "/SKTalkMessage/Body/MessageContainer/MessageSubject"
            });

            data.Metadata.Add(new ScanObjectMetadaObject()
            {
                Id = "ContainerSenderBusinessReference",
                MetadataType = MetadataType.String,
                Name = "ContainerSenderBusinessReference",
                Title = "Container Sender business reference",
                Tag = "/SKTalkMessage/Body/MessageContainer/SenderBusinessReference"
            });



            data.Metadata.Add(new ScanObjectMetadaObject()
            {
                Id = "FormObjectId",
                MetadataType = MetadataType.String,
                Name = "FormObjectId",
                Title = "Form Object id"
            });

            data.Metadata.Add(new ScanObjectMetadaObject()
            {
                Id = "FormObjectName",
                MetadataType = MetadataType.String,
                Name = "FormObjectName",
                Title = "Form Object Name"
            });

            data.Metadata.Add(new ScanObjectMetadaObject()
            {
                Id = "FormSubject",
                MetadataType = MetadataType.String,
                Name = "FormSubject",
                Title = "Form Subject"
            });

            data.Metadata.Add(new ScanObjectMetadaObject()
            {
                Id = "FormText",
                MetadataType = MetadataType.String,
                Name = "FormText",
                Title = "Form Text"
            });

            data.Metadata.Add(new ScanObjectMetadaObject()
            {
                Id = "AttachmentId",
                MetadataType = MetadataType.String,
                Name = "AttachmentId",
                Title = "Attachment Id"
            });

            data.Metadata.Add(new ScanObjectMetadaObject()
            {
                Id = "AttachmentName",
                MetadataType = MetadataType.String,
                Name = "AttachmentName",
                Title = "Attachment Name"
            });

            data.Metadata.Add(new ScanObjectMetadaObject()
            {
                Id = "CSVRegistryNumber01",
                MetadataType = MetadataType.String,
                Name = "CSVRegistryNumber01",
                Title = "CSVRegistryNumber01"
            });

            data.Metadata.Add(new ScanObjectMetadaObject()
            {
                Id = "CSVHeader02",
                MetadataType = MetadataType.String,
                Name = "CSVHeader02",
                Title = "CSVHeader02"
            });

            data.Metadata.Add(new ScanObjectMetadaObject()
            {
                Id = "CSVExecutor03",
                MetadataType = MetadataType.String,
                Name = "CSVExecutor03",
                Title = "CSVExecutor03"
            });

            data.Metadata.Add(new ScanObjectMetadaObject()
            {
                Id = "CSVRecipient04",
                MetadataType = MetadataType.String,
                Name = "CSVRecipient04",
                Title = "CSVRecipient04"
            });

            data.Metadata.Add(new ScanObjectMetadaObject()
            {
                Id = "CSVDate05",
                MetadataType = MetadataType.Date,
                Name = "CSVDate05",
                Title = "CSVDate05"
            });

            data.Metadata.Add(new ScanObjectMetadaObject()
            {
                Id = "UPXMLData",
                MetadataType = MetadataType.String,
                Name = "UPXMLData",
                Title = "UPXMLData"
            });

            return data;
        }

        public List<IItemLocation> GetImportFiles()
        {

            if (configurationData.XZEP)
            {
                // ONLY for XZEP

                // move files from configurationData.InputFolder to configurationData.InputFolderLocal
                string[] filesToCopy = Directory.GetFiles(configurationData.InputFolder, configurationData.InputFileHeaderMask, SearchOption.AllDirectories);

                string todayFolder = DateTime.Now.ToString("yyyyMMdd");
                string outputFolderToLocal = Path.Combine(configurationData.InputFolderLocal, todayFolder);

                if (!Directory.Exists(outputFolderToLocal))
                {
                    Directory.CreateDirectory(outputFolderToLocal);
                }


                // max 100 files
                int currentCount = 0;
                foreach (var fileToCopy in filesToCopy)
                {
                    try
                    {
                        string outFilePath = Path.Combine(outputFolderToLocal, Path.GetFileName(fileToCopy));

                        string inCsvFilePath = Path.Combine(Path.GetDirectoryName(fileToCopy), Path.GetFileNameWithoutExtension(fileToCopy) + ".csv");
                        string outCsvFilePath = Path.Combine(outputFolderToLocal, Path.GetFileNameWithoutExtension(fileToCopy) + ".csv");

                        bool csvCopied = false;

                        for (int i = 0; i < 50; i++)
                        {
                            if (!File.Exists(inCsvFilePath))
                            {
                                Thread.Sleep(100);
                                continue;
                            }
                            else
                            {
                                RemoveReadOnlyFlag(inCsvFilePath);

                                IOSupport.RepeatingFileCopy(inCsvFilePath, outCsvFilePath, true);

                                csvCopied = true;
                                break;
                            }
                        }

                        RemoveReadOnlyFlag(fileToCopy);
                        IOSupport.RepeatingFileCopy(fileToCopy, outFilePath);

                        if (csvCopied)
                        {
                            IOSupport.RepeatingFileDelete(inCsvFilePath);
                        }

                        IOSupport.RepeatingFileDelete(fileToCopy);

                        currentCount++;

                        // max 100 files in one cycle
                        if (currentCount > 100)
                        {
                            break;
                        }
                    }
                    catch (Exception ex)
                    {
                        MainProperties.FormatMessageTextToLog("1000:" + ex.ToString(), true, true, null, MainProperties.MainPropertiesGlobal.RawLogDirectory, string.Empty, false);
                    }
                }
            }

            List<IItemLocation> filesToImport = new List<IItemLocation>();

            FileSystemDB localFileSystemDB = GetBatchTypeAndDocTypeFileSystemDBName();

            if (localFileSystemDB.FileSystemGeyserWatchEnumerator == null || localFileSystemDB.FileSystemGeyserWatchEnumerator.Current == null)
            {
                IEnumerable<string> tt = Directory.EnumerateFiles(configurationData.InputFolderLocal, configurationData.InputFileHeaderMask, SearchOption.AllDirectories);

                localFileSystemDB.FileSystemGeyserWatchEnumerator = tt.GetEnumerator();
            }

            while (localFileSystemDB.FileSystemGeyserWatchEnumerator.MoveNext())
            {
                string filePath = localFileSystemDB.FileSystemGeyserWatchEnumerator.Current.ToLower();

                if (notProcessedNotSendToPodatelna.Contains(filePath.ToLower()))
                {
                    continue;
                }

                //analyzuj, ci dokument nie je locknuty
                FileStream stream = null;

                try
                {
                    RemoveReadOnlyFlag(filePath);

                    stream = File.Open(filePath, FileMode.Open, FileAccess.ReadWrite);
                }
                catch (Exception ex)
                {
                    MainProperties.FormatMessageTextToLog("1001:" + ex.ToString(), true, true, null, MainProperties.MainPropertiesGlobal.RawLogDirectory, string.Empty, false);

                    Thread.Sleep(200);
                    continue;
                }
                finally
                {
                    if (stream != null)
                    {
                        stream.Close();
                        stream = null;
                    }
                }

                if (!localFileSystemDB.ExistsInDBByFullPath(filePath/*, Path.GetFileName(filePath), filePath*/))
                {
                    if (configurationData.XZEP)
                    {
                        try
                        {
                            XZEPItem item = new XZEPItem()
                            {
                                Id = filePath,
                                Name = Path.GetFileName(filePath),
                                ParentId = Path.GetDirectoryName(filePath),
                                Path = filePath,
                                XZEP = true,
                                RefundacieMVSR = false,
                                RefundacieVSZP = false,
                                RefundacieSP = false
                            };

                            item.Streams.Clear();

                            //item.Streams.AddRange(GetXZEPFileStreams(item, true));
                            try
                            {
                                System.Reflection.Assembly assembly2 = System.Reflection.Assembly.GetCallingAssembly();
                                string upovedomenieTemplatePath = Path.Combine(Path.GetDirectoryName(assembly2.Location), "UZSE_schemas", configurationData.UpovedomenieTemplateName);

                                GetXZEPFileStreams(item, true, upovedomenieTemplatePath);
                            }
                            catch (Exception ex)
                            {
                                MainProperties.FormatMessageTextToLog("1010: " + filePath + ", " + ex.ToString(), true, true, null, MainProperties.MainPropertiesGlobal.RawLogDirectory, string.Empty, false);
                                item.Streams.Clear();
                            }

                            if (item.Streams.Count <= 0)
                            {
                                string outputFolder = CreateRelativeFolder(filePath, configurationData.InputFolderLocal, configurationData.NotProcessedFilesFolder, true);

                                string outputPath = Path.Combine(outputFolder, Path.GetFileName(filePath));
                                string bodyMessage = GetBodyMessageFilePath(filePath);
                                string csvFilePath = Path.Combine(Path.GetDirectoryName(filePath), Path.GetFileNameWithoutExtension(filePath) + ".csv");

                                string error = null;

                                try
                                {
                                    int mailxID = -1;
                                    string idUzivatela = configurationData.UserCode;
                                    string zdrojUzivatela = configurationData.UserIDSource;
                                    string kodExtAplikacie = configurationData.ExternAppCode;

                                    if (!int.TryParse(Path.GetFileNameWithoutExtension(csvFilePath), out mailxID))
                                    {
                                        mailxID = -1;
                                    }

                                    RegistraturaSVC svc = new RegistraturaSVC()
                                    {
                                        IgnoreCredentials = configurationData.IgnoreCredetials,
                                        RegistraturaUrl = configurationData.GetRegistryUrl(),
                                        SystemUrl = configurationData.GetSystemUrl(),
                                        LogonName = configurationData.LogonName,
                                        Password = configurationData.Password,
                                        Domain = configurationData.Domain
                                    };


                                    using (MIS_Registratura_WSService regSVC = svc.GetMisRegistraturaWS())
                                    {
                                        error = ExekucieBatchPlugin.PosliNaPracovisko(regSVC, idUzivatela, zdrojUzivatela, kodExtAplikacie, mailxID, configurationData.PracoviskoIDPodatelna, configurationData.PracovnikIDPodatelna);
                                    }

                                    if (error != null && error.ToUpper() != "OK")
                                    {
                                        MainProperties.FormatMessageTextToLog("1100 RZ_uprav_poslinapracovisko:" + error, true, true, null, MainProperties.MainPropertiesGlobal.RawLogDirectory, string.Empty, false);

                                        if (!notProcessedNotSendToPodatelna.Contains(filePath.ToLower()))
                                        {
                                            notProcessedNotSendToPodatelna.Add(filePath.ToLower());
                                        }

                                        continue;
                                    }
                                }
                                catch (Exception ex)
                                {
                                    MainProperties.FormatMessageTextToLog("1101 RZ_uprav_poslinapracovisko:" + ex.ToString(), true, true, null, MainProperties.MainPropertiesGlobal.RawLogDirectory, string.Empty, false);

                                    if (!notProcessedNotSendToPodatelna.Contains(filePath.ToLower()))
                                    {
                                        notProcessedNotSendToPodatelna.Add(filePath.ToLower());
                                    }

                                    continue;
                                }

                                string outputBodyMessagePath = Path.Combine(outputFolder, Path.GetFileName(bodyMessage));

                                IOSupport.RepeatingFileCopy(filePath, outputPath, true);
                                IOSupport.RepeatingFileDelete(filePath);

                                if (File.Exists(csvFilePath))
                                {
                                    string outputPathCSV = Path.Combine(outputFolder, Path.GetFileName(csvFilePath));

                                    IOSupport.RepeatingFileCopy(csvFilePath, outputPathCSV, true);
                                    IOSupport.RepeatingFileDelete(csvFilePath);
                                }

                                if (File.Exists(bodyMessage))
                                {
                                    IOSupport.RepeatingFileCopy(bodyMessage, outputBodyMessagePath, true);
                                    IOSupport.RepeatingFileDelete(bodyMessage);
                                }
                            }
                            else
                            {
                                filesToImport.Add(item);

                                if (filesToImport.Count > 10)
                                {
                                    break;
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            MainProperties.FormatMessageTextToLog("1002:" + ex.ToString(), true, true, null, MainProperties.MainPropertiesGlobal.RawLogDirectory, string.Empty, false);

                            continue;
                        }
                    }
                    else
                    {
                        if (configurationData.RefundacieMVSR)
                        {
                            XZEPItem item = new XZEPItem()
                            {
                                Id = filePath,
                                Name = Path.GetFileName(filePath),
                                ParentId = Path.GetDirectoryName(filePath),
                                Path = filePath,
                                XZEP = false,
                                RefundacieMVSR = true,
                                RefundacieVSZP = false,
                                RefundacieSP = false
                            };

                            item.Streams.Add(new XZEPAttachment()
                            {
                                BinaryData = null,
                                FileName = Path.GetFileName(item.Path),
                                Id = Path.GetFileNameWithoutExtension(item.Path),
                                Name = Path.GetFileNameWithoutExtension(item.Path)
                            });

                            filesToImport.Add(item);

                            if (filesToImport.Count > 10)
                            {
                                break;
                            }
                        }
                        else
                        {
                            if (configurationData.RefundacieSP)
                            {                                
                                XZEPItem item = new XZEPItem()
                                {
                                    Id = filePath,
                                    Name = Path.GetFileName(filePath),
                                    ParentId = Path.GetDirectoryName(filePath),
                                    Path = filePath,
                                    XZEP = false,
                                    RefundacieMVSR = false,
                                    RefundacieVSZP = false,
                                    RefundacieSP = true
                                };

                                item.Streams.Add(new XZEPAttachment()
                                {
                                    BinaryData = null,
                                    FileName = Path.GetFileName(item.Path),
                                    Id = Path.GetFileNameWithoutExtension(item.Path),
                                    Name = Path.GetFileNameWithoutExtension(item.Path)
                                });

                                filesToImport.Add(item);

                                if (filesToImport.Count > 10)
                                {
                                    break;
                                }
                            }
                        }
                    }
                }
            }

            if (filesToImport.Count == 0)
            {
                localFileSystemDB.FileSystemGeyserWatchEnumerator = null;
            }

            return filesToImport;
        }

        private static string GetBodyMessageFilePath(string filePath)
        {
            return filePath.Replace("-messageheader.xml", "-messagesktalk.xml");
        }

        private string CreateRelativeFolder(string originalInputFilePath, string rootInputFolder, string estimatedOutputFolder, bool createRelativeFolder)
        {
            string outputFolder = estimatedOutputFolder;
            string relativeFolder = Path.GetDirectoryName(originalInputFilePath);

            if (relativeFolder.StartsWith(rootInputFolder.TrimEnd('\\'), StringComparison.CurrentCultureIgnoreCase))
            {
                relativeFolder = relativeFolder.Substring(rootInputFolder.TrimEnd('\\').Length).Trim('\\');

                string[] subFolderParts = relativeFolder.Split('\\');

                foreach (var part in subFolderParts)
                {
                    outputFolder = Path.Combine(outputFolder, part);
                }
            }

            if (createRelativeFolder && !Directory.Exists(outputFolder))
            {
                Directory.CreateDirectory(outputFolder);
            }

            return outputFolder;
        }

        static public void UnzipData(string fileNameInput, byte[] zipFileData, ref XZEPItem zepItem, bool getOnlyCountOfStreams)
        {
            string fileName = fileNameInput.Length > 25 ? fileNameInput.Substring(0, 25) : fileNameInput;

            if(string.IsNullOrEmpty(fileName))
            {
                fileName = Guid.NewGuid().ToString();
            }

            if(!Directory.Exists(@"c:\-"))
            {
                Directory.CreateDirectory(@"c:\-");
            }



            string workDir = Path.Combine(@"c:\-", fileName);
            string workZip = Path.Combine(@"c:\-", fileName) + ".zip";

            try
            {
                if (Directory.Exists(workDir))
                {
                    IOSupport.RepeatingDirectoryDelete(workDir);
                }

                if (File.Exists(workZip))
                {
                    IOSupport.RepeatingFileDelete(workZip);
                }

                Directory.CreateDirectory(workDir);

                IOSupport.RepeatingSaveAllBytes(workZip, zipFileData);

                System.IO.Compression.ZipFile.ExtractToDirectory(
                    workZip, workDir);

                string[] files = Directory.GetFiles(workDir, "*.*", SearchOption.AllDirectories);

                Dictionary<string, string> mapping = new Dictionary<string, string>();

                foreach (var file in files)
                {
                    if (Path.GetFileName(file).ToLower() == "manifest.xml")
                    {
                        try
                        {
                            XmlDocument doc = new XmlDocument();
                            doc.Load(file);

                            var nsmgr = new XmlNamespaceManager(doc.NameTable);

                            nsmgr.AddNamespace("manifest", "urn:oasis:names:tc:opendocument:xmlns:manifest:1.0");

                            XmlNodeList nodes = doc.SelectNodes("/manifest:manifest/manifest:file-entry", nsmgr);

                            foreach (var node in nodes)
                            {
                                XmlElement el = node as XmlElement;

                                if (el == null || el.Attributes["manifest:media-type"] == null || el.Attributes["manifest:media-type"].Value == null ||
                                    el == null || el.Attributes["manifest:full-path"] == null || el.Attributes["manifest:full-path"].Value == null)
                                {
                                    continue;
                                }

                                string mediaType = el.Attributes["manifest:media-type"].Value.ToLower();
                                string fileNameXZEP = Path.GetFileName(el.Attributes["manifest:full-path"].Value.ToLower());

                                if (!string.IsNullOrEmpty(fileNameXZEP) && !mapping.ContainsKey(fileNameXZEP))
                                {
                                    mapping.Add(fileNameXZEP, mediaType);
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            MainProperties.FormatMessageTextToLog("2:" + ex.ToString(), true, true, null, MainProperties.MainPropertiesGlobal.RawLogDirectory, string.Empty, false);
                        }
                    }
                }

                foreach (var file in files)
                {
                    if (Path.GetExtension(file).ToLower() == ".eml")
                    {
                        using (MemoryStream memStream = new MemoryStream(File.ReadAllBytes(file)))
                        {
                            EMLReader reader = new EMLReader(memStream);

                            if (reader != null && reader.Content_Type != null && reader.Content_Type.ToLower() == "application/pdf" &&
                                reader.Content_Transfer_Encoding != null && reader.Content_Transfer_Encoding.ToLower() == "base64" &&
                                reader.Body != null)
                            {
                                string fileNameAtt = Path.GetFileName(file);

                                foreach (var att in reader.UnsupportedHeaders)
                                {
                                    if (att.Value != null && att.Value.ToLower().StartsWith("filename=\""))
                                    {
                                        fileNameAtt = att.Value.Substring(10).Trim('\"');
                                        break;
                                    }
                                }

                                if (getOnlyCountOfStreams)
                                {
                                    zepItem.Streams.Add(new XZEPAttachment()
                                    {
                                        FileName = fileNameAtt,
                                        Id = Path.GetFileNameWithoutExtension(fileNameAtt),
                                        Name = Path.GetFileNameWithoutExtension(file)
                                    });
                                }
                                else
                                {
                                    zepItem.Streams.Add(new XZEPAttachment()
                                    {
                                        FileName = fileNameAtt,
                                        BinaryData = Convert.FromBase64String(reader.Body),
                                        Id = Path.GetFileNameWithoutExtension(fileNameAtt),
                                        Name = Path.GetFileNameWithoutExtension(file)
                                    });
                                }
                            }

                            if (reader != null && reader.Content_Type != null && reader.Content_Type.ToLower() == "application/xml" &&
                                reader.Content_Transfer_Encoding != null && reader.Content_Transfer_Encoding.ToLower() == "base64" &&
                                reader.Body != null)
                            {
                                byte[] binaryData = Convert.FromBase64String(reader.Body);

                                string schemaId = ValidateXmlFileToXSD(binaryData);

                                if (!string.IsNullOrEmpty(schemaId))
                                {
                                    string fileNameAtt = Path.GetFileName(file);

                                    foreach (var att in reader.UnsupportedHeaders)
                                    {
                                        if (att.Value != null && att.Value.ToLower().StartsWith("filename=\""))
                                        {
                                            fileNameAtt = att.Value.Substring(10).Trim('\"');
                                            break;
                                        }
                                    }

                                    zepItem.XmlAttachment = new XZEPAttachment()
                                    {
                                        FileName = fileNameAtt,
                                        BinaryData = binaryData,
                                        Id = schemaId,
                                        Name = Path.GetFileNameWithoutExtension(file)
                                    };
                                }
                            }
                        }
                    }

                    if (Path.GetExtension(file).ToLower() == ".pdf" ||
                        (mapping.ContainsKey(Path.GetFileName(file).ToLower()) && mapping[Path.GetFileName(file).ToLower()] == "application/pdf"))
                    {
                        string fileNameAtt = Path.GetFileName(file);

                        if (!fileNameAtt.ToLower().EndsWith(".pdf"))
                        {
                            fileNameAtt += ".pdf";
                        }

                        if (getOnlyCountOfStreams)
                        {
                            zepItem.Streams.Add(new XZEPAttachment()
                            {
                                FileName = fileNameAtt,
                                Id = Path.GetFileNameWithoutExtension(file),
                                Name = Path.GetFileNameWithoutExtension(file)
                            });
                        }
                        else
                        {
                            zepItem.Streams.Add(new XZEPAttachment()
                            {
                                FileName = fileNameAtt,
                                BinaryData = File.ReadAllBytes(file),
                                Id = Path.GetFileNameWithoutExtension(file),
                                Name = Path.GetFileNameWithoutExtension(file)
                            });
                        }
                    }

                    if (Path.GetExtension(file).ToLower() == ".jpg" ||
                        Path.GetExtension(file).ToLower() == ".jpeg" ||
                        (mapping.ContainsKey(Path.GetFileName(file).ToLower()) && mapping[Path.GetFileName(file).ToLower()] == "image/jpeg"))
                    {
                        string fileNameAtt = Path.GetFileName(file).ToLower().Replace("jpeg", "jpg");

                        if (!fileNameAtt.ToLower().EndsWith(".jpg"))
                        {
                            fileNameAtt += ".jpg";
                        }

                        if (getOnlyCountOfStreams)
                        {
                            zepItem.Streams.Add(new XZEPAttachment()
                            {
                                FileName = fileNameAtt,
                                Id = Path.GetFileNameWithoutExtension(file),
                                Name = Path.GetFileNameWithoutExtension(file)
                            });
                        }
                        else
                        {
                            zepItem.Streams.Add(new XZEPAttachment()
                            {
                                FileName = fileNameAtt,
                                BinaryData = File.ReadAllBytes(file),
                                Id = Path.GetFileNameWithoutExtension(file),
                                Name = Path.GetFileNameWithoutExtension(file)
                            });
                        }
                    }

                    if (Path.GetExtension(file).ToLower() == ".tif" ||
                        Path.GetExtension(file).ToLower() == ".tiff" ||
                        (mapping.ContainsKey(Path.GetFileName(file).ToLower()) && mapping[Path.GetFileName(file).ToLower()] == "image/tiff"))
                    {
                        string fileNameAtt = Path.GetFileName(file).ToLower().Replace("tiff", "tif");

                        if (!fileNameAtt.ToLower().EndsWith(".tif"))
                        {
                            fileNameAtt += ".tif";
                        }

                        if (getOnlyCountOfStreams)
                        {
                            zepItem.Streams.Add(new XZEPAttachment()
                            {
                                FileName = fileNameAtt,
                                Id = Path.GetFileNameWithoutExtension(file),
                                Name = Path.GetFileNameWithoutExtension(file)
                            });
                        }
                        else
                        {
                            zepItem.Streams.Add(new XZEPAttachment()
                            {
                                FileName = fileNameAtt,
                                BinaryData = File.ReadAllBytes(file),
                                Id = Path.GetFileNameWithoutExtension(file),
                                Name = Path.GetFileNameWithoutExtension(file)
                            });
                        }
                    }

                    if (Path.GetExtension(file).ToLower() == ".png" ||
                        (mapping.ContainsKey(Path.GetFileName(file).ToLower()) && mapping[Path.GetFileName(file).ToLower()] == "image/png"))
                    {
                        string fileNameAtt = Path.GetFileName(file);

                        if (!fileNameAtt.ToLower().EndsWith(".png"))
                        {
                            fileNameAtt += ".png";
                        }

                        if (getOnlyCountOfStreams)
                        {
                            zepItem.Streams.Add(new XZEPAttachment()
                            {
                                FileName = fileNameAtt,
                                Id = Path.GetFileNameWithoutExtension(file),
                                Name = Path.GetFileNameWithoutExtension(file)
                            });
                        }
                        else
                        {
                            zepItem.Streams.Add(new XZEPAttachment()
                            {
                                FileName = fileNameAtt,
                                BinaryData = File.ReadAllBytes(file),
                                Id = Path.GetFileNameWithoutExtension(file),
                                Name = Path.GetFileNameWithoutExtension(file)
                            });
                        }
                    }

                    if (Path.GetExtension(file).ToLower() == ".gif" ||
                        (mapping.ContainsKey(Path.GetFileName(file).ToLower()) && mapping[Path.GetFileName(file).ToLower()] == "image/gif"))
                    {
                        string fileNameAtt = Path.GetFileName(file);

                        if (!fileNameAtt.ToLower().EndsWith(".gif"))
                        {
                            fileNameAtt += ".gif";
                        }

                        if (getOnlyCountOfStreams)
                        {
                            zepItem.Streams.Add(new XZEPAttachment()
                            {
                                FileName = fileNameAtt,
                                Id = Path.GetFileNameWithoutExtension(file),
                                Name = Path.GetFileNameWithoutExtension(file)
                            });
                        }
                        else
                        {
                            zepItem.Streams.Add(new XZEPAttachment()
                            {
                                FileName = fileNameAtt,
                                BinaryData = File.ReadAllBytes(file),
                                Id = Path.GetFileNameWithoutExtension(file),
                                Name = Path.GetFileNameWithoutExtension(file)
                            });
                        }
                    }

                    if (Path.GetExtension(file).ToLower() == ".bmp" ||
                        (mapping.ContainsKey(Path.GetFileName(file).ToLower()) && mapping[Path.GetFileName(file).ToLower()] == "image/bmp"))
                    {
                        string fileNameAtt = Path.GetFileName(file);

                        if (!fileNameAtt.ToLower().EndsWith(".bmp"))
                        {
                            fileNameAtt += ".bmp";
                        }

                        if (getOnlyCountOfStreams)
                        {
                            zepItem.Streams.Add(new XZEPAttachment()
                            {
                                FileName = fileNameAtt,
                                Id = Path.GetFileNameWithoutExtension(file),
                                Name = Path.GetFileNameWithoutExtension(file)
                            });
                        }
                        else
                        {
                            zepItem.Streams.Add(new XZEPAttachment()
                            {
                                FileName = fileNameAtt,
                                BinaryData = File.ReadAllBytes(file),
                                Id = Path.GetFileNameWithoutExtension(file),
                                Name = Path.GetFileNameWithoutExtension(file)
                            });
                        }
                    }


                    if (Path.GetExtension(file).ToLower() == ".xml" ||
                        (mapping.ContainsKey(Path.GetFileName(file).ToLower()) && mapping[Path.GetFileName(file).ToLower()] == "application/xml"))
                    {
                        byte[] binaryData = File.ReadAllBytes(file);

                        string schemaId = ValidateXmlFileToXSD(binaryData);

                        if (!string.IsNullOrEmpty(schemaId))
                        {
                            string fileNameAtt = Path.GetFileName(file);

                            if (!fileNameAtt.ToLower().EndsWith(".xml"))
                            {
                                fileNameAtt += ".xml";
                            }

                            zepItem.XmlAttachment = new XZEPAttachment()
                            {
                                FileName = fileNameAtt,
                                BinaryData = binaryData,
                                Id = schemaId,
                                Name = Path.GetFileNameWithoutExtension(file)
                            };
                        }
                        else
                        {
                            try
                            {
                                if (file.ToLower().EndsWith(".xml"))
                                {
                                    XmlDocument doc = new XmlDocument();

                                    doc.Load(file);

                                    if( doc.InnerText.ToLower().Contains(".mssr_dolozka_pravoplatnosti"))
                                    {
                                        zepItem.ObsahujeDolozkaPravoplatnosti = true;
                                    }
                                }
                            }
                            catch(Exception)
                            {

                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                throw;
            }
            finally
            {
                if (Directory.Exists(workDir))
                {
                    IOSupport.RepeatingDirectoryDelete(workDir);
                }

                if (File.Exists(workZip))
                {
                    IOSupport.RepeatingFileDelete(workZip);
                }
            }
        }

        private static string ValidateXmlFileToXSD(byte[] xmlBinaryData)
        {
            Dictionary<string, XmlSchema> schemas = LoadUZSESchemas();

            foreach (var schemaId in schemas.Keys)
            {
                XmlSchema schema = schemas[schemaId];

                try
                {
                    XmlReaderSettings settings = new XmlReaderSettings
                    {
                        ValidationType = ValidationType.Schema,
                        ValidationFlags =
                                        XmlSchemaValidationFlags.ProcessInlineSchema |
                                        XmlSchemaValidationFlags.ProcessSchemaLocation |
                                        XmlSchemaValidationFlags.ReportValidationWarnings |
                                        XmlSchemaValidationFlags.ProcessIdentityConstraints,
                    };

                    settings.Schemas.Add(schema);
                    settings.ValidationEventHandler += (o, e) => { throw new Exception("CRASH"); };

                    using (MemoryStream xmlStream = new MemoryStream(xmlBinaryData))
                    {
                        XmlReader reader = XmlReader.Create(xmlStream, settings);
                        while (reader.Read()) { }
                    }

                    return schemaId;
                }
                catch (Exception)
                {
                }
            }

            return string.Empty;
        }

        #region UBL 2.1 (e-faktúra)

        private const string UblInvoiceNs = "urn:oasis:names:specification:ubl:schema:xsd:Invoice-2";
        private const string UblCreditNoteNs = "urn:oasis:names:specification:ubl:schema:xsd:CreditNote-2";

        private static XmlSchemaSet ublSchemaSet = null;
        private static readonly object ublSchemaLock = new object();

        /// <summary>
        /// Vráti "Invoice" / "CreditNote", ak je koreňový element UBL faktúra / dobropis, inak prázdny string.
        /// </summary>
        public static string GetUblDocumentType(byte[] xmlBinaryData)
        {
            try
            {
                using (MemoryStream ms = new MemoryStream(xmlBinaryData))
                using (XmlReader reader = XmlReader.Create(ms))
                {
                    reader.MoveToContent();

                    if (reader.LocalName == "Invoice" && reader.NamespaceURI == UblInvoiceNs)
                        return "Invoice";

                    if (reader.LocalName == "CreditNote" && reader.NamespaceURI == UblCreditNoteNs)
                        return "CreditNote";
                }
            }
            catch (Exception)
            {
            }

            return string.Empty;
        }

        /// <summary>
        /// Schémy sa načítavajú zo súborov (UZSE_schemas\UBL\maindoc + common), aby sa vyriešili relatívne xsd:import.
        /// Podpriečinok UBL nečíta LoadUZSESchemas (GetFiles nie je rekurzívne).
        /// </summary>
        private static XmlSchemaSet GetUblSchemaSet()
        {
            if (ublSchemaSet == null)
            {
                lock (ublSchemaLock)
                {
                    if (ublSchemaSet == null)
                    {
                        System.Reflection.Assembly assembly = typeof(ImporterXZEP).Assembly;
                        string ublRoot = Path.Combine(Path.GetDirectoryName(assembly.Location), "UZSE_schemas", "UBL");
                        string maindoc = Path.Combine(ublRoot, "maindoc");
                        string common = Path.Combine(ublRoot, "common");

                        XmlSchemaSet set = new XmlSchemaSet();
                        set.XmlResolver = new XmlUrlResolver();

                        // xmldsig schéma obsahuje <!DOCTYPE>; pri automatickom importe ju .NET odmietne
                        // (DTD zakázané) -> treba ju pridať vopred s DtdProcessing.Parse.
                        XmlReaderSettings dtdSettings = new XmlReaderSettings
                        {
                            DtdProcessing = DtdProcessing.Parse,
                            XmlResolver = new XmlUrlResolver()
                        };

                        using (XmlReader dsig = XmlReader.Create(Path.Combine(common, "UBL-xmldsig-core-schema-2.1.xsd"), dtdSettings))
                        {
                            set.Add("http://www.w3.org/2000/09/xmldsig#", dsig);
                        }

                        set.Add(UblInvoiceNs, Path.Combine(maindoc, "UBL-Invoice-2.1.xsd"));
                        set.Add(UblCreditNoteNs, Path.Combine(maindoc, "UBL-CreditNote-2.1.xsd"));
                        set.Compile();

                        ublSchemaSet = set;
                    }
                }
            }

            return ublSchemaSet;
        }

        /// <summary>
        /// Validuje UBL 2.1 faktúru / dobropis proti XSD. Vráti "Invoice" / "CreditNote" pri úspechu, inak prázdny string.
        /// </summary>
        public static string ValidateUbl(byte[] xmlBinaryData)
        {
            string docType = GetUblDocumentType(xmlBinaryData);

            if (string.IsNullOrEmpty(docType))
                return string.Empty;

            try
            {
                XmlReaderSettings settings = new XmlReaderSettings
                {
                    ValidationType = ValidationType.Schema,
                    Schemas = GetUblSchemaSet()
                };

                bool valid = true;
                settings.ValidationEventHandler += (o, e) =>
                {
                    if (e.Severity == XmlSeverityType.Error)
                        valid = false;
                };

                using (MemoryStream ms = new MemoryStream(xmlBinaryData))
                using (XmlReader reader = XmlReader.Create(ms, settings))
                {
                    while (reader.Read()) { }
                }

                return valid ? docType : string.Empty;
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }

        #endregion

        static Dictionary<string, XmlSchema> uzseSchemas = null;

        private static XmlSchema GetSchema(string schemaId)
        {
            if (uzseSchemas == null)
            {
                LoadUZSESchemas();
            }

            return uzseSchemas[schemaId.ToLower()];
        }

        private static Dictionary<string, XmlSchema> LoadUZSESchemas()
        {
            if (uzseSchemas == null)
            {
                uzseSchemas = new Dictionary<string, XmlSchema>();

                System.Reflection.Assembly assembly2 = System.Reflection.Assembly.GetCallingAssembly();

                string schemasFolder = Path.Combine(Path.GetDirectoryName(assembly2.Location), "UZSE_schemas");

                string[] schemaFiles = Directory.GetFiles(schemasFolder, "*.xsd");

                foreach (var schemaFile in schemaFiles)
                {
                    using (Stream xsdStream = new MemoryStream(File.ReadAllBytes(schemaFile)))
                    {
                        uzseSchemas.Add(
                            Path.GetFileNameWithoutExtension(schemaFile).ToLower(),
                            XmlSchema.Read(xsdStream, new ValidationEventHandler((o, e) => { throw new Exception("CRASH"); })));
                    }
                }
            }

            return uzseSchemas;
        }

        static public void GetXZEPFileStreams(XZEPItem zepItem, bool getOnlyCountOfStreams, string templateFilePathUpovedomenie)
        {
            //List<XZEPAttachment> outputStreams = new List<XZEPAttachment>();

            string bodyMessage = GetBodyMessageFilePath(zepItem.Path);

            XmlDocument doc = new XmlDocument();
            doc.Load(bodyMessage);

            // samostatná UBL e-faktúra / dobropis (napr. z prístupového bodu Peppol) – bez obálky SKTalk
            if (doc.DocumentElement != null &&
                (doc.DocumentElement.NamespaceURI == UblInvoiceNs || doc.DocumentElement.NamespaceURI == UblCreditNoteNs))
            {
                AddStandaloneUblStream(zepItem, getOnlyCountOfStreams, bodyMessage);
                return;
            }

            List<XmlNode> mainObjects = SelectNodes(doc, "Object");

            for (int i = 0; i < mainObjects.Count; i++)
            {
                try
                {
                    //bool nodeProcessed = false;

                    //if (mainObjects[i].Attributes["MimeType"] != null && (mainObjects[i].Attributes["MimeType"].Value == "application/x-eform-xml") &&
                    //    mainObjects[i].Attributes["Class"] != null && mainObjects[i].Attributes["Class"].Value == "ATTACHMENT" &&
                    //    mainObjects[i].Attributes["Name"] != null && !string.IsNullOrEmpty(mainObjects[i].Attributes["Name"].Value))
                    //{
                    //    try
                    //    {
                    //        if (mainObjects[i].Attributes["Id"] != null && mainObjects[i].Attributes["Id"].Value != null)
                    //        {
                    //            zepItem.MainMessageFormId = mainObjects[i].Attributes["Id"].Value;
                    //        }

                    //        zepItem.MainMessageFormName = mainObjects[i].Attributes["Name"].Value;

                    //        string fileName = mainObjects[i].Attributes["Name"].Value;

                    //        XmlNodeList tempChilds = mainObjects[i].HasChildNodes && mainObjects[i].ChildNodes.Count > 0 ? mainObjects[i].ChildNodes : null;

                    //        XmlNodeList childs = null;

                    //        if (tempChilds != null)
                    //        {
                    //            foreach (XmlNode child in tempChilds)
                    //            {
                    //                if (child != null && child.Name == "GeneralAgenda" && !string.IsNullOrEmpty(child.InnerText))
                    //                {
                    //                    childs = child.HasChildNodes && child.ChildNodes.Count > 0 ? child.ChildNodes : null;

                    //                    if (childs != null)
                    //                    {
                    //                        break;
                    //                    }
                    //                }
                    //            }
                    //        }

                    //        if (childs != null)
                    //        {
                    //            foreach (XmlNode child in childs)
                    //            {
                    //                if (child != null && child.Name == "subject" && !string.IsNullOrEmpty(child.InnerText))
                    //                {
                    //                    zepItem.MainMessageFormSubject = child.InnerText;
                    //                }

                    //                if (child != null && child.Name == "text" && !string.IsNullOrEmpty(child.InnerText))
                    //                {
                    //                    zepItem.MainMessageFormText = child.InnerText;
                    //                }
                    //            }
                    //        }
                    //    }
                    //    catch
                    //    {
                    //    }
                    //}



                    if (mainObjects[i].Attributes["MimeType"] != null && (mainObjects[i].Attributes["MimeType"].Value == "application/x-eform-xml" || mainObjects[i].Attributes["MimeType"].Value == "application/x-xades_zep") &&
                        mainObjects[i].Attributes["Class"] != null && mainObjects[i].Attributes["Class"].Value == "FORM" &&
                        mainObjects[i].Attributes["Name"] != null && !string.IsNullOrEmpty(mainObjects[i].Attributes["Name"].Value))
                    {
                        if (mainObjects[i].Attributes["Id"] != null && mainObjects[i].Attributes["Id"].Value != null)
                        {
                            zepItem.MainMessageFormId = mainObjects[i].Attributes["Id"].Value;
                        }

                        zepItem.MainMessageFormName = mainObjects[i].Attributes["Name"].Value;

                        string fileName = Path.GetFileNameWithoutExtension(mainObjects[i].Attributes["Name"].Value) + ".pdf";

                        XmlNodeList tempChilds = null;

                        if (mainObjects[i].Attributes["MimeType"].Value == "application/x-xades_zep")
                        {
                            byte[] data = Convert.FromBase64String(mainObjects[i].InnerText);
                            using (MemoryStream memStream = new MemoryStream(data))
                            {
                                XmlDocument zep = new XmlDocument();
                                zep.Load(memStream);

                                if (zep.DocumentElement != null && !string.IsNullOrEmpty(zep.DocumentElement.Name))
                                {
                                    XmlNode generalAgendaNode = SelectSingleNode(zep, zep.DocumentElement.Name + "/ds:Object/GeneralAgenda");

                                    if (generalAgendaNode != null && generalAgendaNode.ParentNode != null)
                                    {
                                        tempChilds = generalAgendaNode.ParentNode.HasChildNodes && generalAgendaNode.ParentNode.ChildNodes.Count > 0 ? generalAgendaNode.ParentNode.ChildNodes : null;
                                    }
                                }
                            }
                        }
                        else
                        {
                            tempChilds = mainObjects[i].HasChildNodes && mainObjects[i].ChildNodes.Count > 0 ? mainObjects[i].ChildNodes : null;
                        }

                        XmlNodeList childs = null;

                        if (tempChilds != null)
                        {
                            foreach (XmlNode child in tempChilds)
                            {
                                if (child != null && child.Name == "GeneralAgenda" && !string.IsNullOrEmpty(child.InnerText))
                                {
                                    childs = child.HasChildNodes && child.ChildNodes.Count > 0 ? child.ChildNodes : null;

                                    if (childs != null)
                                    {
                                        break;
                                    }
                                }
                            }
                        }

                        if (childs != null)
                        {
                            foreach (XmlNode child in childs)
                            {
                                if (child != null && child.Name == "subject" && !string.IsNullOrEmpty(child.InnerText))
                                {
                                    zepItem.MainMessageFormSubject = child.InnerText;
                                }

                                if (child != null && child.Name == "text" && !string.IsNullOrEmpty(child.InnerText))
                                {
                                    zepItem.MainMessageFormText = child.InnerText;
                                }
                            }
                        }

                        //nodeProcessed = true;
                    }

                    if (mainObjects[i].Attributes["MimeType"] != null &&
                        mainObjects[i].Attributes["MimeType"].Value.StartsWith("application/vnd.etsi.asic-") &&
                        mainObjects[i].Attributes["MimeType"].Value.EndsWith("+zip") &&
                        mainObjects[i].Attributes["Encoding"] != null && mainObjects[i].Attributes["Encoding"].Value == "Base64" &&
                        /*mainObjects[i].Attributes["Class"] != null && mainObjects[i].Attributes["Class"].Value == "ATTACHMENT" &&*/
                        mainObjects[i].Attributes["Name"] != null && (!string.IsNullOrEmpty(mainObjects[i].Attributes["Name"].Value) || true))
                    {
                        //string fileName = Path.GetFileNameWithoutExtension(mainObjects[i].Attributes["Name"].Value) + ".pdf";

                        byte[] data = Convert.FromBase64String(mainObjects[i].InnerText);

                        UnzipData(mainObjects[i].Attributes["Name"].Value, data, ref zepItem, getOnlyCountOfStreams);

                        //nodeProcessed = true;
                    }

                    if (mainObjects[i].Attributes["MimeType"] != null && mainObjects[i].Attributes["MimeType"].Value == "application/x-zipzepf" &&
                        mainObjects[i].Attributes["Encoding"] != null && mainObjects[i].Attributes["Encoding"].Value == "Base64" &&
                        mainObjects[i].Attributes["Class"] != null && mainObjects[i].Attributes["Class"].Value == "ATTACHMENT" &&
                        mainObjects[i].Attributes["Name"] != null && !string.IsNullOrEmpty(mainObjects[i].Attributes["Name"].Value))
                    {
                        //string fileName = Path.GetFileNameWithoutExtension(mainObjects[i].Attributes["Name"].Value) + ".pdf";

                        byte[] data = Convert.FromBase64String(mainObjects[i].InnerText);

                        UnzipData(mainObjects[i].Attributes["Name"].Value, data, ref zepItem, getOnlyCountOfStreams);

                        //nodeProcessed = true;
                    }

                    if (mainObjects[i].Attributes["MimeType"] != null && mainObjects[i].Attributes["MimeType"].Value == "application/x-asic" &&
                        mainObjects[i].Attributes["Encoding"] != null && mainObjects[i].Attributes["Encoding"].Value == "Base64" &&
                        mainObjects[i].Attributes["Class"] != null && mainObjects[i].Attributes["Class"].Value == "ATTACHMENT" &&
                        mainObjects[i].Attributes["Name"] != null && !string.IsNullOrEmpty(mainObjects[i].Attributes["Name"].Value))
                    {
                        //string fileName = Path.GetFileNameWithoutExtension(mainObjects[i].Attributes["Name"].Value) + ".pdf";

                        byte[] data = Convert.FromBase64String(mainObjects[i].InnerText);

                        UnzipData(mainObjects[i].Attributes["Name"].Value, data, ref zepItem, getOnlyCountOfStreams);

                        //nodeProcessed = true;
                    }

                    if (mainObjects[i].Attributes["MimeType"] != null && mainObjects[i].Attributes["MimeType"].Value == "application/zip" &&
                        mainObjects[i].Attributes["Encoding"] != null && mainObjects[i].Attributes["Encoding"].Value == "Base64" &&
                        mainObjects[i].Attributes["Class"] != null && mainObjects[i].Attributes["Class"].Value == "ATTACHMENT" &&
                        mainObjects[i].Attributes["Name"] != null && !string.IsNullOrEmpty(mainObjects[i].Attributes["Name"].Value))
                    {
                        //string fileName = Path.GetFileNameWithoutExtension(mainObjects[i].Attributes["Name"].Value) + ".pdf";

                        byte[] data = Convert.FromBase64String(mainObjects[i].InnerText);

                        UnzipData(mainObjects[i].Attributes["Name"].Value, data, ref zepItem, getOnlyCountOfStreams);

                        //nodeProcessed = true;
                    }

                    if (mainObjects[i].Attributes["MimeType"] != null && mainObjects[i].Attributes["MimeType"].Value == "application/vnd.etsi.asic-s+zip" &&
                        mainObjects[i].Attributes["Encoding"] != null && mainObjects[i].Attributes["Encoding"].Value == "Base64" &&
                        mainObjects[i].Attributes["Class"] != null && mainObjects[i].Attributes["Class"].Value == "FORM_DOCUMENT" &&
                        mainObjects[i].Attributes["Name"] != null && !string.IsNullOrEmpty(mainObjects[i].Attributes["Name"].Value))
                    {
                        //string fileName = Path.GetFileNameWithoutExtension(mainObjects[i].Attributes["Name"].Value) + ".pdf";

                        byte[] data = Convert.FromBase64String(mainObjects[i].InnerText);

                        UnzipData(mainObjects[i].Attributes["Name"].Value, data, ref zepItem, getOnlyCountOfStreams);

                        //nodeProcessed = true;
                    }

                    if (mainObjects[i].Attributes["MimeType"] != null && mainObjects[i].Attributes["MimeType"].Value == "application/pdf" &&
                        mainObjects[i].Attributes["Encoding"] != null && mainObjects[i].Attributes["Encoding"].Value == "Base64" &&
                        mainObjects[i].Attributes["Class"] != null && mainObjects[i].Attributes["Class"].Value == "ATTACHMENT" &&
                        mainObjects[i].Attributes["Name"] != null && !string.IsNullOrEmpty(mainObjects[i].Attributes["Name"].Value))
                    {
                        string fileName = Path.GetFileNameWithoutExtension(mainObjects[i].Attributes["Name"].Value) + ".pdf";

                        if (getOnlyCountOfStreams)
                        {
                            zepItem.Streams.Add(new XZEPAttachment()
                            {
                                FileName = fileName,
                                Id = mainObjects[i].Attributes["Id"].Value,
                                Name = mainObjects[i].Attributes["Name"].Value
                            });
                        }
                        else
                        {
                            zepItem.Streams.Add(new XZEPAttachment()
                            {
                                FileName = fileName,
                                Id = mainObjects[i].Attributes["Id"].Value,
                                Name = mainObjects[i].Attributes["Name"].Value,
                                BinaryData = Convert.FromBase64String(mainObjects[i].InnerText)
                            });
                        }

                        //nodeProcessed = true;
                    }

                    if (mainObjects[i].Attributes["MimeType"] != null && mainObjects[i].Attributes["MimeType"].Value == "image/jpeg" &&
                        mainObjects[i].Attributes["Encoding"] != null && mainObjects[i].Attributes["Encoding"].Value == "Base64" &&
                        mainObjects[i].Attributes["Class"] != null && mainObjects[i].Attributes["Class"].Value == "ATTACHMENT" &&
                        mainObjects[i].Attributes["Name"] != null && !string.IsNullOrEmpty(mainObjects[i].Attributes["Name"].Value))
                    {
                        string fileName = Path.GetFileNameWithoutExtension(mainObjects[i].Attributes["Name"].Value) + ".jpg";

                        if (getOnlyCountOfStreams)
                        {
                            zepItem.Streams.Add(new XZEPAttachment()
                            {
                                FileName = fileName,
                                Id = mainObjects[i].Attributes["Id"].Value,
                                Name = mainObjects[i].Attributes["Name"].Value
                            });
                        }
                        else
                        {
                            zepItem.Streams.Add(new XZEPAttachment()
                            {
                                FileName = fileName,
                                Id = mainObjects[i].Attributes["Id"].Value,
                                Name = mainObjects[i].Attributes["Name"].Value,
                                BinaryData = Convert.FromBase64String(mainObjects[i].InnerText)
                            });
                        }

                        //nodeProcessed = true;
                    }

                    if (mainObjects[i].Attributes["MimeType"] != null && mainObjects[i].Attributes["MimeType"].Value == "image/tiff" &&
                        mainObjects[i].Attributes["Encoding"] != null && mainObjects[i].Attributes["Encoding"].Value == "Base64" &&
                        mainObjects[i].Attributes["Class"] != null && mainObjects[i].Attributes["Class"].Value == "ATTACHMENT" &&
                        mainObjects[i].Attributes["Name"] != null && !string.IsNullOrEmpty(mainObjects[i].Attributes["Name"].Value))
                    {
                        string fileName = Path.GetFileNameWithoutExtension(mainObjects[i].Attributes["Name"].Value) + ".tif";

                        if (getOnlyCountOfStreams)
                        {
                            zepItem.Streams.Add(new XZEPAttachment()
                            {
                                FileName = fileName,
                                Id = mainObjects[i].Attributes["Id"].Value,
                                Name = mainObjects[i].Attributes["Name"].Value
                            });
                        }
                        else
                        {
                            zepItem.Streams.Add(new XZEPAttachment()
                            {
                                FileName = fileName,
                                Id = mainObjects[i].Attributes["Id"].Value,
                                Name = mainObjects[i].Attributes["Name"].Value,
                                BinaryData = Convert.FromBase64String(mainObjects[i].InnerText)
                            });
                        }

                        //nodeProcessed = true;
                    }

                    if (mainObjects[i].Attributes["MimeType"] != null && mainObjects[i].Attributes["MimeType"].Value == "image/bmp" &&
                        mainObjects[i].Attributes["Encoding"] != null && mainObjects[i].Attributes["Encoding"].Value == "Base64" &&
                        mainObjects[i].Attributes["Class"] != null && mainObjects[i].Attributes["Class"].Value == "ATTACHMENT" &&
                        mainObjects[i].Attributes["Name"] != null && !string.IsNullOrEmpty(mainObjects[i].Attributes["Name"].Value))
                    {
                        string fileName = Path.GetFileNameWithoutExtension(mainObjects[i].Attributes["Name"].Value) + ".bmp";

                        if (getOnlyCountOfStreams)
                        {
                            zepItem.Streams.Add(new XZEPAttachment()
                            {
                                FileName = fileName,
                                Id = mainObjects[i].Attributes["Id"].Value,
                                Name = mainObjects[i].Attributes["Name"].Value
                            });
                        }
                        else
                        {
                            zepItem.Streams.Add(new XZEPAttachment()
                            {
                                FileName = fileName,
                                Id = mainObjects[i].Attributes["Id"].Value,
                                Name = mainObjects[i].Attributes["Name"].Value,
                                BinaryData = Convert.FromBase64String(mainObjects[i].InnerText)
                            });
                        }

                        //nodeProcessed = true;
                    }

                    if (mainObjects[i].Attributes["MimeType"] != null && mainObjects[i].Attributes["MimeType"].Value == "image/gif" &&
                        mainObjects[i].Attributes["Encoding"] != null && mainObjects[i].Attributes["Encoding"].Value == "Base64" &&
                        mainObjects[i].Attributes["Class"] != null && mainObjects[i].Attributes["Class"].Value == "ATTACHMENT" &&
                        mainObjects[i].Attributes["Name"] != null && !string.IsNullOrEmpty(mainObjects[i].Attributes["Name"].Value))
                    {
                        string fileName = Path.GetFileNameWithoutExtension(mainObjects[i].Attributes["Name"].Value) + ".gif";

                        if (getOnlyCountOfStreams)
                        {
                            zepItem.Streams.Add(new XZEPAttachment()
                            {
                                FileName = fileName,
                                Id = mainObjects[i].Attributes["Id"].Value,
                                Name = mainObjects[i].Attributes["Name"].Value
                            });
                        }
                        else
                        {
                            zepItem.Streams.Add(new XZEPAttachment()
                            {
                                FileName = fileName,
                                Id = mainObjects[i].Attributes["Id"].Value,
                                Name = mainObjects[i].Attributes["Name"].Value,
                                BinaryData = Convert.FromBase64String(mainObjects[i].InnerText)
                            });
                        }

                        //nodeProcessed = true;
                    }


                    if (mainObjects[i].Attributes["MimeType"] != null && mainObjects[i].Attributes["MimeType"].Value == "image/png" &&
                        mainObjects[i].Attributes["Encoding"] != null && mainObjects[i].Attributes["Encoding"].Value == "Base64" &&
                        mainObjects[i].Attributes["Class"] != null && mainObjects[i].Attributes["Class"].Value == "ATTACHMENT" &&
                        mainObjects[i].Attributes["Name"] != null && !string.IsNullOrEmpty(mainObjects[i].Attributes["Name"].Value))
                    {
                        string fileName = Path.GetFileNameWithoutExtension(mainObjects[i].Attributes["Name"].Value) + ".png";

                        if (getOnlyCountOfStreams)
                        {
                            zepItem.Streams.Add(new XZEPAttachment()
                            {
                                FileName = fileName,
                                Id = mainObjects[i].Attributes["Id"].Value,
                                Name = mainObjects[i].Attributes["Name"].Value
                            });
                        }
                        else
                        {
                            zepItem.Streams.Add(new XZEPAttachment()
                            {
                                FileName = fileName,
                                Id = mainObjects[i].Attributes["Id"].Value,
                                Name = mainObjects[i].Attributes["Name"].Value,
                                BinaryData = Convert.FromBase64String(mainObjects[i].InnerText)
                            });
                        }

                        //nodeProcessed = true;
                    }


                    if (/*!getOnlyCountOfStreams &&*/
                        mainObjects[i].Attributes["MimeType"] != null && mainObjects[i].Attributes["MimeType"].Value == "application/xml" &&
                        mainObjects[i].Attributes["Encoding"] != null && mainObjects[i].Attributes["Encoding"].Value == "Base64" &&
                        mainObjects[i].Attributes["Class"] != null && mainObjects[i].Attributes["Class"].Value == "ATTACHMENT" &&
                        mainObjects[i].Attributes["Name"] != null && mainObjects[i].Attributes["Name"].Value != null )
                    {
                        byte[] binaryData = Convert.FromBase64String(mainObjects[i].InnerText);
                        
                        string schemaId = ValidateXmlFileToXSD(binaryData);

                        if (!string.IsNullOrEmpty(schemaId))
                        {
                            string fileName = Path.GetFileNameWithoutExtension(mainObjects[i].Attributes["Name"].Value) + ".xml";

                            zepItem.XmlAttachment = new XZEPAttachment()
                            {
                                FileName = fileName,
                                BinaryData = binaryData,
                                Id = schemaId,
                                Name = mainObjects[i].Attributes["Name"].Value
                            };
                        }
                        else
                        {
                            // UBL 2.1 e-faktúra / dobropis v prílohe
                            string ublType = ValidateUbl(binaryData);

                            if (!string.IsNullOrEmpty(ublType))
                            {
                                zepItem.UblDocumentType = ublType;
                            }

                            using (MemoryStream memStream = new MemoryStream(binaryData))
                            {
                                try
                                {
                                    XmlDocument docTemp = new XmlDocument();
                                    docTemp.Load(memStream);

                                    XmlNamespaceManager ns = new XmlNamespaceManager(docTemp.NameTable);
                                    ns.AddNamespace("Main", @"http://gov.sk/SKTalkMessage");
                                    ns.AddNamespace("Assert", @"http://gov.sk/Iam/SamlAssertions");

                                    //XmlNode root = doc.SelectSingleNode("//UZ:SKE_UZSE/UZ:UZSE", ns);

                                    XmlElement el = docTemp.SelectSingleNode("//Main:SKTalkMessage/Main:Header/Main:SenderInfo/Main:Identity/Assert:Assertions/Assert:SubjectID", ns) as XmlElement;

                                    if (el == null)
                                    {
                                        XmlNamespaceManager nsOuter = new XmlNamespaceManager(doc.NameTable);
                                        nsOuter.AddNamespace("Main", @"http://gov.sk/SKTalkMessage");
                                        nsOuter.AddNamespace("MC", @"http://schemas.gov.sk/core/MessageContainer/1.0");

                                        el = doc.SelectSingleNode("//Main:SKTalkMessage/Main:Body/MC:MessageContainer/MC:SenderId", nsOuter) as XmlElement;
                                    }

                                    if (el != null && !string.IsNullOrEmpty(el.InnerText))
                                    {
                                        string subjectID = el.InnerText.ToUpper();

                                        if (subjectID.StartsWith("ICO://"))
                                        {
                                            string icoTemp = subjectID.Substring(6);

                                            if( icoTemp.StartsWith("SK"))
                                            {
                                                icoTemp = icoTemp.Substring(2).Trim('/');
                                            }

                                            string []parts = icoTemp.Split('_');

                                            string ico = parts[0];

                                            if( !string.IsNullOrEmpty(ico))
                                            {
                                                zepItem.GovSubjectID = ico;
                                            }
                                        }
                                    }
                                }
                                catch(Exception)
                                {                                    
                                }
                            }
                        }
                    }


                    if (/*!getOnlyCountOfStreams &&*/
                        mainObjects[i].Attributes["MimeType"] != null && (mainObjects[i].Attributes["MimeType"].Value == "application/x-eform-xml" || mainObjects[i].Attributes["MimeType"].Value == "application/xml") &&
                        mainObjects[i].Attributes["Encoding"] != null && mainObjects[i].Attributes["Encoding"].Value == "Base64" &&
                        mainObjects[i].Attributes["Class"] != null && mainObjects[i].Attributes["Class"].Value == "ATTACHMENT" &&
                        mainObjects[i].Attributes["Name"] != null && !string.IsNullOrEmpty(mainObjects[i].Attributes["Name"].Value))
                    {
                        byte[] binaryData = Convert.FromBase64String(mainObjects[i].InnerText);

                        string schemaId = ValidateXmlFileToXSD(binaryData);

                        if (!string.IsNullOrEmpty(schemaId))
                        {
                            string fileName = Path.GetFileNameWithoutExtension(mainObjects[i].Attributes["Name"].Value) + ".xml";

                            zepItem.XmlAttachment = new XZEPAttachment()
                            {
                                FileName = fileName,
                                BinaryData = binaryData,
                                Id = schemaId,
                                Name = mainObjects[i].Attributes["Name"].Value
                            };
                        }
                        else
                        {
                            // UBL 2.1 faktúra / dobropis -> PDF vizualizácia do Streams + údaje do zepItem.UblInvoice
                            // (XmlAttachment je vyhradený pre UZSE upovedomenie)
                            string ublType = ValidateUbl(binaryData);

                            if (!string.IsNullOrEmpty(ublType))
                            {
                                zepItem.UblDocumentType = ublType;
                                zepItem.UblInvoice = UBLInvoiceData.Parse(binaryData);

                                string fileName = Path.GetFileNameWithoutExtension(mainObjects[i].Attributes["Name"].Value) + ".pdf";
                                string objectId = mainObjects[i].Attributes["Id"] != null ? mainObjects[i].Attributes["Id"].Value : Path.GetFileNameWithoutExtension(fileName);

                                zepItem.UblStreamId = objectId;

                                if (getOnlyCountOfStreams)
                                {
                                    zepItem.Streams.Add(new XZEPAttachment()
                                    {
                                        FileName = fileName,
                                        Id = objectId,
                                        Name = mainObjects[i].Attributes["Name"].Value
                                    });
                                }
                                else
                                {
                                    zepItem.Streams.Add(new XZEPAttachment()
                                    {
                                        FileName = fileName,
                                        BinaryData = UBLInvoicePdfGenerator.Generate(zepItem.UblInvoice, mainObjects[i].Attributes["Name"].Value),
                                        Id = objectId,
                                        Name = mainObjects[i].Attributes["Name"].Value
                                    });
                                }

                                // prílohy vložené priamo v UBL (PDF / obrázky) – pripoja sa za faktúru v MergePdfAttachmentsIntoUblStream
                                AddUblEmbeddedAttachments(zepItem, binaryData, objectId);
                            }
                        }
                    }


                    if (mainObjects[i].Attributes["MimeType"] != null && mainObjects[i].Attributes["MimeType"].Value == "application/x-xades_zep" &&
                        mainObjects[i].Attributes["Encoding"] != null && mainObjects[i].Attributes["Encoding"].Value == "Base64" &&
                        mainObjects[i].Attributes["Class"] != null && mainObjects[i].Attributes["Class"].Value == "ATTACHMENT" &&
                        mainObjects[i].Attributes["Name"] != null && !string.IsNullOrEmpty(mainObjects[i].Attributes["Name"].Value))
                    {
                        string fileName = Path.GetFileNameWithoutExtension(mainObjects[i].Attributes["Name"].Value) + ".pdf";

                        byte[] data = Convert.FromBase64String(mainObjects[i].InnerText);
                        using (MemoryStream memStream = new MemoryStream(data))
                        {
                            XmlDocument zep = new XmlDocument();
                            zep.Load(memStream);

                            List<XmlNode> objects = SelectNodes(zep, "ds:Object");

                            foreach (var item in objects)
                            {
                                if (item.Attributes["Id"] != null && item.Attributes["Encoding"] != null &&
                                     !string.IsNullOrEmpty(item.Attributes["Id"].Value) &&
                                     item.Attributes["Encoding"].Value.ToUpper().Contains("BASE64"))
                                {
                                    string id = item.Attributes["Id"].Value != "objectId" ? item.Attributes["Id"].Value + "VerificationObject" : "verificationObject";

                                    if (item.ParentNode != null && item.ParentNode.HasChildNodes)
                                    {
                                        foreach (XmlNode subNode in objects)
                                        {
                                            if (subNode.Attributes["Id"] != null && !string.IsNullOrEmpty(subNode.Attributes["Id"].Value) &&
                                                subNode.Attributes["Id"].Value.ToUpper() == id.ToUpper() &&
                                                subNode.HasChildNodes)
                                            {
                                                foreach (XmlNode subItem in subNode.ChildNodes)
                                                {
                                                    if (subItem.Attributes["DataTarget"] != null && !string.IsNullOrEmpty(subItem.Attributes["DataTarget"].Value) &&
                                                        subItem.Attributes["DataTarget"].Value == "#" + item.Attributes["Id"].Value)
                                                    {
                                                        if (subItem.Name == "PDFVerificationData")
                                                        {
                                                            if (getOnlyCountOfStreams)
                                                            {
                                                                zepItem.Streams.Add(new XZEPAttachment()
                                                                {
                                                                    FileName = fileName,
                                                                    Id = mainObjects[i].Attributes["Id"].Value,
                                                                    Name = mainObjects[i].Attributes["Name"].Value
                                                                });
                                                            }
                                                            else
                                                            {
                                                                zepItem.Streams.Add(new XZEPAttachment()
                                                                {
                                                                    FileName = fileName,
                                                                    Id = mainObjects[i].Attributes["Id"].Value,
                                                                    Name = mainObjects[i].Attributes["Name"].Value,
                                                                    BinaryData = Convert.FromBase64String(item.InnerText)
                                                                });
                                                            }

                                                            break;
                                                        }
                                                    }
                                                }

                                                break;
                                            }
                                        }
                                    }
                                }
                            }
                        }

                        //nodeProcessed = true;
                    }
                }
                catch (Exception ex)
                {
                    MainProperties.FormatMessageTextToLog("1: " + ex.ToString(), true, true, null, MainProperties.MainPropertiesGlobal.RawLogDirectory, string.Empty, false);
                }

                //if (!nodeProcessed)
                //{
                //    outputStreams.Clear();
                //    break;
                //}
            }

            // UBL e-faktúra: PDF prílohy správy (napr. dodací list) pripojiť za vizualizáciu faktúry -> jeden dokument
            MergePdfAttachmentsIntoUblStream(zepItem, getOnlyCountOfStreams);

            if ((zepItem.XmlAttachment != null && zepItem.XmlAttachment.BinaryData != null) && (zepItem.Streams == null || zepItem.Streams.Count == 0))
            {
                XZEPAttachment attachment = new XZEPAttachment()
                {
                    FileName = Path.GetFileNameWithoutExtension(zepItem.XmlAttachment.FileName) + ".pdf",
                    Id = Path.GetFileNameWithoutExtension(zepItem.XmlAttachment.FileName),
                    Name = Path.GetFileNameWithoutExtension(zepItem.XmlAttachment.FileName) + ".pdf",
                };

                if (!getOnlyCountOfStreams)
                {
                    UPXMLData data = Gradient.GScan.Konsolidacna.Plugin.ImporterXZEP.TransformXMLUpovedomenieToMetadata(zepItem.XmlAttachment.Id, zepItem.XmlAttachment.BinaryData);

                    using (PDFGeneratorFromTemplate templateGenerator = new PDFGeneratorFromTemplate())
                    {
                        List<KeyValuePair<string, string>> fieldsMapping = data.GetPropertiesTransformation();

                        int pagesCount = 0;

                        attachment.BinaryData = templateGenerator.GeneratePDF(
                            templateFilePathUpovedomenie,
                            fieldsMapping,
                            new List<KeyValuePair<string, byte[]>>(),
                            out pagesCount);
                    }
                }

                zepItem.Streams.Add(attachment);
            }
            //return outputStreams;
        }

        /// <summary>
        /// Ak správa obsahuje UBL e-faktúru, ostatné PDF prílohy správy (napr. dodací list) sa pripoja ako ďalšie strany
        /// za PDF vizualizáciu faktúry a z Streams sa odstránia – v GScane vznikne jeden dokument (faktúra + prílohy).
        /// Pri getOnlyCountOfStreams sa iba odstránia (počet streamov musí sedieť s plným načítaním).
        /// Ak spojenie zlyhá (napr. zaheslované PDF), prílohy ostanú samostatnými dokumentmi ako doteraz.
        /// </summary>
        static void MergePdfAttachmentsIntoUblStream(XZEPItem zepItem, bool getOnlyCountOfStreams)
        {
            if (zepItem == null || string.IsNullOrEmpty(zepItem.UblStreamId) || zepItem.Streams == null)
            {
                return;
            }

            XZEPAttachment ublStream = zepItem.Streams.FirstOrDefault(s => s.Id == zepItem.UblStreamId);

            if (ublStream == null)
            {
                return;
            }

            // PDF a obrázkové prílohy (v poradí ako v správe)
            List<XZEPAttachment> attachments = zepItem.Streams
                .Where(s => s != ublStream && (IsPdfAttachment(s) || IsImageAttachment(s)))
                .ToList();

            if (attachments.Count == 0)
            {
                return;
            }

            if (getOnlyCountOfStreams)
            {
                zepItem.Streams.RemoveAll(s => attachments.Contains(s));
                return;
            }

            if (ublStream.BinaryData == null || attachments.Any(s => s.BinaryData == null))
            {
                return;
            }

            try
            {
                Aspose.Pdf.Document target = new Aspose.Pdf.Document(new MemoryStream(ublStream.BinaryData));

                foreach (XZEPAttachment attachment in attachments)
                {
                    byte[] pdf = IsPdfAttachment(attachment) ? attachment.BinaryData : ConvertImageToPdf(attachment.BinaryData);

                    Aspose.Pdf.Document source = new Aspose.Pdf.Document(new MemoryStream(pdf));

                    target.Pages.Add(source.Pages);
                }

                using (MemoryStream output = new MemoryStream())
                {
                    target.Save(output);
                    ublStream.BinaryData = output.ToArray();
                }

                zepItem.Streams.RemoveAll(s => attachments.Contains(s));
            }
            catch (Exception ex)
            {
                MainProperties.FormatMessageTextToLog(
                    "UBL faktúra: prílohy " + string.Join(", ", attachments.Select(s => s.Name)) + " sa nepodarilo pripojiť k faktúre, ostávajú samostatnými dokumentmi. " + ex.ToString(),
                    true, true, null, MainProperties.MainPropertiesGlobal.RawLogDirectory, string.Empty, false);
            }
        }

        /// <summary>
        /// Samostatný UBL súbor (koreň Invoice / CreditNote): po kontrole schémy -> jeden stream s PDF vizualizáciou
        /// + prílohy vložené v UBL. Ak súbor neprejde kontrolou, nepridá sa nič (súbor skončí v NotProcessedFiles).
        /// </summary>
        static void AddStandaloneUblStream(XZEPItem zepItem, bool getOnlyCountOfStreams, string filePath)
        {
            byte[] binaryData = File.ReadAllBytes(filePath);

            string ublType = ValidateUbl(binaryData);

            if (string.IsNullOrEmpty(ublType))
            {
                MainProperties.FormatMessageTextToLog(
                    "UBL faktúra: súbor " + filePath + " nezodpovedá schéme UBL 2.1 (faktúra / dobropis), nespracuje sa.",
                    true, true, null, MainProperties.MainPropertiesGlobal.RawLogDirectory, string.Empty, false);
                return;
            }

            string name = Path.GetFileName(filePath);
            string objectId = Path.GetFileNameWithoutExtension(filePath);
            string fileName = objectId + ".pdf";

            zepItem.UblDocumentType = ublType;
            zepItem.UblInvoice = UBLInvoiceData.Parse(binaryData);
            zepItem.UblStreamId = objectId;

            // odosielateľ = dodávateľ (pri správe z e-schránky sa berie z obálky SKTalk)
            if (zepItem.UblInvoice != null && zepItem.UblInvoice.Dodavatel != null && !string.IsNullOrEmpty(zepItem.UblInvoice.Dodavatel.ICO))
            {
                zepItem.GovSubjectID = zepItem.UblInvoice.Dodavatel.ICO;
            }

            zepItem.Streams.Add(new XZEPAttachment()
            {
                FileName = fileName,
                BinaryData = getOnlyCountOfStreams ? null : UBLInvoicePdfGenerator.Generate(zepItem.UblInvoice, name),
                Id = objectId,
                Name = name
            });

            AddUblEmbeddedAttachments(zepItem, binaryData, objectId);

            MergePdfAttachmentsIntoUblStream(zepItem, getOnlyCountOfStreams);
        }

        /// <summary>
        /// Prílohy vložené v UBL (cac:AdditionalDocumentReference/cac:Attachment/cbc:EmbeddedDocumentBinaryObject) – PDF a obrázky
        /// sa pridajú ako streamy; MergePdfAttachmentsIntoUblStream ich potom pripojí za vizualizáciu faktúry.
        /// Dáta sa dekódujú vždy (aj pri počítaní streamov), aby počet sedel v oboch režimoch.
        /// </summary>
        static void AddUblEmbeddedAttachments(XZEPItem zepItem, byte[] ublBinaryData, string ublObjectId)
        {
            try
            {
                XmlDocument ubl = new XmlDocument();

                using (MemoryStream ms = new MemoryStream(ublBinaryData))
                {
                    ubl.Load(ms);
                }

                XmlNamespaceManager ns = new XmlNamespaceManager(ubl.NameTable);
                ns.AddNamespace("cac", "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2");
                ns.AddNamespace("cbc", "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2");

                XmlNodeList objects = ubl.DocumentElement.SelectNodes("cac:AdditionalDocumentReference/cac:Attachment/cbc:EmbeddedDocumentBinaryObject", ns);

                int index = 0;

                foreach (XmlNode obj in objects)
                {
                    index++;

                    string mime = obj.Attributes["mimeCode"] != null ? obj.Attributes["mimeCode"].Value.ToLower() : string.Empty;
                    string fileName = obj.Attributes["filename"] != null ? obj.Attributes["filename"].Value : string.Empty;

                    string ext = !string.IsNullOrEmpty(fileName) ? Path.GetExtension(fileName).ToLower() : string.Empty;

                    if (string.IsNullOrEmpty(ext))
                    {
                        ext = mime == "application/pdf" ? ".pdf" :
                              mime == "image/png" ? ".png" :
                              mime == "image/jpeg" ? ".jpg" :
                              mime == "image/tiff" ? ".tif" :
                              mime == "image/gif" ? ".gif" :
                              mime == "image/bmp" ? ".bmp" : string.Empty;
                    }

                    if (ext == ".jpeg")
                    {
                        ext = ".jpg";
                    }

                    if (ext == ".tiff")
                    {
                        ext = ".tif";
                    }

                    if (ext != ".pdf" && ext != ".png" && ext != ".jpg" && ext != ".tif" && ext != ".gif" && ext != ".bmp")
                    {
                        continue;
                    }

                    byte[] data;

                    try
                    {
                        data = Convert.FromBase64String(obj.InnerText.Trim());
                    }
                    catch (FormatException)
                    {
                        continue;
                    }

                    string baseName = !string.IsNullOrEmpty(fileName) ? Path.GetFileNameWithoutExtension(fileName) : "priloha" + index;

                    zepItem.Streams.Add(new XZEPAttachment()
                    {
                        FileName = baseName + ext,
                        BinaryData = data,
                        Id = ublObjectId + "_embedded" + index,
                        Name = baseName + ext
                    });
                }
            }
            catch (Exception ex)
            {
                MainProperties.FormatMessageTextToLog("UBL faktúra: prílohy vložené v UBL sa nepodarilo načítať. " + ex.ToString(),
                    true, true, null, MainProperties.MainPropertiesGlobal.RawLogDirectory, string.Empty, false);
            }
        }

        static bool IsPdfAttachment(XZEPAttachment s)
        {
            return !string.IsNullOrEmpty(s.FileName) && s.FileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase);
        }

        static bool IsImageAttachment(XZEPAttachment s)
        {
            if (string.IsNullOrEmpty(s.FileName))
            {
                return false;
            }

            string ext = Path.GetExtension(s.FileName).ToLower();

            return ext == ".jpg" || ext == ".png" || ext == ".tif" || ext == ".bmp" || ext == ".gif";
        }

        /// <summary>
        /// Obrázok (aj viacstranový TIFF) -> PDF, každá strana obrázka na samostatnú stranu A4
        /// (na výšku / na šírku podľa obrázka), obrázok zmenšený na stranu so zachovaním pomeru strán.
        /// </summary>
        static byte[] ConvertImageToPdf(byte[] imageData)
        {
            const double a4Short = 595;
            const double a4Long = 842;
            const double margin = 20;

            List<byte[]> frames = new List<byte[]>();
            List<System.Drawing.SizeF> sizes = new List<System.Drawing.SizeF>();

            using (MemoryStream imageStream = new MemoryStream(imageData))
            using (System.Drawing.Image image = System.Drawing.Image.FromStream(imageStream))
            {
                int frameCount = image.GetFrameCount(System.Drawing.Imaging.FrameDimension.Page);

                for (int f = 0; f < frameCount; f++)
                {
                    image.SelectActiveFrame(System.Drawing.Imaging.FrameDimension.Page, f);

                    // veľkosť v bodoch (1/72") podľa DPI obrázka; bez DPI sa berie 96
                    float dpiX = image.HorizontalResolution > 1 ? image.HorizontalResolution : 96f;
                    float dpiY = image.VerticalResolution > 1 ? image.VerticalResolution : 96f;
                    sizes.Add(new System.Drawing.SizeF(image.Width * 72f / dpiX, image.Height * 72f / dpiY));

                    using (MemoryStream frame = new MemoryStream())
                    {
                        image.Save(frame, System.Drawing.Imaging.ImageFormat.Png);
                        frames.Add(frame.ToArray());
                    }
                }
            }

            Aspose.Pdf.Document doc = new Aspose.Pdf.Document();

            for (int f = 0; f < frames.Count; f++)
            {
                bool landscape = sizes[f].Width > sizes[f].Height;
                Aspose.Pdf.Page page = doc.Pages.Add();
                page.SetPageSize(landscape ? a4Long : a4Short, landscape ? a4Short : a4Long);
            }

            using (MemoryStream output = new MemoryStream())
            {
                Aspose.Pdf.Facades.PdfFileMend mend = new Aspose.Pdf.Facades.PdfFileMend(doc, output);

                for (int f = 0; f < frames.Count; f++)
                {
                    bool landscape = sizes[f].Width > sizes[f].Height;
                    double pageW = landscape ? a4Long : a4Short;
                    double pageH = landscape ? a4Short : a4Long;

                    // zmenšiť (nie zväčšiť) na stranu, vycentrovať
                    double scale = Math.Min(1.0, Math.Min((pageW - 2 * margin) / sizes[f].Width, (pageH - 2 * margin) / sizes[f].Height));
                    double w = sizes[f].Width * scale;
                    double h = sizes[f].Height * scale;
                    double llx = (pageW - w) / 2;
                    double lly = (pageH - h) / 2;

                    using (MemoryStream frameStream = new MemoryStream(frames[f]))
                    {
                        mend.AddImage(frameStream, f + 1, (float)llx, (float)lly, (float)(llx + w), (float)(lly + h));
                    }
                }

                mend.Close();

                return output.ToArray();
            }
        }

        static List<XmlNode> SelectNodes(XmlNode node, string nodeName)
        {
            List<XmlNode> ret = new List<XmlNode>();

            if (node.Name.Equals(nodeName, StringComparison.InvariantCultureIgnoreCase))
            {
                ret.Add(node);
            }

            if (node.HasChildNodes)
            {
                foreach (XmlNode child in node.ChildNodes)
                {
                    ret.AddRange(SelectNodes(child, nodeName));
                }
            }

            return ret;
        }

        public List<string> GetWPFResources()
        {
            return new List<string>() { "/Resources/Styles/Styles.xaml" };
        }

        public async Task<Stream> ImportFileAsync(IItemLocation fileLocation, CancellationToken ct, int streamIndex)
        {
            try
            {
                XZEPItem item = fileLocation as XZEPItem;

                if (item == null)
                {
                    item = RefreshXZEPItem(fileLocation, false);
                }

                if (item.XZEP)
                {
                    if (item == null || streamIndex >= fileLocation.StreamsCount)
                    {
                        return null;
                    }

                    BatchInfo batch = GScanInterfaces.Globals.ActualScannedBatch;

                    if (batch != null && item.ObsahujeDolozkaPravoplatnosti)
                    {
                        string stateFile = Path.Combine(batch.BatchesPath, batch.BatchName, "ObsahujeDolozkuPravoplatnosti.txt");

                        if (!File.Exists(stateFile))
                        {
                            IOSupport.RepeatingSaveAllText(stateFile, "Done");
                        }
                    }

                    if (item.Streams[streamIndex].BinaryData == null)
                    {
                        item.Streams.Clear();
                        //item.Streams.AddRange(GetXZEPFileStreams(item, false));
                        System.Reflection.Assembly assembly2 = System.Reflection.Assembly.GetCallingAssembly();
                        string upovedomenieTemplatePath = Path.Combine(Path.GetDirectoryName(assembly2.Location), "UZSE_schemas", configurationData.UpovedomenieTemplateName);

                        GetXZEPFileStreams(item, false, upovedomenieTemplatePath);
                    }

                    FileSystemDB localFileSystemDB = GetBatchTypeAndDocTypeFileSystemDBName();

                    if (!GeyserMode && streamIndex == 0 && !localFileSystemDB.ExistsInDBByFullPath(fileLocation.Path))
                    {
                        if (fileLocation.Path.ToLower().StartsWith(configurationData.InputFolder.ToLower().TrimEnd('\\')))
                        {
                            DocumentImportToken importToken = LockFileForImport(localFileSystemDB, configurationData.InputFolder, fileLocation.Path);
                        }
                        else
                        {
                            DocumentImportToken importToken = LockFileForImport(localFileSystemDB, configurationData.InputFolderLocal, fileLocation.Path);
                        }
                    }

                    return new MemoryStream(item.Streams[streamIndex].BinaryData);
                }
                else
                {
                    FileSystemDB localFileSystemDB = GetBatchTypeAndDocTypeFileSystemDBName();

                    if (!GeyserMode && streamIndex == 0 && !localFileSystemDB.ExistsInDBByFullPath(fileLocation.Path))
                    {
                        if (fileLocation.Path.ToLower().StartsWith(configurationData.InputFolder.ToLower().TrimEnd('\\')))
                        {
                            DocumentImportToken importToken = LockFileForImport(localFileSystemDB, configurationData.InputFolder, fileLocation.Path);
                        }
                        else
                        {
                            DocumentImportToken importToken = LockFileForImport(localFileSystemDB, configurationData.InputFolderLocal, fileLocation.Path);
                        }
                    }

                    if (item.RefundacieMVSR)
                    {
                        //Debugger.Launch();
                        //Debugger.Break();

                        BatchInfo batch = GScanInterfaces.Globals.ActualScannedBatch;

                        if (batch != null)
                        {
                            string batchImportPath = Path.Combine(batch.BatchesPath, batch.BatchName, "ImportInfoFolder");

                            if (!Directory.Exists(batchImportPath))
                            {
                                Directory.CreateDirectory(batchImportPath);
                            }

                            string fileName = Path.GetFileNameWithoutExtension(fileLocation.Path);

                            if (fileName.ToLower().EndsWith(".pdf"))
                            {
                                fileName = Path.GetFileNameWithoutExtension(fileName);
                            }

                            string csvFilePath = Path.Combine(Path.GetDirectoryName(fileLocation.Path), fileName + ".csv");

                            if (File.Exists(csvFilePath))
                            {
                                IOSupport.RepeatingFileCopy(csvFilePath, Path.Combine(batchImportPath, "Refundacie.csv"), true);

                                File.WriteAllText(Path.Combine(batchImportPath, "ImportFolder.txt"), Path.GetDirectoryName(csvFilePath));
                            }
                        }

                        return new MemoryStream(File.ReadAllBytes(item.Path));
                    }
                    else
                    {
                        if (item.RefundacieSP)
                        {
                            //Debugger.Break();
                            //Debugger.Launch();                            

                            BatchInfo batch = GScanInterfaces.Globals.ActualScannedBatch;

                            if (batch != null)
                            {
                                string gwFolder = Path.Combine(MainProperties.MainPropertiesGlobal.InterfacesPath, "Interfaces", "GS");

                                string batchImportPath = Path.Combine(batch.BatchesPath, batch.BatchName, "ImportInfoFolder");

                                if (!Directory.Exists(batchImportPath))
                                {
                                    Directory.CreateDirectory(batchImportPath);
                                }

                                string fileName = Path.GetFileNameWithoutExtension(fileLocation.Path);

                                if (fileName.ToLower().EndsWith(".pdf"))
                                {
                                    fileName = Path.GetFileNameWithoutExtension(fileName);
                                }

                                string csvFilePath = Path.Combine(Path.GetDirectoryName(fileLocation.Path), fileName + ".csv");
                                string outputCsvFilePath = Path.Combine(batchImportPath, "Refundacie.csv");

                                if (File.Exists(csvFilePath))
                                {
                                    IOSupport.RepeatingFileCopy(csvFilePath, outputCsvFilePath, true);

                                    File.WriteAllText(Path.Combine(batchImportPath, "ImportFolder.txt"), Path.GetDirectoryName(csvFilePath));
                                }

                                DataRow refundacieHeader = null;
                                List<DataRow> refundacieCsvData = null;

                                if (File.Exists(outputCsvFilePath))
                                {
                                    refundacieCsvData = new List<DataRow>();

                                    refundacieHeader = ExekucieDocPlugin.GetCSVColumns(batch.BatchName, csvFilePath, ref refundacieCsvData);

                                    if(!refundacieHeader.Columns.Contains("IDENTIFIKATOR"))
                                    {
                                        File.WriteAllText(csvFilePath + "Error.txt", "CSV súbor k refundácii neobsahuje stĺpec IDENTIFIKATOR!");

                                        throw new Exception("CSV súbor k refundácii neobsahuje stĺpec IDENTIFIKATOR!");
                                    }

                                    if (!refundacieHeader.Columns.Contains("CR_VS"))
                                    {
                                        File.WriteAllText(csvFilePath + "Error.txt", "CSV súbor k refundácii neobsahuje stĺpec CR_VS!");

                                        throw new Exception("CSV súbor k refundácii neobsahuje stĺpec CR_VS!");
                                    }

                                    string outputPath = Path.Combine(Path.GetDirectoryName(fileLocation.Path), "MergedPDFFiles");

                                    if( Directory.Exists(outputPath))
                                    {
                                        IOSupport.RepeatingDirectoryDelete(outputPath, true);
                                    }

                                    Directory.CreateDirectory(outputPath);

                                    foreach (var refundaciaRow in refundacieCsvData)
                                    {
                                        string pobocka = refundaciaRow["IDENTIFIKATOR"].ToUpper();
                                        string crVS = refundaciaRow["CR_VS"].Replace(" ", "").Replace("/", "").Replace("\\", "").TrimStart('0');

                                        if (string.IsNullOrEmpty(pobocka) && string.IsNullOrEmpty(crVS) && refundacieCsvData.IndexOf(refundaciaRow) == refundacieCsvData.Count - 1)
                                        {
                                            continue;
                                        }

                                        string []filesToMerge = Directory.GetFiles(Path.GetDirectoryName(fileLocation.Path), crVS + ".pdf", SearchOption.AllDirectories);

                                        if( filesToMerge == null || filesToMerge.Length == 0)
                                        {
                                            File.WriteAllText(csvFilePath + "Error.txt", "K danému CSV súboru: " + csvFilePath + ", nebol nájdený žiadny súbor: CR_VS: " + crVS + "Pobočka: " + pobocka);

                                            throw new Exception("K danému CSV súboru: " + csvFilePath + ", nebol nájdený žiadny súbor: CR_VS: " + crVS + "Pobočka: " + pobocka);
                                        }

                                        List<string> filesToMergeFinal = new List<string>();

                                        foreach (var fileToMerge in filesToMerge)
                                        {
                                            string pobockaFile = Path.GetFileName(Path.GetDirectoryName(Path.GetDirectoryName(fileToMerge))).ToUpper();

                                            if( pobocka == pobockaFile)
                                            {
                                                filesToMergeFinal.Add(fileToMerge);
                                            }
                                        }

                                        if ( filesToMergeFinal.Count == 0)
                                        {
                                            File.WriteAllText(csvFilePath + "Error.txt", "K danému CSV súboru (2): " + csvFilePath + ", nebol nájdený žiadny súbor: CR_VS: " + crVS + "Pobočka: " + pobocka);

                                            throw new Exception("K danému CSV súboru (2): " + csvFilePath + ", nebol nájdený žiadny súbor: CR_VS: " + crVS + "Pobočka: " + pobocka);
                                        }

                                        string outputPDFFile = Path.Combine(outputPath, pobocka + "_" + crVS + ".pdf");
                                        
                                        if (filesToMergeFinal.Count == 1)
                                        {
                                            IOSupport.RepeatingFileCopy(filesToMergeFinal[0], outputPDFFile, true);
                                        }
                                        else
                                        {
                                            MergePDFToFinalPDF(gwFolder, outputPDFFile, filesToMergeFinal);
                                        }
                                    }
                                }
                                else
                                {
                                    throw new Exception("CSV súbor k refundácii nebol nájdený!");
                                }
                            }

                            return new MemoryStream(File.ReadAllBytes(item.Path));
                        }
                        else
                        {
                            return null;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MainProperties.FormatMessageTextToLog("1003:" + ex.ToString(), true, true, null, MainProperties.MainPropertiesGlobal.RawLogDirectory, string.Empty, false);
                throw;
            }
        }

        private XZEPItem RefreshXZEPItem(IItemLocation fileLocation, bool getOnlyCountOfStreams)
        {
            // objekt nie je v pamati, objekt prisiel z GScanService-u
            XZEPItem item = new XZEPItem()
            {
                Id = fileLocation.Path,
                Name = fileLocation.Name,
                ParentId = fileLocation.ParentId,
                Path = fileLocation.Id
            };

            if (configurationData.XZEP)
            {
                item.RefundacieMVSR = false;
                item.RefundacieVSZP = false;
                item.RefundacieSP = false;
                item.XZEP = true;

                item.Streams.Clear();

                System.Reflection.Assembly assembly2 = System.Reflection.Assembly.GetCallingAssembly();
                string upovedomenieTemplatePath = Path.Combine(Path.GetDirectoryName(assembly2.Location), "UZSE_schemas", configurationData.UpovedomenieTemplateName);
                //item.Streams.AddRange(GetXZEPFileStreams(item, getOnlyCountOfStreams));
                GetXZEPFileStreams(item, getOnlyCountOfStreams, upovedomenieTemplatePath);
            }
            else
            {
                item.RefundacieMVSR = configurationData.RefundacieMVSR;
                item.RefundacieVSZP = configurationData.RefundacieVSZP;
                item.RefundacieSP = configurationData.RefundacieSP;
                item.XZEP = false;
                item.Streams.Add(new XZEPAttachment()
                {
                    BinaryData = null,
                    FileName = Path.GetFileName(item.Path),
                    Id = Path.GetFileNameWithoutExtension(item.Path),
                    Name = Path.GetFileNameWithoutExtension(item.Path)
                });
            }

            return item;
        }

        public string GetFileName(IItemLocation fileLocation, int streamIndex)
        {
            XZEPItem item = fileLocation as XZEPItem;

            if (item == null)
            {
                item = RefreshXZEPItem(fileLocation, true);
            }

            if (item.XZEP)
            {
                if (item == null || streamIndex >= fileLocation.StreamsCount)
                {
                    return null;
                }

                if (item.Streams[streamIndex].BinaryData == null)
                {
                    item.Streams.Clear();

                    System.Reflection.Assembly assembly2 = System.Reflection.Assembly.GetCallingAssembly();
                    string upovedomenieTemplatePath = Path.Combine(Path.GetDirectoryName(assembly2.Location), "UZSE_schemas", configurationData.UpovedomenieTemplateName);

                    GetXZEPFileStreams(item, true, upovedomenieTemplatePath);
                }

                return item.Streams[streamIndex].FileName;
            }
            else
            {
                return item.Streams[streamIndex].FileName;
            }
        }

        public ScanObjectInputMetadata ImportFileMetadata(IItemLocation fileLocation, int streamIndex)
        {
            try
            {
                XZEPItem item = fileLocation as XZEPItem;

                ScanObjectInputMetadata metadata = GetConfiguredMetadata();

                if (item == null)
                {
                    item = RefreshXZEPItem(fileLocation, false);
                }

                if (configurationData.RefundacieMVSR || configurationData.RefundacieSP)
                {
                    metadata["OriginalInputFilePath"].Value = ConvertStringToValidUTF16(Path.GetDirectoryName(fileLocation.Path));

                    metadata["OriginalInputFileName"].Value = ConvertStringToValidUTF16(Path.GetFileNameWithoutExtension(fileLocation.Path));

                    if (fileLocation.Path.ToLower().StartsWith(configurationData.InputFolder.ToLower().TrimEnd('\\')))
                    {
                        metadata["OriginalInputRelativeFilePath"].Value = ConvertStringToValidUTF16(CreateRelativeFolder(fileLocation.Path, configurationData.InputFolder, "c:\\", false).Substring(3));
                    }
                    else
                    {
                        metadata["OriginalInputRelativeFilePath"].Value = ConvertStringToValidUTF16(CreateRelativeFolder(fileLocation.Path, configurationData.InputFolderLocal, "c:\\", false).Substring(3));
                    }
                }

                if (item.XZEP)
                {
                    if (item == null || streamIndex >= fileLocation.StreamsCount)
                    {
                        return null;
                    }

                    if (item.Streams[streamIndex].BinaryData == null)
                    {
                        item.Streams.Clear();

                        System.Reflection.Assembly assembly2 = System.Reflection.Assembly.GetCallingAssembly();
                        string upovedomenieTemplatePath = Path.Combine(Path.GetDirectoryName(assembly2.Location), "UZSE_schemas", configurationData.UpovedomenieTemplateName);

                        GetXZEPFileStreams(item, false, upovedomenieTemplatePath);
                    }

                    string bodyMessage = GetBodyMessageFilePath(fileLocation.Path);

                    metadata["OriginalInputFilePath"].Value = ConvertStringToValidUTF16(Path.GetDirectoryName(fileLocation.Path));
                    metadata["OriginalInputFileName"].Value = ConvertStringToValidUTF16(Path.GetFileNameWithoutExtension(fileLocation.Path));

                    if (fileLocation.Path.ToLower().StartsWith(configurationData.InputFolder.ToLower().TrimEnd('\\')))
                    {
                        metadata["OriginalInputRelativeFilePath"].Value = ConvertStringToValidUTF16(CreateRelativeFolder(fileLocation.Path, configurationData.InputFolder, "c:\\", false).Substring(3));
                    }
                    else
                    {
                        metadata["OriginalInputRelativeFilePath"].Value = ConvertStringToValidUTF16(CreateRelativeFolder(fileLocation.Path, configurationData.InputFolderLocal, "c:\\", false).Substring(3));
                    }

                    XmlDocument headerDoc = new XmlDocument();
                    headerDoc.Load(fileLocation.Path);
                    GetMetadataFromXml(
                        headerDoc,
                        metadata,
                        new List<string>() { "HeaderClass", "HeaderCorrelationId", "HeaderIdMessage", "HeaderTitle", "HeaderMessageId", "HeaderDateDelivery" });

                    XmlDocument messageDoc = new XmlDocument();

                    messageDoc.Load(bodyMessage);

                    GetMetadataFromXml(
                        messageDoc,
                        metadata,
                        new List<string>() {
                    "MessageClass", "MessagePospID", "MessagePospVersion", "MessageMessageID", "MessageCorrelationID", "MessageReferenceID",
                    "SubjectFormattedName", "SubjectIdentityType", "SubjectREIdentityId",
                    "ContainerMessageId", "ContainerSenderId", "ContainerRecipientId", "ContainerMessageType", "ContainerMessageSubject", "ContainerSenderBusinessReference"});

                    if(!string.IsNullOrEmpty(item.GovSubjectID))
                    {
                        metadata["ContainerSenderId"].Value = "ICOEXACT://" + ConvertStringToValidUTF16(item.GovSubjectID);
                    }                    

                    metadata["FormObjectId"].Value = ConvertStringToValidUTF16(item.MainMessageFormId);
                    metadata["FormSubject"].Value = ConvertStringToValidUTF16(item.MainMessageFormSubject);
                    metadata["FormText"].Value = ConvertStringToValidUTF16(item.MainMessageFormText);
                    metadata["FormObjectName"].Value = ConvertStringToValidUTF16(item.MainMessageFormName);
                    metadata["AttachmentId"].Value = ConvertStringToValidUTF16(item.Streams[streamIndex].Id);
                    metadata["AttachmentName"].Value = ConvertStringToValidUTF16(item.Streams[streamIndex].Name);

                    if (metadata["UPXMLData"] != null && item.XmlAttachment != null && item.XmlAttachment.BinaryData != null)
                    {
                        metadata["UPXMLData"].Value = ObjectSerializer.ObjectSerializer.Save<UPXMLData>(TransformXMLUpovedomenieToMetadata(item.XmlAttachment.Id, item.XmlAttachment.BinaryData)).InnerXml;

                        if (item.StreamsCount == 1 && metadata["IgnoreTemplateOCR"] == null)
                        {
                            metadata.Metadata.Add(new ScanObjectMetadaObject()
                            {
                                Id = "IgnoreTemplateOCR",
                                MetadataType = MetadataType.Bool,
                                Name = "IgnoreTemplateOCR",
                                Title = "IgnoreTemplateOCR",
                                Value = (bool)true
                            });
                        }
                    }

                    // UBL e-faktúra / dobropis
                    if (item.UblInvoice != null)
                    {
                        AddUblInvoiceMetadata(metadata, item.UblInvoice);

                        // PDF vizualizácia e-faktúry: všetky údaje sú z XML -> OCR šablóny netreba (rovnako ako pri XML upovedomení).
                        // Ostatné prílohy správy (napr. dodací list) sa spracujú bežne cez OCR.
                        if (!string.IsNullOrEmpty(item.UblStreamId) && item.Streams[streamIndex].Id == item.UblStreamId && metadata["IgnoreTemplateOCR"] == null)
                        {
                            metadata.Metadata.Add(new ScanObjectMetadaObject()
                            {
                                Id = "IgnoreTemplateOCR",
                                MetadataType = MetadataType.Bool,
                                Name = "IgnoreTemplateOCR",
                                Title = "IgnoreTemplateOCR",
                                Value = (bool)true
                            });
                        }
                    }

                    if (!string.IsNullOrEmpty(fileLocation.Path))
                    {
                        try
                        {
                            string csvFile = Path.Combine(Path.GetDirectoryName(fileLocation.Path), Path.GetFileNameWithoutExtension(fileLocation.Path) + ".csv");

                            if (File.Exists(csvFile))
                            {
                                ParseCSVFile(metadata, csvFile);
                            }
                        }
                        catch
                        {
                        }
                    }
                }

                return metadata;
            }
            catch (Exception ex)
            {
                MainProperties.FormatMessageTextToLog("1004:" + ex.ToString(), true, true, null, MainProperties.MainPropertiesGlobal.RawLogDirectory, string.Empty, false);
                throw;
            }
        }

        public void ParseCSVFile(ScanObjectInputMetadata metadata, string csvFile)
        {
            string[] lines = File.ReadAllLines(csvFile, Encoding.UTF7);

            foreach (var line in lines)
            {
                if (!string.IsNullOrEmpty(line))
                {
                    string[] parts = line.Replace("\";\"", "###").Replace("\";", "###").Split(new string[] { "###" }, StringSplitOptions.None);

                    if (parts.Length >= 5)
                    {
                        metadata["CSVRegistryNumber01"].Value = ConvertStringToValidUTF16(parts[0].Trim('\"').Trim());
                        metadata["CSVHeader02"].Value = ConvertStringToValidUTF16(parts[1].Trim('\"').Trim());
                        metadata["CSVExecutor03"].Value = ConvertStringToValidUTF16(parts[2].Trim('\"').Trim());
                        metadata["CSVRecipient04"].Value = ConvertStringToValidUTF16(parts[3].Trim('\"').Trim());
                        if (!string.IsNullOrEmpty(parts[4].Trim('\"').Trim()))
                        {
                            string[] dateStrings = parts[4].Trim('\"').Trim().Split('/');
                            DateTime date = DateTime.Today;
                            int day = 0, month = 0, year = 0;

                            if (dateStrings.Length == 3 &&
                                int.TryParse(dateStrings[0], out day) &&
                                int.TryParse(dateStrings[1], out month) &&
                                int.TryParse(dateStrings[2], out year))
                            {
                                if (year < 100)
                                {
                                    year += 2000;
                                }

                                try
                                {
                                    DateTime dateOut = new DateTime(year, month, day);
                                    metadata["CSVDate05"].Value = dateOut;
                                }
                                catch
                                {
                                }
                            }
                        }

                        break;
                    }

                    if (parts.Length == 4)
                    {
                        metadata["CSVRegistryNumber01"].Value = ConvertStringToValidUTF16(parts[0].Trim('\"').Trim());
                        metadata["CSVHeader02"].Value = ConvertStringToValidUTF16(parts[1].Trim('\"').Trim());
                        metadata["CSVExecutor03"].Value = ConvertStringToValidUTF16(parts[2].Trim('\"').Trim());
                        metadata["CSVRecipient04"].Value = ConvertStringToValidUTF16(parts[3].Trim('\"').Trim());

                        break;
                    }
                }
            }
        }

        /// <summary>
        /// Doplní metadáta z UBL faktúry: celý objekt serializovaný v "UBLInvoiceData" + jednotlivé polia "UBL*".
        /// Metadáta sa pridávajú dynamicky (len pre UBL správy), konfigurovaná sada metadát sa nemení.
        /// </summary>
        public static void AddUblInvoiceMetadata(ScanObjectInputMetadata metadata, UBLInvoiceData d)
        {
            SetMetadata(metadata, "UBLInvoiceData", MetadataType.String, ObjectSerializer.ObjectSerializer.Save<UBLInvoiceData>(d).InnerXml);

            SetMetadata(metadata, "UBLDocumentType", MetadataType.String, d.DocumentType);
            SetMetadata(metadata, "UBLCisloFaktury", MetadataType.String, d.CisloFaktury);
            SetMetadata(metadata, "UBLTypDokladu", MetadataType.String, d.TypDokladu);
            SetMetadata(metadata, "UBLDatumVystavenia", MetadataType.Date, d.DatumVystavenia);
            SetMetadata(metadata, "UBLDatumDodania", MetadataType.Date, d.DatumDodania);
            SetMetadata(metadata, "UBLDatumSplatnosti", MetadataType.Date, d.DatumSplatnosti);
            SetMetadata(metadata, "UBLMena", MetadataType.String, d.Mena);

            SetMetadata(metadata, "UBLDodavatelNazov", MetadataType.String, d.Dodavatel.Nazov);
            SetMetadata(metadata, "UBLDodavatelICO", MetadataType.String, d.Dodavatel.ICO);
            SetMetadata(metadata, "UBLDodavatelDIC", MetadataType.String, d.Dodavatel.DIC);
            SetMetadata(metadata, "UBLDodavatelICDPH", MetadataType.String, d.Dodavatel.ICDPH);

            SetMetadata(metadata, "UBLOdberatelNazov", MetadataType.String, d.Odberatel.Nazov);
            SetMetadata(metadata, "UBLOdberatelICO", MetadataType.String, d.Odberatel.ICO);
            SetMetadata(metadata, "UBLOdberatelDIC", MetadataType.String, d.Odberatel.DIC);
            SetMetadata(metadata, "UBLOdberatelICDPH", MetadataType.String, d.Odberatel.ICDPH);

            SetMetadata(metadata, "UBLIBAN", MetadataType.String, d.IBAN);
            SetMetadata(metadata, "UBLVariabilnySymbol", MetadataType.String, d.VariabilnySymbol);

            SetMetadata(metadata, "UBLSumaBezDPH", MetadataType.Double, (double)d.SumaBezDPH);
            SetMetadata(metadata, "UBLSumaDPH", MetadataType.Double, (double)d.SumaDPH);
            SetMetadata(metadata, "UBLSumaSDPH", MetadataType.Double, (double)d.SumaSDPH);
            SetMetadata(metadata, "UBLSumaNaUhradu", MetadataType.Double, (double)d.SumaNaUhradu);
        }

        private static void SetMetadata(ScanObjectInputMetadata metadata, string id, MetadataType type, object value)
        {
            if (value is string)
            {
                value = ConvertStringToValidUTF16((string)value);
            }

            if (metadata[id] != null)
            {
                metadata[id].Value = value;
                return;
            }

            metadata.Metadata.Add(new ScanObjectMetadaObject()
            {
                Id = id,
                MetadataType = type,
                Name = id,
                Title = id,
                Value = value
            });
        }

        static public UPXMLData TransformXMLUpovedomenieToMetadata(string schemaId, byte[] binaryData)
        {
            UPXMLData ret = new UPXMLData();
            XmlDocument doc = new XmlDocument();

            using (MemoryStream stream = new MemoryStream(binaryData))
            {
                doc.Load(stream);
            }

            XmlSchema schema = GetSchema(schemaId);

            XmlNamespaceManager ns = new XmlNamespaceManager(doc.NameTable);
            ns.AddNamespace("UZ", schema.TargetNamespace);

            XmlNode root = doc.SelectSingleNode("//UZ:SKE_UZSE/UZ:UZSE", ns);

            XmlNode exekutor = root.SelectSingleNode("UZ:Exekutor", ns);

            if (exekutor == null)
            {
                throw new Exception("Ekekútor v súbore XML - upovedomenie nie je zadaný!");
            }

            ret.ExekutorMeno = GetNodeText("UZ:Meno", exekutor, ns);
            ret.ExekutorSidlo = GetNodeText("UZ:Sidlo", exekutor, ns);
            ret.ExekutorICO = GetNodeText("UZ:ICO", exekutor, ns).Replace(" ", "");
            ret.ExekutorICDPH = GetNodeText("UZ:ICDPH", exekutor, ns).Replace(" ", "");

            ret.ExekutorTelefon = GetNodeText("UZ:Telefon", exekutor, ns).Replace(" ", "");
            ret.ExekutorMail = GetNodeText("UZ:Mail", exekutor, ns).Replace(" ", "");

            ret.SpisovaZnacka = GetNodeText("UZ:SpisovaZnackaExekutora", root, ns).Replace(" ", "");

            if (!string.IsNullOrEmpty(ret.SpisovaZnacka) && !ret.SpisovaZnacka.ToUpper().Contains("EX"))
            {
                ret.SpisovaZnacka = "EX" + ret.SpisovaZnacka;
            }

            ValidateSpisovaZnackaEX(ret);

            ret.ExekutorUcet = GetNodeText("UZ:UcetExekutora", root, ns).Replace(" ", "");

            string[] parts = ret.ExekutorUcet.Split(',');

            if (parts.Length > 1)
            {
                ret.ExekutorUcet = parts[0].Replace(" ", "");
            }

            ret.ExekutorBanka = GetNodeText("UZ:Banka", root, ns);

            ret.ExekutorPenaznePlnenie = GetNodeDecimal("UZ:PenaznePlnenie", root, ns);

            ret.Vydane = GetNodeText("UZ:Vydane", root, ns);

            XmlNodeList povinni = root.SelectNodes("UZ:ZoznamPovinnych", ns);

            if (povinni == null && povinni.Count <= 0)
            {
                throw new Exception("Povinný v súbore XML - upovedomenie nie je zadaný!");
            }

            foreach (XmlNode povinny in povinni)
            {
                string povinnyText = string.Empty;
                string povinnyMeno = string.Empty;
                string povinnyICO = string.Empty;
                string povinnyRC = string.Empty;
                DateTime? datumNarodenia = null;

                povinnyText = GetNodeText("UZ:Povinny", povinny, ns);

                string[] povinnyParts = povinnyText.Split(new char[] { ',', '{', '}' });

                if (povinnyParts.Length > 0)
                {
                    povinnyMeno = povinnyParts[0].Trim();
                }

                foreach (var part in povinnyParts)
                {
                    string partText = part.Trim();
                    string partTextUpper = partText.ToUpper();

                    if (partTextUpper.StartsWith("IČO:"))
                    {
                        povinnyICO = partTextUpper.Substring(4).Replace(" ", "");
                    }

                    if (partTextUpper.StartsWith("NAR.:"))
                    {
                        datumNarodenia = TransformTextDate(partTextUpper.Substring(5));
                    }

                    if (partTextUpper.StartsWith("R.Č.:"))
                    {
                        povinnyRC = partTextUpper.Substring(5).Replace(" ", "");
                    }
                    else
                    {
                        if (partTextUpper.StartsWith("R.Č:"))
                        {
                            povinnyRC = partTextUpper.Substring(4).Replace(" ", "");
                        }
                    }
                }

                ret.PovinnyText.Add(povinnyText);
                ret.PovinnyMeno.Add(povinnyMeno);
                ret.PovinnyICO.Add(povinnyICO);
                ret.PovinnyRC.Add(povinnyRC);
                ret.PovinnyDatumNarodenia.Add(datumNarodenia);
            }

            XmlNodeList opravneni = root.SelectNodes("UZ:ZoznamOpravnenych", ns);

            foreach (XmlNode opravneny in opravneni)
            {
                string opravnenyText = GetNodeText("UZ:Opravneny", opravneny, ns);

                ret.OpravnenyText.Add(opravnenyText);
            }

            XmlNode poverenie = root.SelectSingleNode("UZ:Poverenie", ns);

            if (poverenie == null)
            {
                throw new Exception("Poverenie v súbore XML - upovedomenie nie je zadané!");
            }

            ret.DoruceneDna = TransformTextDate(GetNodeText("UZ:DoruceneDna", poverenie, ns));
            ret.ZnackaER = GetNodeText("UZ:ER", poverenie, ns).Replace(" ", "");
            ret.Vydal = GetNodeText("UZ:Vydal", poverenie, ns);
            ret.DovodZastaveniaString = GetNodeText("UZ:DovodZastavenia", root, ns);

            ret.OpisSkutocnosti = GetNodeText("UZ:OpisSkutocnosti", root, ns);

            XmlNode trovyExekutora = root.SelectSingleNode("UZ:TrovyExekutoraPriZastaveni", ns);

            if (trovyExekutora != null)
            {
                ret.TrovyExekutoraVariabilnySymbol = GetNodeText("UZ:VS", trovyExekutora, ns).Replace(" ", "");
                ret.TrovyExekutoraSpolu = GetNodeDecimal("UZ:Spolu", trovyExekutora, ns);
                ret.TrovyExekutoraZaklad = GetNodeDecimal("UZ:Zaklad", trovyExekutora, ns);
                ret.TrovyExekutoraDPH = GetNodeDecimal("UZ:DPH", trovyExekutora, ns);
            }

            XmlNode vymozeneOpravnenemu = root.SelectSingleNode("UZ:VymozeneOpravnenemu", ns);

            if (vymozeneOpravnenemu == null)
            {
                throw new Exception("Vymožené oprávnenému v súbore XML - upovedomenie nie je zadané!");
            }

            ret.VymozeneOpravnenemuPohladavka = GetNodeDecimal("UZ:Pohladavka", vymozeneOpravnenemu, ns);
            ret.VymozeneOpravnenemuTrovy = GetNodeDecimal("UZ:Trovy", vymozeneOpravnenemu, ns);

            XmlNode vymozeneTrovyExekutora = root.SelectSingleNode("UZ:VymozeneTrovyExekutora", ns);

            if (vymozeneTrovyExekutora == null)
            {
                throw new Exception("Vymožené torvy exekúra v súbore XML - upovedomenie nie je zadané!");
            }

            ret.VymozeneTrovyExekutoraOdmena = GetNodeDecimal("UZ:Odmena", vymozeneTrovyExekutora, ns);
            ret.VymozeneTrovyExekutoraNahradaHotovychVydavkov = GetNodeDecimal("UZ:NahradaHotovychVydavkov", vymozeneTrovyExekutora, ns);
            ret.VymozeneTrovyExekutoraNahradaStratyCasu = GetNodeDecimal("UZ:NahradaStratyCasu", vymozeneTrovyExekutora, ns);
            ret.VymozeneTrovyExekutoraDPH = GetNodeDecimal("UZ:DPH", vymozeneTrovyExekutora, ns);

            ret.MiestoVydania = GetNodeText("UZ:MiestoVydania", root, ns);
            ret.DatumVydania = TransformTextDate(GetNodeText("UZ:DatumVydania", root, ns));

            return ret;
        }

        public static void ValidateSpisovaZnackaEX(UPXMLData ret)
        {
            ret.SpisovaZnacka = ValidateSpisovaZnackaEX(ret.SpisovaZnacka);
        }

        public static string ValidateSpisovaZnackaEX(string exZnacka)
        {
            List<string> regExs = new List<string>()
            {
                @"[0-9]{1,4}[ ]{0,1}[Ee][Xx][ ]{0,1}[0-9]{1,7}[ ]{0,1}[/][ ]{0,1}[0-9]{2,4}[ ]{0,1}[\-][ ]{0,1}[0-9]{1,3}",
                @"[Ee][Xx][ ]{0,1}[0-9]{1,7}[ ]{0,1}[/][ ]{0,1}[0-9]{2,4}[ ]{0,1}[\-][ ]{0,1}[0-9]{1,3}",
                @"[0-9]{1,4}[ ]{0,1}[Ee][Xx][ ]{0,1}[0-9]{1,7}[ ]{0,1}[/][ ]{0,1}[0-9]{2,4}",
                @"[Ee][Xx][ ]{0,1}[0-9]{1,7}[ ]{0,1}[/][ ]{0,1}[0-9]{2,4}",
                @"[0-9]{1,4}[ ]{0,1}[Cc][Bb][Ii][ ]{0,1}[/]{0,1}[ ]{0,1}[0-9]{1,7}[ ]{0,1}[/][ ]{0,1}[0-9]{2,4}",
                @"[0-9]{1,4}[ ]{0,1}[Dd][Kk][ ]{0,1}[/]{0,1}[ ]{0,1}[0-9]{1,7}[ ]{0,1}[/][ ]{0,1}[0-9]{2,4}",
                @"[0-9]{1,4}[ ]{0,1}[Kk][ ]{0,1}[/]{0,1}[ ]{0,1}[0-9]{1,7}[ ]{0,1}[/][ ]{0,1}[0-9]{2,4}",
                @"[0-9]{1,4}[ ]{0,1}[Dd][ ]{0,1}[/]{0,1}[ ]{0,1}[0-9]{1,7}[ ]{0,1}[/][ ]{0,1}[0-9]{2,4}"
            };

            string foundWord = string.Empty;

            foreach (var regEx in regExs)
            {
                Regex regexForForbidden = new Regex(regEx, RegexOptions.IgnoreCase);

                System.Text.RegularExpressions.Match fm = regexForForbidden.Match(exZnacka);

                if (fm.Success)
                {
                    while (fm.Success)
                    {
                        if (fm.Value.Length > foundWord.Length)
                        {
                            foundWord = fm.Value;
                        }

                        fm = fm.NextMatch();
                    }
                }
            }

            return foundWord;
        }
        public static string ValidateSpisovaZnackaER(string erZnacka)
        {
            List<string> regExs = new List<string>()
            {
                @"[0-9]{1,4}[ ]{0,1}[Ee][ ]{0,1}[RrKk][ ]{0,1}[/][ ]{0,1}[0-9]{1,5}[ ]{0,1}[/][ ]{0,1}[0-9]{1,4}[ ]{0,1}[\-][ ]{0,1}[0-9]{1,4}",
                @"[0-9]{1,4}[ ]{0,1}[Ee][ ]{0,1}[RrKk][ ]{0,1}[/][ ]{0,1}[0-9]{1,5}[ ]{0,1}[/][ ]{0,1}[0-9]{1,4}",
                @"[0-9]{1,4}[ ]{0,1}[Ee][ ]{0,1}[RrKk][ ]{0,1}[0-9]{1,5}[ ]{0,1}[/][ ]{0,1}[0-9]{1,4}[ ]{0,1}[\-][ ]{0,1}[0-9]{1,4}",
                @"[0-9]{1,4}[ ]{0,1}[Ee][ ]{0,1}[RrKk][ ]{0,1}[0-9]{1,5}[ ]{0,1}[/][ ]{0,1}[0-9]{1,4}",
                @"[Ee][ ]{0,1}[RrKk][ ]{0,1}[/][ ]{0,1}[0-9]{1,5}[ ]{0,1}[/][ ]{0,1}[0-9]{1,4}[ ]{0,1}[\-][ ]{0,1}[0-9]{1,4}",
                @"[Ee][ ]{0,1}[RrKk][ ]{0,1}[/][ ]{0,1}[0-9]{1,5}[ ]{0,1}[/][ ]{0,1}[0-9]{1,4}",
                @"[Ee][ ]{0,1}[RrKk][ ]{0,1}[0-9]{1,5}[ ]{0,1}[/][ ]{0,1}[0-9]{1,4}[ ]{0,1}[\-][ ]{0,1}[0-9]{1,4}",
                @"[Ee][ ]{0,1}[RrKk][ ]{0,1}[0-9]{1,5}[ ]{0,1}[/][ ]{0,1}[0-9]{1,4}",
                @"[0-9]{3,5}\*[0-9]{5,7}"
            };

            string foundWord = string.Empty;

            foreach (var regEx in regExs)
            {
                Regex regexForForbidden = new Regex(regEx, RegexOptions.IgnoreCase);

                System.Text.RegularExpressions.Match fm = regexForForbidden.Match(erZnacka);

                if (fm.Success)
                {
                    while (fm.Success)
                    {
                        if (fm.Value.Length > foundWord.Length)
                        {
                            foundWord = fm.Value;
                        }

                        fm = fm.NextMatch();
                    }
                }
            }

            return foundWord;
        }

        private static DateTime? TransformTextDate(string tempDatum)
        {
            DateTime? datum = null;

            tempDatum = tempDatum.Replace(" ", "");

            try
            {
                if (!string.IsNullOrEmpty(tempDatum))
                {
                    string[] dateParts = tempDatum.Split(new char[] { '.', '-' });
                    int day = 0;
                    int month = 0;
                    int year = 0;

                    if (dateParts.Length == 3 &&
                       int.TryParse(dateParts[0], out day) &&
                       int.TryParse(dateParts[1], out month) &&
                       int.TryParse(dateParts[2], out year))
                    {
                        if (day > 99)
                        {
                            int temp = day;
                            day = year;
                            year = temp;
                        }

                        datum = new DateTime(year, month, day);
                    }
                }
            }
            catch
            {
            }

            return datum;
        }

        private static decimal GetNodeDecimal(string nodeChildName, XmlNode node, XmlNamespaceManager ns)
        {
            try
            {
                XmlNode tempNode = node.SelectSingleNode(nodeChildName, ns);

                if (tempNode != null && tempNode.InnerText != null)
                {
                    string temp = tempNode.InnerText.Replace(" ", "");
                    decimal ret = 0;

                    if (decimal.TryParse(temp.Replace(',', '.'), NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out ret))
                    {
                        return ret;
                    }
                }
            }
            catch
            {
            }

            return 0;
        }

        private static string GetNodeText(string nodeChildName, XmlNode node, XmlNamespaceManager ns)
        {
            XmlNode tempNode = node.SelectSingleNode(nodeChildName, ns);

            if (tempNode != null && tempNode.InnerText != null)
            {
                return tempNode.InnerText;
            }

            return string.Empty;
        }

        private static string ConvertStringToValidUTF16(string v)
        {
            if (string.IsNullOrEmpty(v))
            {
                return v;
            }

            StringBuilder ret = new StringBuilder();

            foreach (var chr in v.ToCharArray())
            {
                if (chr >= 10000)
                {
                    ret.Append(' ');
                }
                else
                {
                    ret.Append(chr);
                }
            }

            return ret.ToString();
        }

        private void GetMetadataFromXml(XmlDocument xmlDoc, ScanObjectInputMetadata metadata, List<string> metadataNames)
        {
            foreach (var name in metadataNames)
            {
                XmlNode el = xmlDoc.SelectSingleNode(metadata[name].Tag);

                if (el == null)
                {
                    el = SelectSingleNode(xmlDoc, metadata[name].Tag);
                }

                if (el == null)
                {
                    continue;
                }

                switch (metadata[name].MetadataType)
                {
                    case MetadataType.String:
                    case MetadataType.Date:
                    case MetadataType.Double:
                    case MetadataType.Numeric:
                    case MetadataType.Long:
                    case MetadataType.Bool:
                    case MetadataType.FilePath:
                        metadata[name].Value = ConvertStringToValidUTF16(el.InnerText);
                        break;
                    case MetadataType.DateTime:
                        metadata[name].Value = DateTime.Parse(el.InnerText, CultureInfo.InvariantCulture, DateTimeStyles.None);
                        break;
                    default:
                        break;
                }
            }
        }

        private static XmlNode SelectSingleNode(XmlNode node, string xPath)
        {
            XmlNode el = null;

            string[] parts = xPath.Trim('/').Split('/');

            int len = parts.Length;

            for (int i = 0; i < len; i++)
            {
                XmlNodeList nodes = node.HasChildNodes ? node.ChildNodes : null;

                if (nodes == null)
                {
                    break;
                }

                XmlNode childNode = null;

                foreach (XmlNode nd in nodes)
                {
                    if (nd.Name == parts[i])
                    {
                        childNode = nd;
                        break;
                    }
                }

                if (childNode == null)
                {
                    break;
                }

                if (i + 1 == len)
                {
                    el = childNode;
                    break;
                }

                node = childNode;
            }

            return el;
        }

        public void OnAfterExportDocuments(List<IItemLocation> sucessfulyProcessedFiles, bool afterExport)
        {
            if (!afterExport)
            {
                return;
            }

            FileSystemDB localFileSystemDB = GetBatchTypeAndDocTypeFileSystemDBName();

            foreach (IItemLocation item in sucessfulyProcessedFiles)
            {
                if (item != null)
                {
                    FileSystemDBToken token = localFileSystemDB.SearchFileInDBByFullPath(item.Path);

                    string fileKey = token.PathInFileSystemDB.ToLower();

                    if (lockedGeyserDocuments.ContainsKey(fileKey))
                    {
                        Stream stream = lockedGeyserDocuments[fileKey];

                        stream.Close();
                        stream.Dispose();
                        stream = null;

                        lockedGeyserDocuments.Remove(fileKey);
                    }
                    if (localFileSystemDB.ExistsInDBByFullPath(item.Path))
                    {
                        string filePath = item.Path;
                        string outputFolder = string.Empty;

                        if (filePath.ToLower().StartsWith(configurationData.InputFolder.ToLower().TrimEnd('\\')))
                        {
                            outputFolder = CreateRelativeFolder(filePath, configurationData.InputFolder, configurationData.ProcessedFilesFolder, true);
                        }
                        else
                        {
                            outputFolder = CreateRelativeFolder(filePath, configurationData.InputFolderLocal, configurationData.ProcessedFilesFolder, true);
                        }

                        if (configurationData.XZEP)
                        {
                            string outputPath = Path.Combine(outputFolder, Path.GetFileName(filePath));
                            string bodyMessage = GetBodyMessageFilePath(filePath);
                            string csvFilePath = Path.Combine(Path.GetDirectoryName(filePath), Path.GetFileNameWithoutExtension(filePath) + ".csv");

                            string outputBodyMessagePath = Path.Combine(outputFolder, Path.GetFileName(bodyMessage));

                            if (File.Exists(filePath))
                            {
                                IOSupport.RepeatingFileCopy(filePath, outputPath, true);
                                IOSupport.RepeatingFileDelete(filePath);

                                if (filePath.ToUpper() != bodyMessage.ToUpper())
                                {
                                    IOSupport.RepeatingFileCopy(bodyMessage, outputBodyMessagePath, true);
                                    IOSupport.RepeatingFileDelete(bodyMessage);
                                }

                                if (File.Exists(csvFilePath))
                                {
                                    string outputPathCSV = Path.Combine(outputFolder, Path.GetFileName(csvFilePath));

                                    IOSupport.RepeatingFileCopy(csvFilePath, outputPathCSV, false);
                                    IOSupport.RepeatingFileDelete(csvFilePath);
                                }
                            }
                        }
                        else
                        {
                            string inputFolder = Path.GetDirectoryName(filePath);

                            if (Directory.Exists(inputFolder))
                            {
                                IOSupport.CopyDirectoryRecursive(inputFolder, outputFolder);
                                IOSupport.RepeatingDirectoryDelete(inputFolder, true);
                            }
                        }

                        localFileSystemDB.ChangeFileStateFileInDBByFullPath(token.DocumentImportToken, FileSystemDBState.Exported, Path.GetFileName(item.Path), item.Path);
                    }
                }
            }
        }

        public void OnBeforeExportDocuments(string pluginConfigurationString)
        {
            XmlDocument doc = new XmlDocument();
            doc.LoadXml(pluginConfigurationString);

            configurationData = ObjectSerializer.ObjectSerializer.Load<ConfigurationDataXZEPImport>(doc);
        }

        public void SetImportedFileAfterBatchDeleted(ImportedScanInfo scanInfo, DocumentType docType)
        {
            ItemLocation itemLocation = new ItemLocation(scanInfo.SerializedData);

            FileSystemDB localFileSystemDB = GetBatchTypeAndDocTypeFileSystemDBName();

            if (localFileSystemDB.ExistsInDBByFullPath(itemLocation.Path))
            {
                FileSystemDBToken token = localFileSystemDB.SearchFileInDBByFullPath(itemLocation.Path);

                if (token.FileSystemDBState != FileSystemDBState.Exported)
                {
                    OnlyUnlockDocumentAndRemoveFromFileSystemDB(localFileSystemDB, token);
                }
            }

            //if (alreadyExportedImported.ContainsKey(itemLocation.Path.ToLower()))
            //{
            //    alreadyExportedImported.Remove(itemLocation.Path.ToLower());
            //}
        }

        private void OnlyUnlockDocumentAndRemoveFromFileSystemDB(FileSystemDB fileSystemDB, FileSystemDBToken fileSystemDBToken)
        {
            if (fileSystemDBToken == null)
            {
                return;
            }

            lock (fileSystemDB)
            {
                string fileKey = fileSystemDBToken.PathInFileSystemDB.ToLower();

                if (lockedGeyserDocuments.ContainsKey(fileKey))
                {
                    Stream stream = lockedGeyserDocuments[fileKey];

                    stream.Close();
                    stream.Dispose();
                    stream = null;

                    lockedGeyserDocuments.Remove(fileKey);
                }

                fileSystemDB.RemoveTokenFromFileSystemDB(fileSystemDBToken);
            }
        }

        public void LockDocumentLocally(IItemLocation fileLocation)
        {
            FileSystemDB localFileSystemDB = GetBatchTypeAndDocTypeFileSystemDBName();

            if (fileLocation.Path.ToLower().StartsWith(configurationData.InputFolder.ToLower().TrimEnd('\\')))
            {
                LockFileForImport(localFileSystemDB, configurationData.InputFolder, fileLocation.Path);
            }
            else
            {
                LockFileForImport(localFileSystemDB, configurationData.InputFolderLocal, fileLocation.Path);
            }
        }

        private Process ExecuteGhostScriptShellCommand(string processFilePath, string arguments)
        {
            System.Diagnostics.ProcessStartInfo info = new System.Diagnostics.ProcessStartInfo(processFilePath);

            info.UseShellExecute = true;
            info.RedirectStandardError = false;
            info.RedirectStandardOutput = false;
            info.RedirectStandardInput = false;
            info.FileName = processFilePath;
            info.Arguments = arguments;
            info.CreateNoWindow = true;
            info.WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden;

            return System.Diagnostics.Process.Start(info);
        }

        static private string GetGhostcriptBinName(string gwBinPath)
        {
            // ak 64 bit processor, potom spusti
            if (IntPtr.Size == 8)
            {
                return Path.Combine(gwBinPath, "gswin64c.exe");
            }
            else
            {
                return Path.Combine(gwBinPath, "gswin32c.exe");
            }
        }

        private void MergePDFToFinalPDF(string gwBinPath, string pdfOutputFilePath, List<string> inputPDFFiles)
        {
            string allFiles = string.Empty;

            foreach (var inputFile in inputPDFFiles)
            {
                allFiles += string.Format("\"{0}\" ", inputFile);
            }

            Process proc = ExecuteGhostScriptShellCommand(
                GetGhostcriptBinName(gwBinPath),
                string.Format(
                    "-dBATCH -dNOPAUSE -q -sDEVICE=pdfwrite -dPDFSETTINGS=/prepress -sOutputFile=\"{0}\" {1}",
                    pdfOutputFilePath,
                    allFiles.Trim()
                    ));

            if (proc != null)
            {
                proc.WaitForExit();                
            }

            proc = null;
        }
    }
}
