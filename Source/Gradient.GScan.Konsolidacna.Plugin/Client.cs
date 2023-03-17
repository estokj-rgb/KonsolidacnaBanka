using System;
using System.Collections.Generic;
using System.Data.SqlTypes;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Gradient.GScan.Konsolidacna.Plugin
{
    public class Client
    {
        public string ID { get; set; }
        public string CisloUverovehoUctu { get; set; }
        public string ICO { get; set; }
        public string ObchodneMeno { get; set; }
        public string Ulica { get; set; }
        public string Psc { get; set; }
        public string Sidlo
        {
            get
            {
                return string.Format("{0}, {1} {2}",
                    string.IsNullOrEmpty(Ulica) ? string.Empty : Ulica.Trim(),
                    string.IsNullOrEmpty(Psc) ? string.Empty : Psc.Trim(),
                    string.IsNullOrEmpty(Mesto) ? string.Empty : Mesto.Trim());
            }
        }
        public string Mesto { get; set; }
        public string Pridelene { get; set; }
        public string Okres { get; set; }
        public string PocetPohl { get; set; }
        public string Miestnost { get; set; }
        public string Regal { get; set; }
        public string Pole { get; set; }
        public string Polica { get; set; }
        public string IDdlznika { get; set; }
        public string RCdlznika { get; set; }
        public DateTime? DatumNarodenia { get; set; }
        public string MenoPriezvisko { get; set; }

        public string Vlna { get; set; }
        public string PovodSK { get; set; }
        public string OKRUH { get; set; }
        public int OkruhHmID { get; set; }

        public Client()
        {
            ID = string.Empty;
            CisloUverovehoUctu = string.Empty;
            ICO = string.Empty;
            ObchodneMeno = string.Empty;
            Ulica = string.Empty;
            Mesto = string.Empty;
            Psc = string.Empty;
            Pridelene = string.Empty;
            Okres = string.Empty;
            PocetPohl = string.Empty;
            Miestnost = string.Empty;
            Regal = string.Empty;
            Pole = string.Empty;
            Polica = string.Empty;
            IDdlznika = string.Empty;
            RCdlznika = string.Empty;
            DatumNarodenia = null;
            MenoPriezvisko = string.Empty;

            Vlna = string.Empty;
            PovodSK = string.Empty;

            OkruhHmID = -1;
        }

        static public Client CreateClientFromDBTable(KeyValuePair<string, Dictionary<string, string>> table)
        {
            Client client = new Plugin.Client()
            {
                ID = table.Key,
                CisloUverovehoUctu = table.Value["CisloUverovehoUctu"].Trim(),
                DatumNarodenia = string.IsNullOrEmpty(table.Value["DatumNarodenia"]) ? null : (DateTime?)DateTime.ParseExact(table.Value["DatumNarodenia"], "s", CultureInfo.InvariantCulture),
                ICO = table.Value["ICO"].Trim(),
                IDdlznika = table.Value["IDdlznika"].Trim(),
                MenoPriezvisko = table.Value["MenoPriezvisko"].Trim(),
                Miestnost = table.Value["Miestnost"].Trim(),
                ObchodneMeno = table.Value["ObchodneMeno"].Trim(),
                Okres = table.Value["Okres"].Trim(),
                PocetPohl = table.Value["PocetPohl"].Trim(),
                Pole = table.Value["Pole"].Trim(),
                Polica = table.Value["Polica"].Trim(),
                Pridelene = table.Value["Pridelene"].Trim(),
                RCdlznika = table.Value["RCdlznika"].Trim(),
                Regal = table.Value["Regal"].Trim(),
                Ulica = table.Value["Ulica"].Trim(),
                Psc = table.Value["Psc"].Trim(),
                Mesto = table.Value["Mesto"].Trim(),
                Vlna = table.Value["Vlna"].Trim(),
                PovodSK = table.Value["PovodSK"].Trim(),
                OKRUH = table.Value["OKRUH"].Trim()                
            };

            int tempInt = -1;

            if( !int.TryParse(table.Value["OkruhHmID"], out tempInt) )
            {
                tempInt = -1;
            }

            client.OkruhHmID = tempInt;

            return client;
        }

        public override string ToString()
        {
            return string.Format("{0}, {1} ({2}{3}{4})", ObchodneMeno, MenoPriezvisko, CisloUverovehoUctu, !string.IsNullOrEmpty(ICO)? ", Ičo: " + ICO :String.Empty, !string.IsNullOrEmpty(RCdlznika)?", RČ: " + RCdlznika:String.Empty).Trim(new char[] { ' ', ',' });
        }
    }
}
