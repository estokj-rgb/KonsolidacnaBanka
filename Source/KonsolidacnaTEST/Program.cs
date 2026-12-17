using Gradient.GScan.Konsolidacna.Plugin;
using Gradient.GScan.Konsolidacna.Plugin.DBLookups;
using Gradient.GScan.Konsolidacna.Plugin.MisRegistratura;
using Gradient.GScan.Konsolidacna.Plugin.MisSystem;
using Gradient.GScan.Konsolidacna.Plugin.Registratura;
using Gradient.ObjectSerializer;
using GScanInterfaces;
using GScanInterfaces.Geyser;
using Indexer.GScanExtension;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Xml;

namespace KonsolidacnaTEST
{
    class Program
    {
        static void ConfigureMainProperties(string batchTypesFolder, string documentTypesFolder, string scannerJobsFolder, string batchesFolder, string exportFolder, string workFolder, string logFolder, string interfacesFolder, string licenseServerName)
        {
            MainProperties.MainPropertiesGlobal = new MainProperties()
            {
                BatchTypesDirectory = batchTypesFolder,
                DocumentTypesPath = documentTypesFolder,
                ScanJobsDirectory = scannerJobsFolder,
                RawBatchesDirectory = batchesFolder,
                RawExportDirectory = exportFolder,
                RawWorkDirectory = workFolder,
                RawLogDirectory = logFolder,
                TemplatesPath = string.Empty,
                InterfacesPath = interfacesFolder,
                CloudStorageTraceLevel = "None",
                LicenseServerName = licenseServerName,
                GeyserMode = true,
                LMTemplates = string.Empty,
                ClassificationDBFolder = string.Empty,
                ClassificationStopWords = string.Empty
            };

            AppDomain currentDomain = AppDomain.CurrentDomain;
            currentDomain.AssemblyResolve += new ResolveEventHandler(currentDomain_AssemblyResolve);
        }

        private static Assembly currentDomain_AssemblyResolve(object sender, ResolveEventArgs args)
        {
            string interfacesPath = MainProperties.MainPropertiesGlobal.InterfacesPath;
            
            if (args.Name.ToLower().Contains("gradient.gloudscan.fulltext"))
            {
            }


            string folderPath = System.IO.Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            string assemblyPath = System.IO.Path.Combine(folderPath, new AssemblyName(args.Name).Name + ".dll");

            if (!File.Exists(assemblyPath))
            {
                // try BatchTypes interfaces
                //folderPath = System.IO.Path.Combine(interfacesPath, "Interfaces");

                folderPath = interfacesPath;

                assemblyPath = System.IO.Path.Combine(folderPath, new AssemblyName(args.Name).Name + ".dll");

                if (!File.Exists(assemblyPath))
                {
                    return null;
                }
                else
                {
                    return Assembly.LoadFrom(assemblyPath);
                }
            }
            else
            {
                return Assembly.LoadFrom(assemblyPath);
            }
        }

        public static IBatchObjectInterface CreateAndConfigureBatchObject(BatchType batchType)
        {
            if (string.IsNullOrEmpty(batchType.BatchNameGeneratorModule) ||
                string.IsNullOrEmpty(batchType.BatchNameGeneratorObject))
            {
                throw new Exception(string.Format("Batch interface is not set: {0} ({1})", batchType.Name, batchType.BatchTypeFileName));
            }

            string dllBatchPath = Path.Combine(MainProperties.MainPropertiesGlobal.DocumentTypesPath, batchType.BatchModule);

            Type bchObjType = Type.GetType(string.Format("{1}, {0}", Path.GetFileNameWithoutExtension(batchType.BatchModule), batchType.BatchObject), true);
            IBatchObjectInterface batchObj = Activator.CreateInstance(bchObjType) as IBatchObjectInterface;

            if (batchObj != null)
            {
                string batchTypePath = System.IO.Path.Combine(
                        MainProperties.MainPropertiesGlobal.BatchTypesDirectory,
                        batchType.BatchTypeFileName);

                XmlNode setupNode = DefaultSetupObject.LoadSetupNode(batchTypePath, batchObj);

                ISetupInterface setupInterface = batchObj as ISetupInterface;
                if (setupInterface != null)
                {
                    setupInterface.LocalSetupFolder = batchType.Name;
                    setupInterface.MainProperties = MainProperties.MainPropertiesGlobal;
                }

                batchObj.SetupNode = setupNode;
            }
            return batchObj;
        }

        public static BatchObjectWithExport CreateBatchObject(BatchType batchType)
        {
            if (batchType == null)
            {
                throw new ArgumentNullException("batchType", "Parameter is null!");
            }

            IBatchObjectInterface batchObj = CreateAndConfigureBatchObject(batchType);

            string rr = batchObj.GetType().ToString();

            if (batchObj is BatchObjectWithExport)
            {
                return batchObj as BatchObjectWithExport;
            }

            return null;
        }

        public static Indexer.GScanExtension.BatchNameGenerator CreateBatchNameGeneratorObject(BatchType batchType)
        {
            if (batchType == null)
            {
                throw new ArgumentNullException("batchType", "Parameter is null!");
            }

            Type bchObjType = Type.GetType(string.Format("{1}, {0}", Path.GetFileNameWithoutExtension(batchType.BatchNameGeneratorModule), batchType.BatchNameGeneratorObject), true);
            IBatchNameGeneratorInterface generateBatchNameObj = Activator.CreateInstance(bchObjType) as IBatchNameGeneratorInterface;

            ISetupInterface setupInterface = generateBatchNameObj as ISetupInterface;
            if (setupInterface != null)
            {
                setupInterface.MainProperties = MainProperties.MainPropertiesGlobal;
            }

            generateBatchNameObj.SetupNode = GScanInterfaces.DefaultSetupObject.LoadSetupNode(
                System.IO.Path.Combine(
                MainProperties.MainPropertiesGlobal.BatchTypesDirectory,
                    batchType.BatchTypeFileName), generateBatchNameObj);

            return generateBatchNameObj as Indexer.GScanExtension.BatchNameGenerator;
        }

        static public PreIndexer CreatePreIndexerObject(DocumentType documentType, IScanObject scanObject)
        {
            if (documentType == null)
            {
                throw new ArgumentNullException("documentType");
            }

            Type preindexerObjType = Type.GetType(string.Format("{1}, {0}", Path.GetFileNameWithoutExtension(documentType.PreIndexModule), documentType.PreIndexObject), true);
            IPagePreIndexInterface preIndexerObject = Activator.CreateInstance(preindexerObjType) as IPagePreIndexInterface;

            ISetupInterface setupInterface = preIndexerObject as ISetupInterface;
            if (setupInterface != null)
            {
                setupInterface.MainProperties = MainProperties.MainPropertiesGlobal;
            }

            preIndexerObject.SetupNode =
                GScanInterfaces.DefaultSetupObject.LoadSetupNode(
                    System.IO.Path.Combine(
                        MainProperties.MainPropertiesGlobal.DocumentTypesPath,
                        documentType.FileName), preIndexerObject);

            return preIndexerObject as PreIndexer;
        }

        static public void DisposeScanObject(IScanObject scanObject)
        {
            if (scanObject != null)
            {
                scanObject.CloseScanner();
                scanObject.CloseObject();
                scanObject = null;
            }
        }

        static public IScanObject CreateScanObject(DocumentType documentType)
        {
            if (documentType == null)
            {
                throw new ArgumentNullException("documentType");
            }

            Type scanObjType = Type.GetType(string.Format("{1}, {0}", Path.GetFileNameWithoutExtension(documentType.ScanModule), documentType.ScanObject), true);
            IScanObject scanObject = Activator.CreateInstance(scanObjType) as IScanObject;

            ISetupInterface setupInterface = scanObject as ISetupInterface;
            if (setupInterface != null)
            {
                setupInterface.MainProperties = MainProperties.MainPropertiesGlobal;
            }

            scanObject.SetupNode = GScanInterfaces.DefaultSetupObject.LoadSetupNode(
                System.IO.Path.Combine(
                    MainProperties.MainPropertiesGlobal.DocumentTypesPath,
                    documentType.FileName),
                scanObject);

            scanObject.ScanDocumentType = documentType;

            if (!scanObject.InitObject())
            {
                return null;
            }

            return scanObject;
        }

        static public void TestVEC()
        {
            List<string> lines = new List<string>(File.ReadAllLines(@"X:\Projects\Konsolidacna\SpracovanieDoslejElektronickejPosty\Doc\PoleVEC.txt"));

            for (int i = lines.Count - 1; i >= 0; i--)
            {
                if (lines[i].Length < 50)
                {
                    lines.RemoveAt(i);
                }
            }            


            foreach (var line in lines)
            {
                string[] parts = line.Split('\t');

                if (parts.Length == 3)
                {
                    DataRow row = ExekucieDocPlugin.ParsePoleVEC(parts[0]);

                    if (ExekucieDocPlugin.BirthDateAndRCValidated(row) || ExekucieDocPlugin.CheckICO(row["POVINNY_ICO"]))
                    {

                    }
                    else
                    {
                    }
                }
            }
        }        

        static void Main(string[] args)
        {
            //TimeSpan timeout = new TimeSpan(2 / 60, 2 % 60, 0);

            //using (DBLookupClient client = DBLookupClient.CreateClient(new Uri(string.Format("net.tcp://{0}:{1}/DBLookups", "JESTOK", "8897")), timeout, 10485760, 10485760))
            //{
            //    try
            //    {
            //        List<DataRow> rows = client.AdvanceFind("danovy urad Banska Bystrica", SearchTypeAdvanceFind.DanovyUrad);

            //        rows = client.GetAllData(SearchTypeGetAll.DanoveUrady);

            //        //List<DataRow> dlznici = BatchPlugin.ReadStringTable("dbo.cis_dlznici INNER JOIN dbo.cis_fopo ON dbo.cis_dlznici.nb_fyzicka_osoba = dbo.cis_fopo.nb_partner_typ_id", "dlznik_id", 100, new List<string>() { "dlznik_id", "s_partner_nazov", "s_ico", "s_rc", "s_meno", "s_priezvisko", "s_rodne_priezvisko", "fopo", "nl_zamestnanec_id", "nl_pravnik_id" }, string.Format("dlznik_id like '{0}%'", rows[0].ID));
            //    }
            //    catch (Exception ex)
            //    {
            //        client.Abort();
            //        throw ex;
            //    }
            //}

            //TestVEC();

            //List<RootFileInfo> notFn = ObjectSerializer.Load<List<RootFileInfo>>(@"C:\---\NotFinished.xml");

            //List<string> allFiles = new List<string>(File.ReadAllLines(@"C:\---\allFiles.txt"));

            //List<string> duplicit = new List<string>();

            //List<string> notProcessedFiles = new List<string>();

            //List<string> notFound = new List<string>()
            //{
            //    "678895.xml",
            //    "675108.xml",
            //    "675104.xml",
            //    "675099.xml",
            //    "675074.xml",
            //    "675064.xml",
            //    "674864.xml",
            //    "671409.xml",
            //    "671405.xml",
            //    "671398.xml",
            //    "671056.xml",
            //    "671055.xml",
            //    "671054.xml",
            //    "670706.xml",
            //    "670704.xml",
            //    "670655.xml",
            //    "670654.xml",
            //    "670652.xml",
            //    "670651.xml",
            //    "670649.xml",
            //    "670648.xml",
            //    "670646.xml",
            //    "670544.xml",
            //    "670543.xml",
            //    "670510.xml",
            //    "670509.xml",
            //    "670456.xml",
            //    "670455.xml",
            //    "670454.xml",
            //    "670452.xml",
            //    "670443.xml",
            //    "670418.xml",
            //    "670417.xml",
            //    "670414.xml",
            //    "670412.xml",
            //    "670411.xml",
            //    "670376.xml"
            //};

            //Dictionary<string, RootFileInfo> hash = new Dictionary<string, RootFileInfo>();

            //foreach (var item in notFn)
            //{
            //    string key = Path.GetFileName(item.DocumentIdentifier).ToLower();

            //    if( hash.ContainsKey(key))
            //    {
            //        duplicit.Add(key);
            //        continue;
            //    }

            //    hash.Add(key, item);

            //    notProcessedFiles.Add("'" + key + "',");
            //}

            //foreach (var item in notFound)
            //{
            //    if( !hash.ContainsKey(item))
            //    {

            //    }
            //}

            //Dictionary<string, RootFileInfo> missing = new Dictionary<string, RootFileInfo>();

            //foreach (var key in hash.Keys)
            //{
            //    if( !allFiles.Contains(key) )
            //    {
            //        missing.Add(key, hash[key]);
            //    }
            //}

            //List<string> missingFiles = new List<string>();

            //foreach (var mis in missing)
            //{
            //    if (mis.Value.DocumentIdentifier.Contains("20200427"))
            //    {
            //        missingFiles.Add(mis.Key + ", " + mis.Value.DocumentIdentifier);

            //        string source = mis.Value.DocumentIdentifier.Replace("e:\\", @"\\10.0.0.83\e$\");
            //        string destination = Path.Combine(@"\\10.0.0.83\e$\GRADIENTData\New folder\ToReimport", Path.GetFileName(source));

            //        string sourceCSV = source.ToLower().Replace(".xml", ".csv");
            //        string destinationCSV = destination.ToLower().Replace(".xml", ".csv");

            //        File.Copy(source, destination);
            //        File.Copy(sourceCSV, destinationCSV);

            //    }
            //}


            //File.WriteAllLines(@"C:\---\Missing.txt", missingFiles);
            //File.WriteAllLines(@"C:\---\NotFinishedNames.txt", notProcessedFiles);

            ////string rootDBFolder = Path.Combine(@"\\10.0.0.83\e$\GRADIENTData\New folder", "XZEPImporter");

            ////FileSystemDB fileSystemDB = new FileSystemDB(rootDBFolder, true);

            ////List<RootFileInfo> notFinished = new List<RootFileInfo>();

            ////foreach (var key in fileSystemDB.FileMappingForQuickSearch.Keys)
            ////{
            ////    RootFileInfo fileInfo = fileSystemDB.FileMappingForQuickSearch[key];

            ////    if( !fileInfo.FilePathInFileSystemDB.EndsWith(".e"))
            ////    {
            ////        notFinished.Add(fileInfo);
            ////    }
            ////}

            ////ObjectSerializer.Save<List<RootFileInfo>>(Path.Combine(@"\\10.0.0.83\e$\GRADIENTData\New folder", "NotFinished.xml"), notFinished);

            //return;

            //string outputPath = @"X:\Projects\Konsolidacna\SpracovanieDoslejElektronickejPosty\Chyby Rozpoznania\20200406\Reimport2";

            //StringBuilder miis = new StringBuilder();

            //foreach (var fl in file)
            //{
            //    string file2Xml = Path.Combine(@"X:\Projects\Konsolidacna\SpracovanieDoslejElektronickejPosty\Chyby Rozpoznania\20200406", Path.GetFileNameWithoutExtension(fl) + ".xml");
            //    string file2Csv = Path.Combine(@"X:\Projects\Konsolidacna\SpracovanieDoslejElektronickejPosty\Chyby Rozpoznania\20200406", Path.GetFileNameWithoutExtension(fl) + ".csv");

            //    if (!File.Exists(file2Xml) || !File.Exists(file2Csv))
            //    {
            //        string flXML = Path.Combine(Path.GetDirectoryName(fl), Path.GetFileNameWithoutExtension(fl) + ".csv");
            //        if (File.Exists(fl) && File.Exists(flXML))
            //        {
            //            //Console.WriteLine("OK: " + fl);
            //            File.Copy(fl, Path.Combine(outputPath, Path.GetFileNameWithoutExtension(fl) + ".xml"), true);
            //            File.Copy(flXML, Path.Combine(outputPath, Path.GetFileNameWithoutExtension(fl) + ".csv"), true);
            //        }
            //        else
            //        {
            //            file2Xml = Path.Combine(@"\\10.0.0.83\e$\GRADIENTData\Data\DoslaPosta-Input", Path.GetFileName(Path.GetDirectoryName(fl)), Path.GetFileNameWithoutExtension(fl) + ".xml");
            //            file2Csv = Path.Combine(@"\\10.0.0.83\e$\GRADIENTData\Data\DoslaPosta-Input", Path.GetFileName(Path.GetDirectoryName(fl)), Path.GetFileNameWithoutExtension(fl) + ".csv");

            //            if (File.Exists(file2Xml) && File.Exists(file2Csv))
            //            {
            //                ///Console.WriteLine("OK: " + fl);

            //            }
            //            else
            //            {
            //                Console.WriteLine("Missing: " + fl);

            //                miis.AppendLine(Path.GetFileNameWithoutExtension(fl));
            //                continue;
            //            }
            //        }
            //    }

            //    //File.Copy(file2Xml, Path.Combine(outputPath, Path.GetFileNameWithoutExtension(fl) + ".xml"), true);
            //    //File.Copy(file2Csv, Path.Combine(outputPath, Path.GetFileNameWithoutExtension(fl) + ".csv"), true);
            //}


            //File.WriteAllText(Path.Combine(outputPath, "out.txt"), miis.ToString());

            //return;

            //Console.WriteLine("Finished!");

            //return;

            //string[] files2 = Directory.GetFiles(@"\\10.0.0.83\E$\GRADIENTData\Data\NotImportedFiles 18-19.2020", "*.xml", SearchOption.AllDirectories);
            //string outputFolder = @"\\10.0.0.83\E$\GRADIENTData\Data\NotImportedFiles 17.2020 - priority";

            //foreach (var file in files2)
            //{
            //    if( ids.Contains(Path.GetFileNameWithoutExtension(file)))
            //    {
            //        string xmlFile = Path.Combine(outputFolder, Path.GetFileName(file));

            //        string inCsvFile = Path.Combine(Path.GetDirectoryName(file), Path.GetFileNameWithoutExtension(file) + ".csv");
            //        string csvFile = Path.Combine(outputFolder, Path.GetFileNameWithoutExtension(file) + ".csv");

            //        File.Move(file, xmlFile);
            //        File.Move(inCsvFile, csvFile);
            //    }
            //}

            //return;

            //StringBuilder ret = new StringBuilder();

            //int i = 0;

            //foreach (var csvFile in csvFiles)
            //{
            //    try
            //    {
            //        string[] lines = File.ReadAllLines(csvFile, Encoding.UTF7);

            //        foreach (var line in lines)
            //        {
            //            if (!string.IsNullOrEmpty(line))
            //            {
            //                string[] parts = line.Replace("\";\"", "###").Replace("\";", "###").Split(new string[] { "###" }, StringSplitOptions.None);

            //                if (parts.Length >= 4)
            //                {
            //                    string CSVRegistryNumber01 = parts[0].Trim('\"').Trim().Split('/')[0];

            //                    if (ids.Contains(CSVRegistryNumber01))
            //                    {
            //                        ret.AppendLine(CSVRegistryNumber01 + "," + Path.GetFileNameWithoutExtension(csvFile));
            //                    }
            //                }
            //            }
            //        }
            //    }
            //    catch
            //    {

            //    }

            //    Console.WriteLine((i++).ToString());
            //}

            //File.WriteAllText(@"c:\1.txt", ret.ToString());

            //return;

            //    List<string> filesToCopy = new List<string>(File.ReadAllLines("Files.txt"));

            //    foreach (var file in filesToCopy)
            //    {
            //        string csvFile = Path.Combine(Path.GetDirectoryName(file), Path.GetFileNameWithoutExtension(file) + ".csv");

            //        if( File.Exists(file) && File.Exists(csvFile))
            //        {
            //            File.Copy(file, Path.Combine(@"E:\GRADIENTData\FilesToReimport", Path.GetFileName(file)), true);
            //            File.Copy(csvFile, Path.Combine(@"E:\GRADIENTData\FilesToReimport", Path.GetFileName(csvFile)), true);
            //        }
            //    }


            //    return;

            MainProperties.MainPropertiesGlobal = new MainProperties()
            {
                RawWorkDirectory = @"C:\---\Konsol\InputDocs"
            };

            string[] files = Directory.GetFiles(args.Length > 0 ? args[0] : @"C:\---\Konsol\In", "*.xml");

            // UBL e-faktúry: súhrn + rozpis DPH podľa konfigurácie (zvýšená 23 %, znížená 5 %)
            StringBuilder ublReport = new StringBuilder();
            ublReport.AppendLine("Subor;Typ;Cislo;Dodavatel;ICO;Sadzby;ZakladZaD;DphZaD;ZakladZnD;DphZnD;ZakladBez;SumaSDPH;Polozky;NeznameSadzby");

            foreach (var filePath in files)
            {
                //string filePath = @"X:\Projects\Konsolidacna\SpracovanieDoslejElektronickejPosty\Chyby Rozpoznania\XZEP\403365.xml";

                XZEPItem item = new XZEPItem()
                {
                    Id = filePath,
                    Name = Path.GetFileName(filePath),
                    ParentId = Path.GetDirectoryName(filePath),
                    Path = filePath
                };

                item.Streams.Clear();

                ConfigurationDataXZEPImport configurationData = new ConfigurationDataXZEPImport();

                System.Reflection.Assembly assembly2 = System.Reflection.Assembly.GetExecutingAssembly();
                string upovedomenieTemplatePath = Path.Combine(Path.GetDirectoryName(assembly2.Location), "UZSE_schemas", configurationData.UpovedomenieTemplateName);

                //item.Streams.AddRange(GetXZEPFileStreams(item, true));
                Gradient.GScan.Konsolidacna.Plugin.ImporterXZEP.GetXZEPFileStreams(item, false, upovedomenieTemplatePath);

                if (item.Streams.Count > 0)
                {
                    for (int i = 0; i < item.Streams.Count; i++)
                    {
                        Console.WriteLine("STREAM " + Path.GetFileName(filePath) + " | " + item.Streams[i].FileName + " | IgnoreTemplateOCR=" + (!string.IsNullOrEmpty(item.UblStreamId) && item.Streams[i].Id == item.UblStreamId));
                        System.IO.File.WriteAllBytes(
                            Path.Combine(@"C:\---\Konsol\Out", item.Streams[i].FileName), item.Streams[i].BinaryData);

                        if (item.XmlAttachment != null && item.XmlAttachment.BinaryData != null)
                        {
                            System.IO.File.WriteAllBytes(
                            Path.Combine(@"C:\---\Konsol\Out", item.Streams[i].FileName + ".xml"), item.XmlAttachment.BinaryData);

                            UPXMLData data = Gradient.GScan.Konsolidacna.Plugin.ImporterXZEP.TransformXMLUpovedomenieToMetadata(item.XmlAttachment.Id, item.XmlAttachment.BinaryData);

                            ObjectSerializer.Save<UPXMLData>(Path.Combine(@"C:\---\Konsol\Out", item.Streams[i].FileName + ".dat.xml"), data);
                        }
                    }

                    //ImporterXZEP imp = new ImporterXZEP();
                    //imp.configurationData = new ConfigurationDataXZEPImport()
                    //{
                    //    InputFolder = @"X:\Projects\Konsolidacna\SpracovanieDoslejElektronickejPosty\Input",
                    //    InputFolderLocal = @"X:\Projects\Konsolidacna\SpracovanieDoslejElektronickejPosty\InputFinal"
                    //};

                    //ScanObjectInputMetadata metadata = imp.ImportFileMetadata(item, 0);

                    //XmlDocument xmlDoc = new XmlDocument();
                    //XmlElement xmlNode = xmlDoc.CreateElement("MainInfo") as XmlElement;                    

                    //string metadataStr = metadata == null ? string.Empty : ObjectSerializer.Save<ScanObjectInputMetadata>(metadata).InnerXml;

                    //xmlNode.SetAttribute("InputMetadata", metadataStr);
                }

                if (item.UblInvoice != null)
                {
                    UBLInvoiceData d = item.UblInvoice;

                    ObjectSerializer.Save<UBLInvoiceData>(Path.Combine(@"C:\---\Konsol\Out", Path.GetFileNameWithoutExtension(filePath) + ".ubl.dat.xml"), d);

                    UBLVatBreakdown vat = UBLVatBreakdown.Compute(d, 23m, 5m);
                    Func<decimal, string> f = v => v.ToString("0.00", CultureInfo.InvariantCulture);

                    ublReport.AppendLine(string.Join(";", new string[]
                    {
                        Path.GetFileName(filePath),
                        d.DocumentType,
                        d.CisloFaktury,
                        d.Dodavatel.Nazov,
                        d.Dodavatel.ICO,
                        string.Join("|", d.RekapitulaciaDPH.Select(t => f(t.Sadzba))),
                        f(vat.ZakladZaD), f(vat.DphZaD), f(vat.ZakladZnD), f(vat.DphZnD), f(vat.ZakladBez),
                        f(d.SumaSDPH),
                        d.Polozky.Count.ToString(),
                        string.Join("|", vat.UnknownRates.Select(r => f(r)))
                    }));
                }
                else
                {
                    ublReport.AppendLine(Path.GetFileName(filePath) + ";(nie je UBL)");
                }
            }

            File.WriteAllText(@"C:\---\Konsol\Out\UBLReport.csv", ublReport.ToString(), Encoding.UTF8);
            Console.WriteLine(ublReport.ToString());
        }
    }
}
