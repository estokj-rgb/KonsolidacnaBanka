using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Gradient.GScan.Konsolidacna.Plugin
{
    public class ConfigurationData
    {
        public string OleDBConnectString { get; set; }

        public string InvoicePluginConfigurationString { get; set; }

        public ConfigurationData()
        {
            OleDBConnectString = string.Empty;
            InvoicePluginConfigurationString = string.Empty;
        }
    }
}
