using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Gradient.GScan.Konsolidacna.Plugin;
using Gradient.GScan.Konsolidacna.Plugin.MisSystem;
using Gradient.GScan.Konsolidacna.Plugin.MisRegistratura;
using System.Net;

namespace Gradient.GScan.Konsolidacna.Plugin.Registratura
{
    public class RegistraturaSVC
    {
        public bool IgnoreCredentials { get; set; }
        public string LogonName { get; set; }
        public string Password { get; set; }        
        public string Domain { get; set; }
        public string RegistraturaUrl { get; set; }
        public string SystemUrl { get; set; }

        public RegistraturaSVC()
        {
            IgnoreCredentials = true;
            LogonName = string.Empty;
            Password = string.Empty;
            Domain = string.Empty;
            RegistraturaUrl = string.Empty;
            SystemUrl = string.Empty;
        }

        public MIS_System_WSService GetMisSystemWS()
        {
            MIS_System_WSService webObj = new MIS_System_WSService();

            webObj.Url = SystemUrl;

            if (IgnoreCredentials)
            {
                webObj.Credentials = System.Net.CredentialCache.DefaultCredentials;
            }
            else
            {
                webObj.PreAuthenticate = true;
                webObj.Credentials = new NetworkCredential(LogonName, Password, Domain);
            }

            return webObj;
        }

        public MIS_Registratura_WSService GetMisRegistraturaWS()
        {
            MIS_Registratura_WSService webObj = new MIS_Registratura_WSService();

            webObj.Url = RegistraturaUrl;

            if (IgnoreCredentials)
            {
                webObj.Credentials = System.Net.CredentialCache.DefaultCredentials;
            }
            else
            {
                webObj.PreAuthenticate = true;
                webObj.Credentials = new NetworkCredential(LogonName, Password, Domain);
            }

            return webObj;
        }
    }
}
