using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Input;
using System.Windows.Threading;
using GScanEnterprise.ViewModelSupport;
using GScanEnterprise.ViewModelSupport.Interfaces;
using System.Windows;
using Indexer.GScanExtension;
using GScanInterfaces;
using Indexer.GScanExtension.ViewModel;
using System.Security;
using Gradient.GScan.Konsolidacna.Plugin.Controls;

namespace Gradient.GScan.Konsolidacna.Plugin.ViewModel
{
    public class ConfigurationExekucieViewModel : ViewModelBase
    {
        RelayCommand okButton = null;
        RelayCommand actionButton = null;

        BatchObjectData batchConfiguration = null;
        MainProperties mainProperties = null;
        List<IBatchExport> previousPlugins = null;
        Gradient.Invoice.Validation.Plugin.BatchPlugin invoiceBatchPlugin = null;

        public string InvoicePluginConfigurationString { get; set; }
        public string OleDBConnectionString { get; set; }
        public bool OleDBConnectionStringValidated { get; set; }

        public string ZnizenaDanString { get; set; }
        public string ZvysenaDanString { get; set; }

        public string IdUznesenieString { get; set; }
        public string IdUpovedomenieString { get; set; }
        public string IdDolozkaString { get; set; }

        public string IdUpovedomenieOZastaveniStarejExekucieString { get; set; }

        public string LogonNameString { get; set; }

        string passwordString = string.Empty;

        public string PasswordString { get { return passwordString; } set { passwordString = value; } }
        public string DomainString { get; set; }
        public string UrlString { get; set; }

        public bool IgnoreCredetialsBool { get; set; }

        public string UserCode { get; set; }
        public string UserIDSource { get; set; }
        public string ExternAppCode { get; set; }

        public string PracoviskoIDInvoiceString { get; set; }
        public string PracovnikIDInvoiceString { get; set; }
        public string PracoviskoIDPodatelnaString { get; set; }
        public string PracovnikIDPodatelnaString { get; set; }

        public string ICOSocialnaPoistovna { get; set; }
        public string AdresaSocialnaPoistovna { get; set; }

        public string VybraniPostupcovia { get; set; }        

        public string PracoviskoIDPodatelnaCheckboxString { get; set; }
        public string PracovnikIDPodatelnaCheckboxString { get; set; }

        public string IdDocsZamestnavatelString { get; set; }


        //public string IdSpravaString { get; set; }
        public string IDPovinnyExekutorString { get; set; }

        public string InvoiceSubDocTypeIDString { get; set; }
        public string RefundaciaSubDocTypeIDString { get; set; }

        public string RefundaciaSubDocTypeSPIDString { get; set; }

        public string RefundaciaAttSubDocTypeIDString { get; set; }

        public string RefundaciaAttSubDocTypeSPIDString { get; set; }        

        public string RefundaciaIDOdosielatelaString {get; set;}

        public string RefundaciaIDOdosielatelaSPString { get; set; }

        public ConfigurationDataExekucie ConfigurationData
        {
            get
            {
                int idUznesenia = 2;

                if (!int.TryParse(IdUznesenieString, out idUznesenia))
                {
                    idUznesenia = 2;
                }

                int idUpovedomenie = 3;

                if (!int.TryParse(IdUpovedomenieString, out idUpovedomenie))
                {
                    idUpovedomenie = 3;
                }

                int idDolozka = 4;

                if (!int.TryParse(IdDolozkaString, out idDolozka))
                {
                    idDolozka = 4;
                }

                int idUpovedomenieOZastaveniStarejExekucieString = 47;

                if (!int.TryParse(IdUpovedomenieOZastaveniStarejExekucieString, out idUpovedomenieOZastaveniStarejExekucieString))
                {
                    idUpovedomenieOZastaveniStarejExekucieString = 47;
                }

                int pracoviskoIDInvoiceString = 634;

                if (!int.TryParse(PracoviskoIDInvoiceString, out pracoviskoIDInvoiceString))
                {
                    pracoviskoIDInvoiceString = 634;
                }

                int pracovnikIDInvoiceString = 783;

                if (!int.TryParse(PracovnikIDInvoiceString, out pracovnikIDInvoiceString))
                {
                    pracovnikIDInvoiceString = 783;
                }

                int pracoviskoIDPodatelnaString = 931;

                if (!int.TryParse(PracoviskoIDPodatelnaString, out pracoviskoIDPodatelnaString))
                {
                    pracoviskoIDPodatelnaString = 931;
                }

                int pracovnikIDPodatelnaString = 654;

                if (!int.TryParse(PracovnikIDPodatelnaString, out pracovnikIDPodatelnaString))
                {
                    pracovnikIDPodatelnaString = 654;
                }


                int pracoviskoIDPodatelnaCheckboxString = 635;

                if (!int.TryParse(PracoviskoIDPodatelnaCheckboxString, out pracoviskoIDPodatelnaCheckboxString))
                {
                    pracoviskoIDPodatelnaCheckboxString = 635;
                }

                int pracovnikIDPodatelnaCheckboxString = 0;

                if (!int.TryParse(PracovnikIDPodatelnaCheckboxString, out pracovnikIDPodatelnaCheckboxString))
                {
                    pracovnikIDPodatelnaCheckboxString = 0;
                }




                int invoiceSubDocTypeIDString = 75;

                if (!int.TryParse(InvoiceSubDocTypeIDString, out invoiceSubDocTypeIDString))
                {
                    invoiceSubDocTypeIDString = 75;
                }

                int refundaciaSubDocTypeIDString = 95;

                if (!int.TryParse(RefundaciaSubDocTypeIDString, out refundaciaSubDocTypeIDString))
                {
                    refundaciaSubDocTypeIDString = 95;
                }

                int refundaciaSubDocTypeSPIDString = 97;

                if (!int.TryParse(RefundaciaSubDocTypeSPIDString, out refundaciaSubDocTypeSPIDString))
                {
                    refundaciaSubDocTypeSPIDString = 97;
                }

                int refundaciaAttSubDocTypeIDString = 96;

                if (!int.TryParse(RefundaciaAttSubDocTypeIDString, out refundaciaAttSubDocTypeIDString))
                {
                    refundaciaAttSubDocTypeIDString = 96;
                }

                int refundaciaAttSubDocTypeSPIDString = 98;

                if (!int.TryParse(RefundaciaAttSubDocTypeSPIDString, out refundaciaAttSubDocTypeSPIDString))
                {
                    refundaciaAttSubDocTypeSPIDString = 98;
                }                

                int refundaciaIDOdosielatelaString = 1002134;

                if (!int.TryParse(RefundaciaIDOdosielatelaString, out refundaciaIDOdosielatelaString))
                {
                    refundaciaIDOdosielatelaString = 1002134;
                }

                int refundaciaIDOdosielatelaSPString = 1181452;

                if (!int.TryParse(RefundaciaIDOdosielatelaSPString, out refundaciaIDOdosielatelaSPString))
                {
                    refundaciaIDOdosielatelaSPString = 1181452;
                }


                List<int> idDocTypesToKeepZamestnavatel = new List<int>();

                try
                {
                    string[] parts = IdDocsZamestnavatelString.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries);

                    foreach (var p in parts)
                    {
                        int tempID = 0;

                        if (int.TryParse(p.Trim(), out tempID))
                        {
                            if (!idDocTypesToKeepZamestnavatel.Contains(tempID))
                            {
                                idDocTypesToKeepZamestnavatel.Add(tempID);
                            }
                        }
                    }
                }
                catch
                {
                    idDocTypesToKeepZamestnavatel = new List<int>()
                    {
                        1,2,3,4,5,6,7,8,44
                    };
                }


                List<int> idPovinnyExekutorString = new List<int>();

                try
                {
                    string[] parts = IDPovinnyExekutorString.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries);

                    foreach (var p in parts)
                    {
                        int tempID = 0;

                        if (int.TryParse(p.Trim(), out tempID))
                        {
                            if (!idPovinnyExekutorString.Contains(tempID))
                            {
                                idPovinnyExekutorString.Add(tempID);
                            }
                        }
                    }
                }
                catch
                {
                    idPovinnyExekutorString = new List<int>()
                    {
                        1,2,3,4,5,6,7,8,41,42,44,47,49,50,69
                    };
                }

                //int idSprava = 51;

                //if (!int.TryParse(IdSpravaString, out idSprava))
                //{
                //    idSprava = 51;
                //}

                return new ConfigurationDataExekucie()
                {
                    LookupDBServerAndPortName = OleDBConnectionString,
                    InvoicePluginConfigurationString = InvoicePluginConfigurationString,
                    LookupDBServerAndPortNameValidated = OleDBConnectionStringValidated,
                    ZnizenaDanString = ZnizenaDanString,
                    ZvysenaDanString = ZvysenaDanString,
                    IdUznesenie = idUznesenia,
                    IdUpovedomenie = idUpovedomenie,
                    PracoviskoIDInvoice = pracoviskoIDInvoiceString,
                    PracovnikIDInvoice = pracovnikIDInvoiceString,
                    PracoviskoIDPodatelna = pracoviskoIDPodatelnaString,
                    PracovnikIDPodatelna = pracovnikIDPodatelnaString,
                    PracoviskoIDPodatelnaCheckbox = pracoviskoIDPodatelnaCheckboxString,
                    PracovnikIDPodatelnaCheckbox = pracovnikIDPodatelnaCheckboxString,
                    IdDolozka = idDolozka,
                    IdUpovedomenieOZastaveniStarejExekucie = idUpovedomenieOZastaveniStarejExekucieString,
                    Domain = DomainString,
                    IgnoreCredetials = IgnoreCredetialsBool,
                    LogonName = LogonNameString,
                    Password = PasswordString, //PasswordBoxBindingBehavior.SecureStringToString(PasswordString),
                    Url = UrlString,
                    UserCode = UserCode,
                    UserIDSource = UserIDSource,
                    ExternAppCode = ExternAppCode,
                    //IDSprava = idSprava,
                    IDDocTypesToKeepZamestnavatel = idDocTypesToKeepZamestnavatel,
                    IDPovinnyExekutor = idPovinnyExekutorString,
                    ICOSocialnaPoistovna = ICOSocialnaPoistovna,
                    AdresaSocialnaPoistovna = AdresaSocialnaPoistovna,
                    VybraniPostupcovia = VybraniPostupcovia,
                    InvoiceSubDocTypeID = invoiceSubDocTypeIDString,
                    RefundaciaSubDocTypeID = refundaciaSubDocTypeIDString,
                    RefundaciaSubDocTypeSPID = refundaciaSubDocTypeSPIDString,
                    RefundaciaAttSubDocTypeID = refundaciaAttSubDocTypeIDString,
                    RefundaciaAttSubDocTypeSPID = refundaciaAttSubDocTypeSPIDString,
                    RefundaciaIDOdosielatela = refundaciaIDOdosielatelaString,
                    RefundaciaIDOdosielatelaSP = refundaciaIDOdosielatelaSPString
                };
            }
            set
            {
                OleDBConnectionString = value.LookupDBServerAndPortName;
                InvoicePluginConfigurationString = value.InvoicePluginConfigurationString;
                OleDBConnectionStringValidated = value.LookupDBServerAndPortNameValidated;
                ZnizenaDanString = value.ZnizenaDanString;
                ZvysenaDanString = value.ZvysenaDanString;

                DomainString = value.Domain;
                IgnoreCredetialsBool = value.IgnoreCredetials;
                LogonNameString = value.LogonName;
                PasswordString = !string.IsNullOrEmpty(value.Password) ? value.Password : string.Empty/* PasswordBoxBindingBehavior.StringToSecureString(value.Password) : new SecureString()*/;
                UrlString = value.Url;

                UserCode = value.UserCode;
                UserIDSource = value.UserIDSource;
                ExternAppCode = value.ExternAppCode;

                IdUznesenieString = value.IdUznesenie.ToString();
                IdUpovedomenieString = value.IdUpovedomenie.ToString();
                IdDolozkaString = value.IdDolozka.ToString();
                IdUpovedomenieOZastaveniStarejExekucieString = value.IdUpovedomenieOZastaveniStarejExekucie.ToString();

                PracoviskoIDInvoiceString = value.PracoviskoIDInvoice.ToString();
                PracovnikIDInvoiceString = value.PracovnikIDInvoice.ToString();
                PracoviskoIDPodatelnaString = value.PracoviskoIDPodatelna.ToString();
                PracovnikIDPodatelnaString = value.PracovnikIDPodatelna.ToString();

                InvoiceSubDocTypeIDString = value.InvoiceSubDocTypeID.ToString();
                RefundaciaSubDocTypeIDString = value.RefundaciaSubDocTypeID.ToString();

                RefundaciaSubDocTypeSPIDString = value.RefundaciaSubDocTypeSPID.ToString();

                RefundaciaAttSubDocTypeIDString = value.RefundaciaAttSubDocTypeID.ToString();

                RefundaciaAttSubDocTypeSPIDString = value.RefundaciaAttSubDocTypeSPID.ToString();

                RefundaciaIDOdosielatelaString = value.RefundaciaIDOdosielatela.ToString();
                RefundaciaIDOdosielatelaSPString = value.RefundaciaIDOdosielatelaSP.ToString();

                PracoviskoIDPodatelnaCheckboxString = value.PracoviskoIDPodatelnaCheckbox.ToString();
                PracovnikIDPodatelnaCheckboxString = value.PracovnikIDPodatelnaCheckbox.ToString();

                ICOSocialnaPoistovna = value.ICOSocialnaPoistovna;
                AdresaSocialnaPoistovna = value.AdresaSocialnaPoistovna;

                VybraniPostupcovia = value.VybraniPostupcovia;

                IdDocsZamestnavatelString = string.Empty;

                foreach (var item in value.IDDocTypesToKeepZamestnavatel)
                {
                    IdDocsZamestnavatelString += item + ", ";
                }

                IdDocsZamestnavatelString = IdDocsZamestnavatelString.Trim().TrimEnd(',');

                if (string.IsNullOrEmpty(IdDocsZamestnavatelString))
                {
                    IdDocsZamestnavatelString = "1, 2, 3, 4, 5, 6, 7, 8, 44";
                }

                IDPovinnyExekutorString = string.Empty;
                
                foreach (var item in value.IDPovinnyExekutor)
                {
                    IDPovinnyExekutorString += item + ", ";
                }

                IDPovinnyExekutorString = IDPovinnyExekutorString.Trim().TrimEnd(',');

                if (string.IsNullOrEmpty(IDPovinnyExekutorString))
                {
                    IDPovinnyExekutorString = "1, 2, 3, 4, 5, 6, 7, 8, 41, 42, 44, 47, 49, 50, 69";
                }

                //IdSpravaString = value.IDSprava.ToString();


                if (string.IsNullOrEmpty(OleDBConnectionString) && batchConfiguration != null)
                {
                    if (batchConfiguration.Profiles != null && batchConfiguration.Profiles.Count > 0)
                    {
                        foreach (var profile in batchConfiguration.Profiles)
                        {
                            TextBoxItemViewModel oledbItem = profile["OLE_DB_ConnectionString", null] as TextBoxItemViewModel;

                            if (oledbItem != null && !string.IsNullOrEmpty(oledbItem.DefaultValuePattern))
                            {
                                OleDBConnectionString = oledbItem.DefaultValuePattern;
                                break;
                            }
                        }
                    }
                }

                OnPropertyChanged("OleDBConnectionString");
                OnPropertyChanged("ZnizenaDanString");
                OnPropertyChanged("ZvysenaDanString");

                OnPropertyChanged("DomainString");
                OnPropertyChanged("IgnoreCredetialsBool");
                OnPropertyChanged("LogonNameString");
                OnPropertyChanged("PasswordString");
                OnPropertyChanged("UrlString");

                OnPropertyChanged("UserCode");
                OnPropertyChanged("UserIDSource");
                OnPropertyChanged("ExternAppCode");
                OnPropertyChanged("IdUznesenieString");
                OnPropertyChanged("IdUpovedomenieString");
                OnPropertyChanged("IdDolozkaString");
                OnPropertyChanged("IdUpovedomenieOZastaveniStarejExekucieString");

                OnPropertyChanged("PracoviskoIDInvoiceString");
                OnPropertyChanged("PracovnikIDInvoiceString");
                OnPropertyChanged("PracoviskoIDPodatelnaString");
                OnPropertyChanged("PracovnikIDPodatelnaString");

                OnPropertyChanged("PracoviskoIDPodatelnaCheckboxString");
                OnPropertyChanged("PracovnikIDPodatelnaCheckboxString");

                //OnPropertyChanged("IdSpravaString");
                OnPropertyChanged("IdDocsZamestnavatelString");
                OnPropertyChanged("IDPovinnyExekutorString");

                OnPropertyChanged("ICOSocialnaPoistovna");
                OnPropertyChanged("AdresaSocialnaPoistovna");

                OnPropertyChanged("VybraniPostupcovia");                

                OnPropertyChanged("InvoiceSubDocTypeIDString");
                OnPropertyChanged("RefundaciaSubDocTypeIDString");
                OnPropertyChanged("RefundaciaSubDocTypeSPIDString");
                OnPropertyChanged("RefundaciaAttSubDocTypeIDString");
                OnPropertyChanged("RefundaciaAttSubDocTypeSPIDString");
                OnPropertyChanged("RefundaciaIDOdosielatelaString");
                OnPropertyChanged("RefundaciaIDOdosielatelaSPString");
            }
        }

        public FlowDirection MainFlowDirection
        {
            get
            {
                return GScanEnterprise.Assets.Globals.FlowDirection;
            }
        }



        public ICommand OkButton
        {
            get
            {
                if (okButton == null)
                {
                    okButton = new RelayCommand(
                        param => this.PressButtonOK(),
                        param => this.CanPressButtonOk
                        );
                }
                return okButton;
            }
        }

        private void PressButtonOK()
        {
        }

        public bool CanPressButtonAlways
        {
            get
            {
                return true;
            }
        }

        public bool CanPressButtonOk
        {
            get
            {
                return true;
            }
        }

        internal bool ValidateDialogData()
        {
            if (!OleDBConnectionStringValidated)
            {
                GScanEnterprise.Assets.Dialogs.MyMessageBox.Show("DB connection was not validated!", GScanEnterprise.Assets.Strings.MainWindow.MainTitle, true);
                return false;
            }

            if (string.IsNullOrEmpty(InvoicePluginConfigurationString))
            {
                GScanEnterprise.Assets.Dialogs.MyMessageBox.Show("Invoice plugin was not configured!", GScanEnterprise.Assets.Strings.MainWindow.MainTitle, true);
                return false;
            }

            int idUznesenia = -1;

            if (string.IsNullOrEmpty(IdUznesenieString) || !int.TryParse(IdUznesenieString, out idUznesenia))
            {
                GScanEnterprise.Assets.Dialogs.MyMessageBox.Show("Hodnota v poli 'ID typu dokumentu Uznesenie' nie je zadefinovaná alebo nie je číselná!", GScanEnterprise.Assets.Strings.MainWindow.MainTitle, true);
                return false;
            }

            int idUpovedomenie = -1;

            if (string.IsNullOrEmpty(IdUpovedomenieString) || !int.TryParse(IdUpovedomenieString, out idUpovedomenie))
            {
                GScanEnterprise.Assets.Dialogs.MyMessageBox.Show("Hodnota v poli 'ID typu dokumentu Upovedomenie' nie je zadefinovaná alebo nie je číselná!", GScanEnterprise.Assets.Strings.MainWindow.MainTitle, true);
                return false;
            }

            int idDolozka = -1;

            if (string.IsNullOrEmpty(IdDolozkaString) || !int.TryParse(IdDolozkaString, out idDolozka))
            {
                GScanEnterprise.Assets.Dialogs.MyMessageBox.Show("Hodnota v poli 'ID typu dokumentu Doložka' nie je zadefinovaná alebo nie je číselná!", GScanEnterprise.Assets.Strings.MainWindow.MainTitle, true);
                return false;
            }

            int idUpovedomenieOZastaveniStarejExekucie = -1;

            if (string.IsNullOrEmpty(IdUpovedomenieOZastaveniStarejExekucieString) || !int.TryParse(IdUpovedomenieOZastaveniStarejExekucieString, out idUpovedomenieOZastaveniStarejExekucie))
            {
                GScanEnterprise.Assets.Dialogs.MyMessageBox.Show("Hodnota v poli 'ID typu subdokumentu Upovedomenie o zastavení starej exekúcie' nie je zadefinovaná alebo nie je číselná!", GScanEnterprise.Assets.Strings.MainWindow.MainTitle, true);
                return false;
            }

            int pracoviskoIDInvoiceString = -1;
            if (string.IsNullOrEmpty(PracoviskoIDInvoiceString) || !int.TryParse(PracoviskoIDInvoiceString, out pracoviskoIDInvoiceString) || pracoviskoIDInvoiceString <= 0)
            {
                GScanEnterprise.Assets.Dialogs.MyMessageBox.Show("Hodnota v poli 'Pracovisko ID - faktúry' je nesprávna!", GScanEnterprise.Assets.Strings.MainWindow.MainTitle, true);
                return false;
            }
            int pracovnikIDInvoiceString = -1;
            if (string.IsNullOrEmpty(PracovnikIDInvoiceString) || !int.TryParse(PracovnikIDInvoiceString, out pracovnikIDInvoiceString) || pracovnikIDInvoiceString < 0)
            {
                GScanEnterprise.Assets.Dialogs.MyMessageBox.Show("Hodnota v poli 'Pracovník ID - faktúry' je nesprávna!", GScanEnterprise.Assets.Strings.MainWindow.MainTitle, true);
                return false;
            }

            int pracoviskoIDPodatelnaString = -1;

            if (string.IsNullOrEmpty(PracoviskoIDPodatelnaString) || !int.TryParse(PracoviskoIDPodatelnaString, out pracoviskoIDPodatelnaString) || pracoviskoIDPodatelnaString <= 0)
            {
                GScanEnterprise.Assets.Dialogs.MyMessageBox.Show("Hodnota v poli 'Pracovisko ID - podateľna/výpravovňa' je nesprávna!", GScanEnterprise.Assets.Strings.MainWindow.MainTitle, true);
                return false;
            }
            int pracovnikIDPodatelnaString = -1;

            if (string.IsNullOrEmpty(PracovnikIDPodatelnaString) || !int.TryParse(PracovnikIDPodatelnaString, out pracovnikIDPodatelnaString) || pracovnikIDPodatelnaString < 0)
            {
                GScanEnterprise.Assets.Dialogs.MyMessageBox.Show("Hodnota v poli 'Pracovník ID - podateľna/výpravovňa!", GScanEnterprise.Assets.Strings.MainWindow.MainTitle, true);
                return false;
            }

            int pracoviskoIDPodatelnaCheckBoxString = -1;

            if (string.IsNullOrEmpty(PracoviskoIDPodatelnaCheckboxString) || !int.TryParse(PracoviskoIDPodatelnaCheckboxString, out pracoviskoIDPodatelnaCheckBoxString) || pracoviskoIDPodatelnaCheckBoxString <= 0)
            {
                GScanEnterprise.Assets.Dialogs.MyMessageBox.Show("Hodnota v poli 'Pracovisko ID - podateľna/výpravovňa (after CheckBox)' je nesprávna!", GScanEnterprise.Assets.Strings.MainWindow.MainTitle, true);
                return false;
            }
            int pracovnikIDPodatelnaCheckboxString = -1;

            if (string.IsNullOrEmpty(PracovnikIDPodatelnaCheckboxString) || !int.TryParse(PracovnikIDPodatelnaString, out pracovnikIDPodatelnaCheckboxString) || pracovnikIDPodatelnaCheckboxString <= 0)
            {
                GScanEnterprise.Assets.Dialogs.MyMessageBox.Show("Hodnota v poli 'Pracovník ID - podateľna/výpravovňa  (after CheckBox)' je nesprávna!", GScanEnterprise.Assets.Strings.MainWindow.MainTitle, true);
                return false;
            }


            int invoiceSubDocTypeIDString = -1;
            if (string.IsNullOrEmpty(InvoiceSubDocTypeIDString) || !int.TryParse(InvoiceSubDocTypeIDString, out invoiceSubDocTypeIDString) || invoiceSubDocTypeIDString <= 0)
            {
                GScanEnterprise.Assets.Dialogs.MyMessageBox.Show("Hodnota v poli 'ID typu dokumnetu - fakúra' je nesprávna!", GScanEnterprise.Assets.Strings.MainWindow.MainTitle, true);
                return false;
            }

            int refundaciaSubDocTypeIDString = -1;
            if (string.IsNullOrEmpty(RefundaciaSubDocTypeIDString) || !int.TryParse(RefundaciaSubDocTypeIDString, out refundaciaSubDocTypeIDString) || refundaciaSubDocTypeIDString <= 0)
            {
                GScanEnterprise.Assets.Dialogs.MyMessageBox.Show("Hodnota v poli 'ID typu dokumnetu - refundácia MVSR' je nesprávna!", GScanEnterprise.Assets.Strings.MainWindow.MainTitle, true);
                return false;
            }

            int refundaciaSubDocTypeSPIDString = -1;
            if (string.IsNullOrEmpty(RefundaciaSubDocTypeSPIDString) || !int.TryParse(RefundaciaSubDocTypeSPIDString, out refundaciaSubDocTypeSPIDString) || refundaciaSubDocTypeSPIDString <= 0)
            {
                GScanEnterprise.Assets.Dialogs.MyMessageBox.Show("Hodnota v poli 'ID typu dokumnetu - refundácia SP' je nesprávna!", GScanEnterprise.Assets.Strings.MainWindow.MainTitle, true);
                return false;
            }

            int refundaciaAttSubDocTypeIDString = -1;
            if (string.IsNullOrEmpty(RefundaciaAttSubDocTypeIDString) || !int.TryParse(RefundaciaAttSubDocTypeIDString, out refundaciaAttSubDocTypeIDString) || refundaciaAttSubDocTypeIDString <= 0)
            {
                GScanEnterprise.Assets.Dialogs.MyMessageBox.Show("Hodnota v poli 'ID typu dokumnetu - príloha refundácie MVSR' je nesprávna!", GScanEnterprise.Assets.Strings.MainWindow.MainTitle, true);
                return false;
            }

            int refundaciaAttSubDocTypeSPIDString = -1;
            if (string.IsNullOrEmpty(RefundaciaAttSubDocTypeSPIDString) || !int.TryParse(RefundaciaAttSubDocTypeSPIDString, out refundaciaAttSubDocTypeSPIDString) || refundaciaAttSubDocTypeSPIDString <= 0)
            {
                GScanEnterprise.Assets.Dialogs.MyMessageBox.Show("Hodnota v poli 'ID typu dokumnetu - príloha refundácie SP' je nesprávna!", GScanEnterprise.Assets.Strings.MainWindow.MainTitle, true);
                return false;
            }

            int refundaciaIDOdosielatelaString = -1;
            if (string.IsNullOrEmpty(RefundaciaIDOdosielatelaString) || !int.TryParse(RefundaciaIDOdosielatelaString, out refundaciaIDOdosielatelaString) || refundaciaIDOdosielatelaString <= 0)
            {
                GScanEnterprise.Assets.Dialogs.MyMessageBox.Show("Hodnota v poli 'MIS ID MVSR' je nesprávna!", GScanEnterprise.Assets.Strings.MainWindow.MainTitle, true);
                return false;
            }

            int refundaciaIDOdosielatelaSPString = -1;
            if (string.IsNullOrEmpty(RefundaciaIDOdosielatelaSPString) || !int.TryParse(RefundaciaIDOdosielatelaSPString, out refundaciaIDOdosielatelaSPString) || refundaciaIDOdosielatelaSPString <= 0)
            {
                GScanEnterprise.Assets.Dialogs.MyMessageBox.Show("Hodnota v poli 'MIS ID SP' je nesprávna!", GScanEnterprise.Assets.Strings.MainWindow.MainTitle, true);
                return false;
            }

            //int idSprava = -1;

            //if (string.IsNullOrEmpty(IdSpravaString) || !int.TryParse(IdSpravaString, out idSprava))
            //{
            //    GScanEnterprise.Assets.Dialogs.MyMessageBox.Show("Hodnota v poli 'ID Typu dokumentu Sprava o stave k. konania' nie je zadefinovaná alebo nie je číselná!", GScanEnterprise.Assets.Strings.MainWindow.MainTitle, true);
            //    return false;
            //}

            List<int> idDocTypesToKeepZamestnavatel = new List<int>();

            try
            {
                string[] parts = IdDocsZamestnavatelString.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries);

                foreach (var p in parts)
                {
                    int tempID = 0;

                    if (int.TryParse(p.Trim(), out tempID))
                    {
                        if (!idDocTypesToKeepZamestnavatel.Contains(tempID))
                        {
                            idDocTypesToKeepZamestnavatel.Add(tempID);
                        }
                    }
                    else
                    {
                        GScanEnterprise.Assets.Dialogs.MyMessageBox.Show("Hodnota v poli: " + p + " 'ID typov dokumentov pre zachovanie zamestnávateľa' nie je zadefinovaná alebo nie je číselná - hodnoty musia byť oddelené čiarkou!", GScanEnterprise.Assets.Strings.MainWindow.MainTitle, true);
                        return false;
                    }
                }
            }
            catch
            {
                GScanEnterprise.Assets.Dialogs.MyMessageBox.Show("Hodnota v poli 'ID typov dokumentov pre zachovanie zamestnávateľa' nie je zadefinovaná alebo nie je číselná - hodnoty musia byť oddelené čiarkou!", GScanEnterprise.Assets.Strings.MainWindow.MainTitle, true);
                return false;
            }

            List<int> idPovinnyExekutor = new List<int>();

            try
            {
                string[] parts = IDPovinnyExekutorString.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries);

                foreach (var p in parts)
                {
                    int tempID = 0;

                    if (int.TryParse(p.Trim(), out tempID))
                    {
                        if (!idPovinnyExekutor.Contains(tempID))
                        {
                            idPovinnyExekutor.Add(tempID);
                        }
                    }
                    else
                    {
                        GScanEnterprise.Assets.Dialogs.MyMessageBox.Show("Hodnota v poli: " + p + " 'Povinný exekútor pre typy dokumentov' nie je zadefinovaná alebo nie je číselná - hodnoty musia byť oddelené čiarkou!", GScanEnterprise.Assets.Strings.MainWindow.MainTitle, true);
                        return false;
                    }
                }
            }
            catch
            {
                GScanEnterprise.Assets.Dialogs.MyMessageBox.Show("Hodnota v poli 'Povinný exekútor pre typy dokumentov' nie je zadefinovaná alebo nie je číselná - hodnoty musia byť oddelené čiarkou!", GScanEnterprise.Assets.Strings.MainWindow.MainTitle, true);
                return false;
            }

            ConfigurationDataExekucie data = new ConfigurationDataExekucie()
            {
                ZnizenaDanString = ZnizenaDanString,
                ZvysenaDanString = ZvysenaDanString
            };

            try
            {
                if (data.GetZnizenaDan(null) <= 0)
                {
                    GScanEnterprise.Assets.Dialogs.MyMessageBox.Show("Znížená daň, musí obsahovať hodnotu vyššiu ako 0!", GScanEnterprise.Assets.Strings.MainWindow.MainTitle, true);
                    return false;
                }
            }
            catch (Exception ex)
            {
                GScanEnterprise.Assets.Dialogs.MyMessageBox.Show("Znížená daň obsahuje neplatnú hodnotu: " + ex.Message, GScanEnterprise.Assets.Strings.MainWindow.MainTitle, true);
                return false;
            }

            try
            {
                if (data.GetZvysenaDan(null) <= 0)
                {
                    GScanEnterprise.Assets.Dialogs.MyMessageBox.Show("Zvýšená daň, musí obsahovať hodnotu vyššiu ako 0!", GScanEnterprise.Assets.Strings.MainWindow.MainTitle, true);
                    return false;
                }
            }
            catch (Exception ex)
            {
                GScanEnterprise.Assets.Dialogs.MyMessageBox.Show("Zvýšená daň obsahuje neplatnú hodnotu: " + ex.Message, GScanEnterprise.Assets.Strings.MainWindow.MainTitle, true);
                return false;
            }

            return true;
        }

        public ConfigurationExekucieViewModel(BatchObjectData batchConfiguration, MainProperties mainProperties, List<IBatchExport> previousPlugins, Gradient.Invoice.Validation.Plugin.BatchPlugin invoiceBatchPlugin)
        {
            this.batchConfiguration = batchConfiguration;
            this.mainProperties = mainProperties;
            this.previousPlugins = previousPlugins;
            this.invoiceBatchPlugin = invoiceBatchPlugin;
        }

        public ICommand ActionButton
        {
            get
            {
                if (actionButton == null)
                {
                    actionButton = new RelayCommand(
                        param => this.PressActionButton(param),
                        param => this.CanPressButtonAlways
                        );
                }
                return actionButton;
            }
        }

        private void PressActionButton(object parameter)
        {
            string commandType = parameter != null ? parameter.ToString() : string.Empty;

            if (commandType == "TestOleDBConnection")
            {
                OleDBConnectionStringValidated = false;

                try
                {
                    BatchPlugin.TestConnection(OleDBConnectionString);

                    OleDBConnectionStringValidated = true;

                    GScanEnterprise.Assets.Dialogs.MyMessageBox.Show("Connection has been verified!", GScanEnterprise.Assets.Strings.MainWindow.MainTitle, true);
                }
                catch (Exception ex)
                {
                    GScanEnterprise.Assets.Dialogs.MyMessageBox.Show(ex.Message, GScanEnterprise.Assets.Strings.MainWindow.MainTitle, true);
                }
            }

            if (commandType == "ConfigureInvoicePlugin")
            {
                InvoicePluginConfigurationString = invoiceBatchPlugin.Setup(batchConfiguration, InvoicePluginConfigurationString, mainProperties, previousPlugins);
            }

            //if (commandType == "SelectFolder")
            //{
            //    using (var dialog = new System.Windows.Forms.FolderBrowserDialog())
            //    {
            //        dialog.SelectedPath = TemplatesFolder;

            //        if( dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK )
            //        {
            //            TemplatesFolder = dialog.SelectedPath;
            //            OnPropertyChanged("TemplatesFolder");
            //        }
            //    }
            //}
        }
    }
}
