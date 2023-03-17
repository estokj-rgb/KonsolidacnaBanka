using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Collections.ObjectModel;
using GScanEnterprise.ViewModelSupport;

namespace Gradient.GScan.Konsolidacna.Plugin.GScanWrapper
{
    public class GScanPreviewDocument : ViewModelBase
    {
        ObservableCollection<GScanPreviewPage> pages = new ObservableCollection<GScanPreviewPage>();
        double zoomFactor = 1;
        int contentHeight = 0;
        static int defaultPageWidth = 1024;

        static public int DefaultPageWidth
        {
            get { return defaultPageWidth; }
        }
            

        public int ContentHeight
        {
            get { return contentHeight; }
            set { contentHeight = value; OnPropertyChanged("ContentHeight"); }
        }

        public ObservableCollection<GScanPreviewPage> Pages
        {
            get
            {
                return pages;
            }
        }

        public double ZoomFactor
        {
            get { return zoomFactor; }
            set
            {
                zoomFactor = value;
                ContentHeight = (int)(DefaultPageWidth * zoomFactor + 140);
                UpdatePagesZoomFactor();
                OnPropertyChanged("ZoomFactor");
            }
        }

        private void UpdatePagesZoomFactor()
        {
            if (pages != null)
            {
                foreach (var page in pages)
                {
                    page.ZoomFactor = zoomFactor;
                }
            }
        }
    }
}
