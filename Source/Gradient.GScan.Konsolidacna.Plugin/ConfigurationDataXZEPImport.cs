using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Gradient.GScan.Konsolidacna.Plugin
{
    public class ConfigurationDataXZEPImport
    {
        public string InputFolder { get; set; }

        public string InputFolderLocal { get; set; }

        public string InputFileHeaderMask { get; set; }

        public string FileSystemFolder { get; set; }

        public string ProcessedFilesFolder { get; set; }

        public string NotProcessedFilesFolder { get; set; }

        public string UpovedomenieTemplateName { get; set; }

        public string LogonName { get; set; }
        public string Password { get; set; }
        public string Domain { get; set; }

        public string Url { get; set; }
        public bool IgnoreCredetials { get; set; }

        public string UserCode { get; set; }
        public string UserIDSource { get; set; }
        public string ExternAppCode { get; set; }

        public int PracoviskoIDPodatelna { get; set; }
        public int PracovnikIDPodatelna { get; set; }

        public bool XZEP { get; set; }
        public bool RefundacieMVSR { get; set; }
        public bool RefundacieVSZP { get; set; }
        public bool RefundacieSP { get; set; }
        

        public ConfigurationDataXZEPImport()
        {
            InputFileHeaderMask = "*-messageHeader.xml";
            InputFolder = string.Empty;
            InputFolderLocal = string.Empty;
            FileSystemFolder = string.Empty;
            ProcessedFilesFolder = string.Empty;
            NotProcessedFilesFolder = string.Empty;
            UpovedomenieTemplateName = "UpovedomenieTemplate.pdf";

            UserCode = "1";
            UserIDSource = "DB";
            ExternAppCode = "GSCAN";

            PracoviskoIDPodatelna = 931;
            PracovnikIDPodatelna = 654;

            XZEP = true;
            RefundacieMVSR = false;
            RefundacieVSZP = false;
            RefundacieSP = false;
        }

        public string GetRegistryUrl()
        {
            string[] parts = Url.Split(';');

            if (parts.Length > 1)
            {
                return parts[0].Trim();
            }

            return Url;
        }
        public string GetSystemUrl()
        {
            string[] parts = Url.Split(';');

            if (parts.Length > 1)
            {
                return parts[1].Trim();
            }

            return Url;
        }
    }
}
