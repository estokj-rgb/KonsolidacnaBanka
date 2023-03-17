using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Xml.Serialization;

namespace Gradient.GScan.Konsolidacna.Plugin.GScanWrapper
{
    public class BitmapInfo
    {
        int width = 0;
        int height = 0;
        int dpi = 0;
        int bits = 0;
        decimal fileSize = 0;

        public int Width
        {
            get { return width; }
            set { width = value; }
        }
        public int Height
        {
            get { return height; }
            set { height = value; }
        }
        public int Dpi
        {
            get { return dpi; }
            set { dpi = value; }
        }
        public int Bits
        {
            get { return bits; }
            set { bits = value; }
        }
        public decimal FileSize
        {
            get { return fileSize; }
            set { fileSize = value; }
        }

        public bool SaveToDisk(string path)
        {
            System.Xml.XmlWriter xmlWriter = null;

            try
            {
                xmlWriter = new System.Xml.XmlTextWriter(path, System.Text.Encoding.UTF8);

                XmlSerializer serData = new XmlSerializer(typeof(BitmapInfo));

                serData.Serialize(xmlWriter, this);
            }
            finally
            {
                if (xmlWriter != null)
                    xmlWriter.Close();
            }

            return true;
        }

        static public BitmapInfo LoadFromDisk(string path)
        {
            System.Xml.XmlReader xmlReader = null;

            BitmapInfo ret = null;

            try
            {
                xmlReader = new System.Xml.XmlTextReader(path);

                XmlSerializer serFile = new XmlSerializer(typeof(BitmapInfo));

                ret = (BitmapInfo)serFile.Deserialize(xmlReader);
            }
            finally
            {
                if (xmlReader != null)
                    xmlReader.Close();
            }

            return ret;
        }
    }
}
