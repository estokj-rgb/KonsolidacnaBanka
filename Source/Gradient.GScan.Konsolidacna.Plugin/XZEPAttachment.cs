using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Gradient.GScan.Konsolidacna.Plugin
{
    public class XZEPAttachment
    {
        public string FileName { get; set; }
        public string Id { get; set; }
        public string Name { get; set; }
        public byte[] BinaryData { get; set; }

        public XZEPAttachment()
        {
            FileName = string.Empty;
            Id = string.Empty;
            BinaryData = null;
            Name = string.Empty;
        }
    }
}
