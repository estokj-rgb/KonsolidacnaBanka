using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Serialization;

namespace Gradient.GScan.Konsolidacna.Plugin.DBLookups
{
    [DataContract]
    public class DataRow
    {
        string id = string.Empty;

        List<string> cells = new List<string>();
        List<string> columns = new List<string>();

        [DataMember]
        public List<string> Cells
        {
            get { return cells; }
            private set { cells = value; }
        }

        [DataMember]
        public List<string> Columns
        {
            get { return columns; }
            private set { columns = value; }
        }

        [DataMember]
        public string ID
        {
            get { return id; }
            set { id = value; }
        }

        [IgnoreDataMember]
        public string this[string columnName]
        {
            get
            {
                int index = columns.IndexOf(columnName);

                if( index >= 0)
                {
                    return cells[index];
                }

                return string.Empty;
            }
        }
    }
}
