using System;
using System.Collections.Generic;
using System.Diagnostics.Eventing.Reader;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Gradient.GScan.Konsolidacna.Plugin
{
    public class ConfigurationDataExekucie
    {
        readonly DateTime oldVatRatesDate = new DateTime(2025, 1, 1, 0, 0, 0);

        public string InvoicePluginConfigurationString { get; set; }
        public string LookupDBServerAndPortName { get; set; }
        public bool LookupDBServerAndPortNameValidated { get; set; }

        public string ZnizenaDanString { get; set; }
        public string ZvysenaDanString { get; set; }

        public int IdUznesenie { get; set; }
        public int IdUpovedomenie { get; set; }
        public int IdDolozka { get; set; }

        public int IdUpovedomenieOZastaveniStarejExekucie { get; set; }

        public string LogonName { get; set; }
        public string Password { get; set; }
        public string Domain { get; set; }

        public string Url { get; set; }
        public bool IgnoreCredetials { get; set; }

        public string UserCode { get; set; }
        public string UserIDSource { get; set; }
        public string ExternAppCode { get; set; }

        public int PracoviskoIDInvoice { get; set; }
        public int PracovnikIDInvoice { get; set; }

        public int PracoviskoIDPodatelna { get; set; }
        public int PracovnikIDPodatelna { get; set; }

        public int PracoviskoIDPodatelnaCheckbox { get; set; }
        public int PracovnikIDPodatelnaCheckbox { get; set; }

        public List<int> IDDocTypesToKeepZamestnavatel { get; set; }

        public List<int> IDPovinnyExekutor { get; set; }

        public string ICOSocialnaPoistovna { get; set; }

        public string AdresaSocialnaPoistovna { get; set; }

        public string VybraniPostupcovia { get; set; }

        public int InvoiceSubDocTypeID { get; set; }
        public int RefundaciaSubDocTypeID { get; set; }
        public int RefundaciaSubDocTypeSPID { get; set; }
        public int RefundaciaAttSubDocTypeID { get; set; }

        public int RefundaciaAttSubDocTypeSPID { get; set; }

        public int RefundaciaIDOdosielatela { get; set; }
        public int RefundaciaIDOdosielatelaSP { get; set; }

        //public int IDSprava { get; set; }

        public decimal GetZnizenaDan(DateTime? vatDate)
        {
            if (!vatDate.HasValue || vatDate.Value >= oldVatRatesDate )
            {
                return decimal.Parse(ZnizenaDanString.Replace(",", "."), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);
            }
            else
            {
                return 10;
            }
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


        public decimal GetZvysenaDan(DateTime? vatDate)
        {
            if (!vatDate.HasValue || vatDate.Value >= oldVatRatesDate)
            {
                return decimal.Parse(ZvysenaDanString.Replace(",", "."), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);
            }
            else
            {
                return 20;
            }
        }

        public ConfigurationDataExekucie()
        {
            LookupDBServerAndPortName = string.Empty;
            InvoicePluginConfigurationString = string.Empty;
            LookupDBServerAndPortNameValidated = false;
            ZnizenaDanString = "0";
            ZvysenaDanString = "0";

            UserCode = "1";
            UserIDSource = "DB";
            ExternAppCode = "GSCAN";
            IdUznesenie = 2;
            IdUpovedomenie = 3;
            IdDolozka = 4;
            IdUpovedomenieOZastaveniStarejExekucie = 47;

            PracoviskoIDInvoice = 634;
            PracovnikIDInvoice = 783;

            PracoviskoIDPodatelna = 931;
            PracovnikIDPodatelna = 654;

            PracoviskoIDPodatelnaCheckbox = 635;
            PracovnikIDPodatelnaCheckbox = 0;

            ICOSocialnaPoistovna = "30807484";
            AdresaSocialnaPoistovna = "Ul. 29. augusta 8|813 63|Bratislava";

            VybraniPostupcovia = "35937874, 30807484, 00156426, 30794536";

            InvoiceSubDocTypeID = 75;
            RefundaciaSubDocTypeID = 95;
            RefundaciaAttSubDocTypeID = 96;

            RefundaciaSubDocTypeSPID = 97;
            RefundaciaAttSubDocTypeSPID = 98;

            RefundaciaIDOdosielatela = 1002134;

            RefundaciaIDOdosielatelaSP = 1181452;

            IDPovinnyExekutor = new List<int>();

            //IDSprava = 51;
        }
    }
}
