using GScanInterfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Serialization;

namespace Gradient.GScan.Konsolidacna.Plugin
{
    public class XZEPItem : IItemLocation
    {
        List<XZEPAttachment> streams = new List<XZEPAttachment>();

        public string Id
        {
            get; set;
        }

        public string Key
        {
            get
            {
                return string.Format("{0}|{1}|{2}|{3}|{4}", this.Path, this.Id, this.Name, this.ParentId, this.StreamsCount);
            }
        }

        public string Name
        {
            get; set;
        }

        public string ParentId
        {
            get; set;
        }

        public string GovSubjectID
        {
            get; set;
        }

        public string Path
        {
            get; set;
        }

        public int StreamsCount
        {
            get
            {
                return streams.Count;
            }
        }

        [XmlIgnore]
        public List<XZEPAttachment> Streams
        {
            get { return streams; }
        }

        public string MainMessageFormId { get; set; }
        public string MainMessageFormName { get; set; }
        public string MainMessageFormSubject { get; set; }
        public string MainMessageFormText { get; set; }

        public bool XZEP { get; set; }
        public bool RefundacieMVSR { get; set; }
        public bool RefundacieVSZP { get; set; }
        public bool RefundacieSP { get; set; }

        public bool ObsahujeDolozkaPravoplatnosti { get; set; }

        public XZEPAttachment XmlAttachment { get; set; }

        /// <summary>
        /// Ak správa obsahuje validnú UBL 2.1 prílohu: "Invoice" alebo "CreditNote", inak prázdne.
        /// </summary>
        public string UblDocumentType { get; set; }

        /// <summary>
        /// Údaje z UBL faktúry / dobropisu (null, ak správa UBL neobsahuje). Plní sa aj pri getOnlyCountOfStreams.
        /// </summary>
        public UBLInvoiceData UblInvoice { get; set; }

        /// <summary>
        /// Id streamu (PDF vizualizácie) vytvoreného z UBL faktúry / dobropisu; prázdne, ak správa UBL neobsahuje.
        /// </summary>
        public string UblStreamId { get; set; }

        public XZEPItem()
        {
            Id = string.Empty;
            Name = string.Empty;
            ParentId = string.Empty;
            Path = string.Empty;
            GovSubjectID = string.Empty;

            MainMessageFormId = string.Empty;
            MainMessageFormSubject = string.Empty;
            MainMessageFormText = string.Empty;
            MainMessageFormName = string.Empty;

            XmlAttachment = null;
            UblDocumentType = string.Empty;
            UblStreamId = string.Empty;

            XZEP = true;
            RefundacieMVSR = false;
            RefundacieVSZP = false;
            RefundacieSP = false;
            ObsahujeDolozkaPravoplatnosti = false;
        }
    }
}
