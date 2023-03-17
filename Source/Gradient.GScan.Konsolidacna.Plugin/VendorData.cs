using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Gradient.GScan.Konsolidacna.Plugin
{
    public class VendorData
    {
        public string Id { get; set; }
        public string ICO { get; set; }
        public string DIC { get; set; }
        public string ICDPH { get; set; }
        public string IBAN { get; set; }
        public string GroupID { get; set; }

        public VendorData()
        {
            Id = string.Empty;
            ICO = string.Empty;
            DIC = string.Empty;
            ICDPH = string.Empty;            
            IBAN = string.Empty;
            GroupID = string.Empty;
        }
    }
}
