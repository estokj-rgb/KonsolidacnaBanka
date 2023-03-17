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
using System.Collections.ObjectModel;
using Gradient.GScan.Konsolidacna.Plugin.GScanWrapper;

namespace Gradient.GScan.Konsolidacna.Plugin.ViewModel
{
    public class BatchEditorViewModel : ViewModelBase
    {
        RelayCommand okButton = null;

        bool selectPagesType = false;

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

        public bool SelectPagesType
        {
            get
            {
                return selectPagesType;
            }

            set
            {
                selectPagesType = value;

                foreach (var doc in Documents)
                {
                    for (int i = 0; i < doc.Pages.Count; i++)
                    {
                        if (i == 0)
                        {
                            doc.Pages[i].IsFirstPage = true;
                        }
                        else
                        {
                            doc.Pages[i].IsFirstPage = selectPagesType;
                        }
                    }
                }

                OnPropertyChanged("SelectPagesType");
            }
        }


        public bool CanPressButtonOk
        {
            get
            {
                return true;
            }
        }

        ObservableCollection<GScanPreviewDocument> documents = null;
        double zoomFactor = 0.7;
        //public GScanBatch GScanBatch { get; set; }

        public ObservableCollection<GScanPreviewDocument> Documents
        {
            get
            {
                return documents;
            }
            set
            {
                documents = value;
            }
        }

        static public bool CanPressAlwaysTrue { get { return true; } }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Performance", "CA1811:AvoidUncalledPrivateCode", Justification = "Pouziva sa vo View")]
        public double ZoomFactor
        {
            get { return zoomFactor; }
            set
            {
                zoomFactor = value;
                UpdateDocumentsZoomFactor();
                OnPropertyChanged("ZoomFactor");
            }
        }

        public void UpdateDocumentsZoomFactor()
        {
            if (documents != null)
            {
                foreach (var document in documents)
                {
                    document.ZoomFactor = zoomFactor;
                }
            }
        }
    }
}
