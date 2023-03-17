
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using System.Text;
using System.Threading.Tasks;

namespace Gradient.GScan.Konsolidacna.Plugin.DBLookups
{
    [DataContract]
    public enum SearchTypeAdvanceFind
    {
        [EnumMember]
        Exekutori = 0,
        [EnumMember]
        PovinnyPartnerNazov = 1,
        [EnumMember]
        PovinnyMenoPriezvisko = 2,
        [EnumMember]
        PovinnyMenoRodPriezvisko = 3,
        [EnumMember]
        ExekutorskyUrad = 4,
        [EnumMember]
        Sud = 5,
        [EnumMember]
        PovinnyIDByEx = 6,
        [EnumMember]
        ExekutorIDByEx = 7,
        [EnumMember]
        DanovyUrad = 8
    };

    [DataContract]
    public enum SearchTypeGetAll
    {
        [EnumMember]
        Exekutori = 0,
        [EnumMember]
        DocumentTypes = 1,
        /*[EnumMember]
        DocumentTypesExPrikaz = 2,*/
        [EnumMember]
        Sudy = 3,
        [EnumMember]
        ExekutorskeUrady = 4,
        [EnumMember]
        SubDocumentTypes = 5,
        [EnumMember]
        DocumentTypesMapping = 6,
        [EnumMember]
        SubDocumentTypesMapping = 7,
        [EnumMember]
        DovodZastavenia = 8,
        [EnumMember]
        DovodZastaveniaMapping = 9,
        [EnumMember]
        SpisovaZnackaDlznik = 10,
        [EnumMember]
        SpisovaZnackaExekutor = 11,
        [EnumMember]
        DanoveUrady = 12,
        [EnumMember]
        InvoiceDocTypes = 13,
        [EnumMember]
        DocumentTypesPostupcovia = 14,
        [EnumMember]
        SubDocumentTypesPostupcovia = 15,
    };
}
