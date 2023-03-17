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

namespace Gradient.GScan.Konsolidacna.Plugin.ViewModel
{
    public class ConfigurationViewModel : ViewModelBase
    {
        RelayCommand okButton = null;
        RelayCommand browseForFolder = null;        

        public string LabelMask { get; set; }
        public string LabelFilePath { get; set; }
        public string TitleText { get; set; }
        public string CloseButton { get; set; }

        public string InputFolder { get; set; }

        public string InputFolderLocal { get; set; }


        public string FileSystemFolder { get; set; }

        public string FileFilter { get; set; }

        public string ProcessedFilesFolder { get; set; }

        public string NotProcessedFilesFolder { get; set; }

        public string PDFResolution { get; set; }


        public string LogonNameString { get; set; }

        string passwordString = string.Empty;

        public string PasswordString { get { return passwordString; } set { passwordString = value; } }
        public string DomainString { get; set; }
        public string UrlString { get; set; }

        public bool IgnoreCredetialsBool { get; set; }

        public bool XZEPBool { get; set; }
        public bool RefundacieMVSRBool { get; set; }
        public bool RefundacieVSZPBool { get; set; }

        public bool RefundacieSPBool { get; set; }

        public string UserCode { get; set; }
        public string UserIDSource { get; set; }
        public string ExternAppCode { get; set; }
        
        public string PracoviskoIDPodatelnaString { get; set; }
        public string PracovnikIDPodatelnaString { get; set; }


        public ConfigurationDataXZEPImport ConfigurationData
        {
            get
            {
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

                return new ConfigurationDataXZEPImport()
                {
                    InputFolder = InputFolder,
                    InputFolderLocal = InputFolderLocal,
                    InputFileHeaderMask = FileFilter,
                    FileSystemFolder = FileSystemFolder,
                    ProcessedFilesFolder = ProcessedFilesFolder,
                    NotProcessedFilesFolder = NotProcessedFilesFolder,

                    Domain = DomainString,
                    IgnoreCredetials = IgnoreCredetialsBool,
                    XZEP = XZEPBool,
                    RefundacieMVSR = RefundacieMVSRBool,
                    RefundacieVSZP = RefundacieVSZPBool,
                    RefundacieSP = RefundacieSPBool,
                    LogonName = LogonNameString,
                    Password = PasswordString, //PasswordBoxBindingBehavior.SecureStringToString(PasswordString),
                    Url = UrlString,
                    UserCode = UserCode,
                    UserIDSource = UserIDSource,
                    ExternAppCode = ExternAppCode,
                    PracoviskoIDPodatelna = pracoviskoIDPodatelnaString,
                    PracovnikIDPodatelna = pracovnikIDPodatelnaString
                };
            }
            set
            {
                InputFolder = value.InputFolder;
                InputFolderLocal = value.InputFolderLocal;
                FileFilter = value.InputFileHeaderMask;
                FileSystemFolder = value.FileSystemFolder;
                ProcessedFilesFolder = value.ProcessedFilesFolder;
                NotProcessedFilesFolder = value.NotProcessedFilesFolder;

                DomainString = value.Domain;
                IgnoreCredetialsBool = value.IgnoreCredetials;
                XZEPBool = value.XZEP;
                RefundacieMVSRBool = value.RefundacieMVSR;
                RefundacieVSZPBool = value.RefundacieVSZP;
                RefundacieSPBool = value.RefundacieSP;
                LogonNameString = value.LogonName;
                PasswordString = !string.IsNullOrEmpty(value.Password) ? value.Password : string.Empty/* PasswordBoxBindingBehavior.StringToSecureString(value.Password) : new SecureString()*/;
                UrlString = value.Url;

                UserCode = value.UserCode;
                UserIDSource = value.UserIDSource;
                ExternAppCode = value.ExternAppCode;
                
                PracoviskoIDPodatelnaString = value.PracoviskoIDPodatelna.ToString();
                PracovnikIDPodatelnaString = value.PracovnikIDPodatelna.ToString();

                OnPropertyChanged("InputFolder");
                OnPropertyChanged("InputFolderLocal");                
                OnPropertyChanged("FileFilter");
                OnPropertyChanged("FileSystemFolder");
                OnPropertyChanged("ProcessedFilesFolder");
                OnPropertyChanged("NotProcessedFilesFolder");

                OnPropertyChanged("DomainString");
                OnPropertyChanged("IgnoreCredetialsBool");

                OnPropertyChanged("XZEPBool");
                OnPropertyChanged("RefundacieMVSRBool");
                OnPropertyChanged("RefundacieVSZPBool");
                OnPropertyChanged("RefundacieSPBool");               


                OnPropertyChanged("LogonNameString");
                OnPropertyChanged("PasswordString");
                OnPropertyChanged("UrlString");

                OnPropertyChanged("UserCode");
                OnPropertyChanged("UserIDSource");
                OnPropertyChanged("ExternAppCode");

                OnPropertyChanged("PracoviskoIDPodatelnaString");
                OnPropertyChanged("PracovnikIDPodatelnaString");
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
            int tempInt = 0;

            if (int.TryParse(PDFResolution, out tempInt))
            {
                if (tempInt < 50 || tempInt > 2400)
                {
                    GScanEnterprise.Assets.Dialogs.MyMessageBox.Show("Not valid value for item PDF Resolution <50, 2400>!", GScanEnterprise.Assets.Strings.MainWindow.MainTitle, true);
                    return false;
                }
            }
            else
            {
                GScanEnterprise.Assets.Dialogs.MyMessageBox.Show("Not valid value for item PDF Resolution <50, 2400>!", GScanEnterprise.Assets.Strings.MainWindow.MainTitle, true);
                return false;
            }            

            if ( !Directory.Exists(InputFolder))
            {
                GScanEnterprise.Assets.Dialogs.MyMessageBox.Show(string.Format("Directory '{0}' does not exist: {1}!", LabelFilePath, InputFolder) , GScanEnterprise.Assets.Strings.MainWindow.MainTitle, true);
                return false;
            }

            if (!Directory.Exists(InputFolderLocal))
            {
                GScanEnterprise.Assets.Dialogs.MyMessageBox.Show(string.Format("Directory 'Local Input Folder' does not exist: {0}!", InputFolderLocal), GScanEnterprise.Assets.Strings.MainWindow.MainTitle, true);
                return false;
            }

            if (!Directory.Exists(FileSystemFolder))
            {
                GScanEnterprise.Assets.Dialogs.MyMessageBox.Show(string.Format("Directory 'File system DB' does not exist: {0}", FileSystemFolder), GScanEnterprise.Assets.Strings.MainWindow.MainTitle, true);
                return false;
            }

            if (!Directory.Exists(ProcessedFilesFolder))
            {
                GScanEnterprise.Assets.Dialogs.MyMessageBox.Show(string.Format("Directory 'Processed files folder' does not exist: {0}", ProcessedFilesFolder), GScanEnterprise.Assets.Strings.MainWindow.MainTitle, true);
                return false;
            }

            if (!Directory.Exists(NotProcessedFilesFolder))
            {
                GScanEnterprise.Assets.Dialogs.MyMessageBox.Show(string.Format("Directory 'Not processed files folder' does not exist: {0}", NotProcessedFilesFolder), GScanEnterprise.Assets.Strings.MainWindow.MainTitle, true);
                return false;
            }

            int pracoviskoIDPodatelnaString = -1;

            if (string.IsNullOrEmpty(PracoviskoIDPodatelnaString) || !int.TryParse(PracoviskoIDPodatelnaString, out pracoviskoIDPodatelnaString) || pracoviskoIDPodatelnaString <= 0)
            {
                GScanEnterprise.Assets.Dialogs.MyMessageBox.Show("Hodnota v poli 'Pracovisko ID - podateľna/výpravovňa' je nesprávna!", GScanEnterprise.Assets.Strings.MainWindow.MainTitle, true);
                return false;
            }
            int pracovnikIDPodatelnaString = -1;

            if (string.IsNullOrEmpty(PracovnikIDPodatelnaString) || !int.TryParse(PracovnikIDPodatelnaString, out pracovnikIDPodatelnaString) || pracovnikIDPodatelnaString <= 0)
            {
                GScanEnterprise.Assets.Dialogs.MyMessageBox.Show("Hodnota v poli 'Pracovník ID - podateľna/výpravovňa!", GScanEnterprise.Assets.Strings.MainWindow.MainTitle, true);
                return false;
            }

            return true;
        }

        public ConfigurationViewModel()
        {
            LabelMask = Gradient.GScan.Plugins.Assets.Strings.ScanFromFile.LabelMask;
            LabelFilePath = Gradient.GScan.Plugins.Assets.Strings.ScanFromFile.LabelFile;
            TitleText = Gradient.GScan.Plugins.Assets.Strings.ScanFromFile.DialogConfigurationHeader;
            CloseButton = Gradient.GScan.Plugins.Assets.Strings.ScanFromFile.ButtonClose;
            PDFResolution = "200";
        }

        public ICommand BrowseForFolder
        {
            get
            {
                if (browseForFolder == null)
                {
                    browseForFolder = new RelayCommand(
                        param => this.PressButtonbrowseForFolder(param),
                        param => this.CanPressButtonAlways
                        );
                }
                return browseForFolder;
            }
        }         

        private void PressButtonbrowseForFolder(object parameter)
        {
            string commandType = parameter != null ? parameter.ToString() : string.Empty;

            if (commandType == "InputFolder")
            {
                System.Windows.Forms.FolderBrowserDialog folderBrowserDialog = new System.Windows.Forms.FolderBrowserDialog();

                folderBrowserDialog.Description = TitleText;

                folderBrowserDialog.SelectedPath = InputFolder;

                if (folderBrowserDialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                {
                    InputFolder = folderBrowserDialog.SelectedPath;
                    OnPropertyChanged("InputFolder");
                }
            }

            if (commandType == "InputFolderLocal")
            {
                System.Windows.Forms.FolderBrowserDialog folderBrowserDialog = new System.Windows.Forms.FolderBrowserDialog();

                folderBrowserDialog.Description = TitleText;

                folderBrowserDialog.SelectedPath = InputFolderLocal;

                if (folderBrowserDialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                {
                    InputFolderLocal = folderBrowserDialog.SelectedPath;
                    OnPropertyChanged("InputFolderLocal");
                }
            }

            if (commandType == "FileSystem")
            {
                System.Windows.Forms.FolderBrowserDialog folderBrowserDialog = new System.Windows.Forms.FolderBrowserDialog();

                folderBrowserDialog.Description = TitleText;

                folderBrowserDialog.SelectedPath = FileSystemFolder;

                if (folderBrowserDialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                {
                    FileSystemFolder = folderBrowserDialog.SelectedPath;
                    OnPropertyChanged("FileSystemFolder");
                }
            }

            if (commandType == "ProcessedFilesFolder")
            {
                System.Windows.Forms.FolderBrowserDialog folderBrowserDialog = new System.Windows.Forms.FolderBrowserDialog();

                folderBrowserDialog.Description = TitleText;

                folderBrowserDialog.SelectedPath = ProcessedFilesFolder;

                if (folderBrowserDialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                {
                    ProcessedFilesFolder = folderBrowserDialog.SelectedPath;
                    OnPropertyChanged("ProcessedFilesFolder");
                }
            }

            if (commandType == "NotProcessedFilesFolder")
            {
                System.Windows.Forms.FolderBrowserDialog folderBrowserDialog = new System.Windows.Forms.FolderBrowserDialog();

                folderBrowserDialog.Description = TitleText;

                folderBrowserDialog.SelectedPath = NotProcessedFilesFolder;

                if (folderBrowserDialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                {
                    NotProcessedFilesFolder = folderBrowserDialog.SelectedPath;
                    OnPropertyChanged("NotProcessedFilesFolder");
                }
            }
        }
    }
}
