using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Gradient.GScan.Konsolidacna.Plugin
{
    public class XZEPAttachment
    {
        string fileName = string.Empty;

        public string FileName 
        { 
            get
            {
                return fileName;
            }
            set
            {
                fileName = value;

                if( fileName != null && Path.GetFileNameWithoutExtension(fileName).Length > 40)
                {
                    fileName = string.Format("{0}_{1}.{2}",
                        Path.GetFileNameWithoutExtension(fileName).Substring(0, 10),
                        Guid.NewGuid(),
                        Path.GetExtension(fileName));
                }
            }
        }
        public string Id { get; set; }
        public string Name { get; set; }
        public byte[] BinaryData { get; set; }

        public XZEPAttachment()
        {
            Id = string.Empty;
            BinaryData = null;
            Name = string.Empty;
        }
    }
}
