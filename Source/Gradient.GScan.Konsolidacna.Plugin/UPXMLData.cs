using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace Gradient.GScan.Konsolidacna.Plugin
{
    public class UPXMLData
    {
        static private List<string> propertiesToExport = new List<string>()
        {
            "ExekutorMeno",
            "ExekutorSidlo",
            "ExekutorICO",
            "ExekutorICDPH",
            "SpisovaZnacka",
            "ExekutorUcet",
            "ExekutorBanka",
            "PovinnyText",
            "OpravnenyText",
            "ZnackaER",
            "Vydal",
            "DoruceneDna",
            "DovodZastaveniaString",
            "TrovyExekutoraSpolu",
            "TrovyExekutoraZaklad",
            "TrovyExekutoraDPH",
            "TrovyExekutoraVariabilnySymbol",
            "VymozeneOpravnenemuPohladavka",
            "VymozeneOpravnenemuTrovy",
            "VymozeneTrovyExekutoraOdmena",
            "VymozeneTrovyExekutoraNahradaHotovychVydavkov",
            "VymozeneTrovyExekutoraNahradaStratyCasu",
            "VymozeneTrovyExekutoraDPH",
            "MiestoVydania",
            "DatumVydania",
            "ExekutorTelefon",
            "ExekutorMail",
            "ExekutorPenaznePlnenie",
            "Vydane",
            "OpisSkutocnosti"
        };

        static private Dictionary<string, Tuple<int, int>> propertiesToExportMultiline = new Dictionary<string, Tuple<int, int>>
        {
            { "PovinnyText", new Tuple<int, int>(100, 3) },
            { "OpravnenyText", new Tuple<int, int>(100, 3) },
            { "DovodZastaveniaString", new Tuple<int, int>(110, 3) },
            { "OpisSkutocnosti", new Tuple<int, int>(150, 7) }
        };

        public string ExekutorMeno { get; set; }
        public string ExekutorSidlo { get; set; }
        public string ExekutorICO { get; set; }
        public string ExekutorICDPH { get; set; }
        public string SpisovaZnacka { get; set; }
        public string ExekutorUcet { get; set; }
        public string ExekutorBanka { get; set; }
        public List<string> PovinnyText { get; set; }
        public List<string> OpravnenyText { get; set; }
        public List<string> PovinnyMeno { get; set; }
        public List<string> PovinnyICO { get; set; }
        public List<string> PovinnyRC { get; set; }
        public List<DateTime?> PovinnyDatumNarodenia { get; set; }
        public string ZnackaER { get; set; }
        public string Vydal { get; set; }
        public DateTime? DoruceneDna { get; set; }
        public string DovodZastaveniaString { get; set; }
        public decimal TrovyExekutoraSpolu { get; set; }
        public decimal TrovyExekutoraZaklad { get; set; }
        public decimal TrovyExekutoraDPH { get; set; }
        public string TrovyExekutoraVariabilnySymbol { get; set; }
        public decimal VymozeneOpravnenemuPohladavka { get; set; }
        public decimal VymozeneOpravnenemuTrovy { get; set; }
        public decimal VymozeneTrovyExekutoraOdmena { get; set; }
        public decimal VymozeneTrovyExekutoraNahradaHotovychVydavkov { get; set; }
        public decimal VymozeneTrovyExekutoraNahradaStratyCasu { get; set; }
        public decimal VymozeneTrovyExekutoraDPH { get; set; }
        public string MiestoVydania { get; set; }
        public DateTime? DatumVydania { get; set; }
        public string ExekutorTelefon { get; set; }
        public string ExekutorMail { get; set; }
        public decimal ExekutorPenaznePlnenie { get; set; }
        public string Vydane { get; set; }
        public string OpisSkutocnosti { get; set; }

        public UPXMLData()
        {
            ExekutorMeno = string.Empty;
            ExekutorSidlo = string.Empty;
            ExekutorICO = string.Empty;
            ExekutorICDPH = string.Empty;
            ExekutorTelefon = string.Empty;
            ExekutorMail = string.Empty;
            SpisovaZnacka = string.Empty;
            ExekutorUcet = string.Empty;
            ExekutorBanka = string.Empty;
            ExekutorPenaznePlnenie = 0;
            PovinnyText = new List<string>();
            PovinnyMeno = new List<string>();
            PovinnyICO = new List<string>();
            PovinnyRC = new List<string>();
            OpravnenyText = new List<string>();
            PovinnyDatumNarodenia = new List<DateTime?>();
            ZnackaER = string.Empty;
            Vydal = string.Empty;
            DoruceneDna = null;
            DovodZastaveniaString = string.Empty;
            TrovyExekutoraSpolu = 0;
            TrovyExekutoraZaklad = 0;
            TrovyExekutoraDPH = 0;
            TrovyExekutoraVariabilnySymbol = string.Empty;
            VymozeneOpravnenemuPohladavka = 0;
            VymozeneOpravnenemuTrovy = 0;
            VymozeneTrovyExekutoraOdmena = 0;
            VymozeneTrovyExekutoraNahradaHotovychVydavkov = 0;
            VymozeneTrovyExekutoraNahradaStratyCasu = 0;
            VymozeneTrovyExekutoraDPH = 0;
            MiestoVydania = string.Empty;
            DatumVydania = null;
            Vydane = string.Empty;
            OpisSkutocnosti = string.Empty;
        }

        public List<KeyValuePair<string, string>> GetPropertiesTransformation()
        {
            List<KeyValuePair<string, string>> ret = new List<KeyValuePair<string, string>>();

            PropertyInfo[] props = typeof(UPXMLData).GetProperties();

            foreach (var prop in props)
            {
                if (!propertiesToExport.Contains(prop.Name))
                {
                    continue;
                }

                object propValue = prop.GetValue(this);
                string retVal = null;

                if (propValue is string)
                {
                    string val = propValue as string;
                    retVal = val;
                }
                if (propValue is DateTime?)
                {
                    DateTime? val = propValue as DateTime?;

                    if (val != null && val.HasValue)
                    {
                        retVal = val.Value.ToShortDateString();
                    }
                }
                if (propValue is List<string>)
                {
                    List<string> val = propValue as List<string>;

                    if (val != null)
                    {
                        StringBuilder retStr = new StringBuilder();

                        foreach (var item in val)
                        {
                            if (!string.IsNullOrEmpty(item))
                            {
                                retStr.AppendLine(item);
                            }
                        }

                        retVal = retStr.ToString();
                    }
                }
                if (propValue is decimal)
                {
                    decimal val = (decimal)propValue;

                    retVal = val.ToString("0.00");
                }

                if (retVal != null)
                {
                    if (propertiesToExportMultiline.ContainsKey(prop.Name))
                    {
                        int characterCount = propertiesToExportMultiline[prop.Name].Item1;
                        int linesCount = propertiesToExportMultiline[prop.Name].Item2;

                        string multilineString = GetMultilineString(retVal.Replace("\r", " ").Replace("\n", " ").Replace("\t", " "), characterCount);

                        ret.Add(new KeyValuePair<string, string>(string.Format("<{0}>|{1}", prop.Name, linesCount), multilineString));
                    }
                    else
                    {
                        ret.Add(new KeyValuePair<string, string>(string.Format("<{0}>", prop.Name), retVal.Trim()));
                    }
                }
            }

            return ret;
        }

        private string GetMultilineString(string inStr, int characterCount)
        {
            string[] words = inStr.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

            StringBuilder retVal = new StringBuilder();
            string line = string.Empty;

            foreach (var item in words)
            {
                if( !string.IsNullOrEmpty(line.Trim()) && line.Length + item.Length > characterCount)
                {
                    retVal.AppendLine(line.Trim());
                    line = item;
                }
                else
                {
                    line += " " + item;
                }
            }

            if(!string.IsNullOrEmpty(line.Trim()))
            {
                retVal.AppendLine(line.Trim());
            }

            return retVal.ToString().Trim();
        }
    }
}


//        ###ExekutorMeno### ---
//        ###ExekutorSidlo### ---
//        ###ExekutorICO### ---
//        ###ExekutorICDPH### ---
//        ###SpisovaZnacka### ---
//        ###ExekutorUcet### ---
//        ###ExekutorBanka### ---                
//        ###PovinnyText### ---
//        ###OpravnenyText### ---
//        ###ZnackaER### ---
//        ###Vydal### ---
//        ###DoruceneDna### ---
//        ###DovodZastaveniaString### ---
//        ###TrovyExekutoraSpolu### ---
//        ###TrovyExekutoraZaklad### ---
//        ###TrovyExekutoraDPH### ---
//        ###TrovyExekutoraVariabilnySymbol### ---
//        ###VymozeneOpravnenemuPohladavka### ---
//        ###VymozeneOpravnenemuTrovy### ---
//        ###VymozeneTrovyExekutoraOdmena### ---
//        ###VymozeneTrovyExekutoraNahradaHotovychVydavkov### ----
//        ###VymozeneTrovyExekutoraNahradaStratyCasu### ---
//        ###VymozeneTrovyExekutoraDPH### ---
//        ###MiestoVydania### ---
//        ###DatumVydania### --- 
//        ###ExekutorTelefon### ---
//        ###ExekutorMail### ---
//        ###ExekutorPenaznePlnenie###
//        ###Vydane### ---
//        ###OpisSkutocnosti### ---
