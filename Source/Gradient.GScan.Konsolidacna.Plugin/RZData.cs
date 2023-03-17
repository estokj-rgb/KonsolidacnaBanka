using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Gradient.GScan.Konsolidacna.Plugin
{
    [Serializable]
    public class RZData
    {
        public string CisloRZ { get; set; }
        public int IDRZ { get; set; }

        public string OriginalCisloRZ { get; set; }

        public RZData()
        {
            OriginalCisloRZ = string.Empty;
            CisloRZ = string.Empty;
            IDRZ = 0;
        }
    }
}
