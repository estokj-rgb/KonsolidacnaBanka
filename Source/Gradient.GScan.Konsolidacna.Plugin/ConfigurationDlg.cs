using GScanInterfaces;
using Indexer.GScanExtension;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.OleDb;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Gradient.GScan.Konsolidacna.Plugin
{
    public partial class ConfigurationDlg : Form
    {
        public ConfigurationData ConfigurationData
        {
            get
            {
                ConfigurationData newData = new ConfigurationData()
                {
                    OleDBConnectString = textBoxOleDBConnectString.Text
                };

                return newData;
            }

            set
            {
                textBoxOleDBConnectString.Text = value.OleDBConnectString;
            }
        }

        public ConfigurationDlg()
        {
            InitializeComponent();
        }

        private void buttonTest_Click(object sender, EventArgs e)
        {
            try
            {
                ValidateConnection(textBoxOleDBConnectString.Text);

                MessageBox.Show("Connection has been verified!");
            }
            catch(Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        public static void ValidateConnection(string connectString)
        {
            List<KeyValuePair<string, Dictionary<string, string>>> ret = new List<KeyValuePair<string, Dictionary<string, string>>>();

            using (OleDbConnection connection = new OleDbConnection(connectString))
            {
                connection.Open();
            }
        }
    }
}
