using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using GScanInterfaces;
using System.Windows.Media.Imaging;
using System.ComponentModel;
using System.Windows.Media;
using System.Windows.Threading;
using System.Threading;
using System.IO;
using System.Drawing.Imaging;
using System.Drawing;
using System.Globalization;
using GScanEnterprise.ViewModelSupport;
using GScanEnterprise.ViewModelSupport.Interfaces;

namespace Gradient.GScan.Konsolidacna.Plugin.GScanWrapper
{
    public class GScanPreviewPage : ViewModelBase, IDisposable, IActivatedViewModel
    {
        private delegate void DelegateLoadBitmap();

        bool bitmapWasLoaded = false;
        bool lastPage = false;
        int pageId = 0;
        int pagesCount = 0;
        string documentName = "";
        int dpi;
        int width = 0;
        int height = 0;
        int bmpDepth = 0;
        string fileSizeKB = "0,00";
        bool generateThumbnailData = false;

        bool isFirstPage = false;

        byte[] pageBitmap = null;
        Dispatcher uiDispatcher;
        bool stopLoading = false;
        double zoomFactor = 1;

        PageInfo pageInfo = null;

        Thread loadBitmap = null;

        public bool GenerateThumbnailData
        {
            get { return generateThumbnailData; }
            set { generateThumbnailData = value; }
        }
        public PageInfo PageInfo
        {
            get { return pageInfo; }
            set { pageInfo = value; }
        }

        public bool IsFirstPage
        {
            get { return isFirstPage; }
            set { isFirstPage = value; OnPropertyChanged("IsFirstPage"); }
        }

        public int PagesCount
        {
            get { return pagesCount; }
            set { pagesCount = value; OnPropertyChanged("PagesCount"); }
        }

        public string DocumentName
        {
            get { return documentName; }
            set { documentName = value; OnPropertyChanged("DocumentName"); }
        }

        public int PageId
        {
            get { return pageId; }
            set { pageId = value; OnPropertyChanged("PageId"); }
        }

        public string PageString
        {
            get { return string.Format(CultureInfo.CurrentCulture, "{0} / {1}", pageId, pagesCount); }
        }

        public bool LastPage
        {
            get { return lastPage; }
            set { lastPage = value; OnPropertyChanged("LastPage"); }
        }

        public double ZoomFactor
        {
            get { return zoomFactor; }
            set
            {
                zoomFactor = value;
                OnPropertyChanged("ZoomFactor");
            }
        }

        public bool BitmapWasLoaded
        {
            get { return bitmapWasLoaded; }
            set { bitmapWasLoaded = value; OnPropertyChanged("BitmapWasLoaded"); }
        }

        public int Dpi
        {
            get { return dpi; }
            set { dpi = value; OnPropertyChanged("Dpi"); OnPropertyChanged("WidthString"); OnPropertyChanged("HeightString"); }
        }

        public string FileSizeKB
        {
            get { return fileSizeKB; }
            set { fileSizeKB = value; OnPropertyChanged("FileSizeKB"); }
        }

        public int BitmapDepth
        {
            get { return bmpDepth; }
            set { bmpDepth = value; OnPropertyChanged("BitmapDepth"); }
        }

        public int Width
        {
            get { return width; }
            set { width = value; OnPropertyChanged("Width"); OnPropertyChanged("WidthString"); }
        }

        public int Height
        {
            get { return height; }
            set { height = value; OnPropertyChanged("Height"); OnPropertyChanged("HeightString"); }
        }

        public string WidthString
        {
            get
            {
                if (dpi > 0)
                {
                    double conv = (double)254 / (double)dpi;
                    double widthMM = width * conv / 10;

                    ValueD val = new ValueD()
                    {
                        Value = (decimal)widthMM,
                        UnitTypeOfEnteredValues = UnitType.Millimeters
                    };

                    val = val.GetDisplayValue(MainProperties.MainPropertiesGlobal.Units);

                    return string.Format(CultureInfo.InvariantCulture, "{0:0.0} {2}, {1} pix", val.Value, width, MainProperties.MainPropertiesGlobal.Units == UnitType.Millimeters ? "mm" : "inch");
                }
                else
                {
                    return string.Format(CultureInfo.InvariantCulture, "{0}", width);
                }
            }
        }

        public string HeightString
        {
            get
            {
                if (dpi > 0)
                {
                    double conv = (double)254 / (double)dpi;
                    double heightMM = height * conv / 10;

                    ValueD val = new ValueD()
                    {
                        Value = (decimal)heightMM,
                        UnitTypeOfEnteredValues = UnitType.Millimeters
                    };

                    val = val.GetDisplayValue(MainProperties.MainPropertiesGlobal.Units);

                    return string.Format(CultureInfo.InvariantCulture, "{0:0.0} {2}, {1} pix", val.Value, height, MainProperties.MainPropertiesGlobal.Units == UnitType.Millimeters ? "mm" : "inch");
                }
                else
                {
                    return string.Format(CultureInfo.InvariantCulture, "{0}", height);
                }
            }
        }

        protected Dispatcher UIDispatcher
        {
            set
            {
                uiDispatcher = value;
            }
            get
            {
                return uiDispatcher;
            }
        }
        
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Performance", "CA1819:PropertiesShouldNotReturnArrays")]
        public byte[] PageBitmap
        {
            get { return pageBitmap; }
            set { pageBitmap = value; OnPropertyChanged("PageBitmap"); }
        }

        public GScanPreviewPage(Dispatcher uiDispatcher)
        {
            this.uiDispatcher = uiDispatcher;
        }

        static Semaphore semaphore = new Semaphore(Environment.ProcessorCount > 1 ? Environment.ProcessorCount - 1 : 1, Environment.ProcessorCount > 1 ? Environment.ProcessorCount - 1 : 1);

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Design", "CA1031:DoNotCatchGeneralExceptionTypes", Justification = "Pri chybe sa ignoruje bitmapa")]
        public void BitmapLoadThread()
        {
            semaphore.WaitOne();

            try
            {

                if (stopLoading)
                {
                    return;
                }

                MemoryStream ms = null;
                BitmapInfo info = null;

                try
                {
                    ms = new MemoryStream();
                    info = new BitmapInfo();

                    OpenBitmapFromThumbnail(ms, info, PageInfo, GenerateThumbnailData);

                    if (stopLoading)
                    {
                        if (ms != null)
                        {
                            ms.Dispose();
                            ms = null;
                        }
                        return;
                    }

                    pageBitmap = new byte[ms.Length];
                    ms.Read(pageBitmap, 0, (int)ms.Length);

                    DelegateLoadBitmap uiLoadBitmap = delegate
                    {
                        try
                        {
                            PageBitmap = pageBitmap;
                            BitmapWasLoaded = true;
                            Width = info.Width;
                            Height = info.Height;
                            Dpi = info.Dpi;
                            FileSizeKB = string.Format(CultureInfo.InvariantCulture, "{0:0.00}", info.FileSize);
                            BitmapDepth = info.Bits;
                        }
                        catch
                        {
                            throw;
                        }
                    };

                    this.UIDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, uiLoadBitmap);
                }
                finally
                {
                    if (ms != null)
                    {
                        ms.Dispose();
                        ms = null;
                    }
                }
            }
            finally
            {
                semaphore.Release();
                loadBitmap = null;
            }
        }      

        private void FreeMemory()
        {
            stopLoading = true;

            if (loadBitmap != null)
            {
                loadBitmap.Join();
            }

            loadBitmap = null;

            PageBitmap = null;
        }
        
        #region IDisposable Members

        void Dispose(bool isDiposing)
        {
            if (isDiposing)
            {
                FreeMemory();
            }
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        #endregion

        #region IActivatedViewModel Members

        public void Activate()
        {
            if (pageBitmap == null && PageInfo != null)
            {
                loadBitmap = new Thread(new ThreadStart(BitmapLoadThread));

                loadBitmap.Name = "LoadBitmapPreviewPageThread";

                loadBitmap.IsBackground = true;
                loadBitmap.Start();
            }
        }

        public void Deactivate()
        {
        }

        #endregion

        static public void OpenBitmapFromThumbnail(Stream ms, BitmapInfo info, PageInfo pageInfo, bool generateThumbnailData)
        {
            if (ms == null)
            {
                throw new ArgumentNullException("ms");
            }

            if (info == null)
            {
                throw new ArgumentNullException("info");
            }

            if (pageInfo == null)
            {
                throw new ArgumentNullException("pageInfo");
            }

            if (pageInfo == null)
            {
                throw new ArgumentNullException("pageInfo");
            }

            string thlFile = string.Format(CultureInfo.InvariantCulture, "{0}.thl", pageInfo.Path);
            string bnfFile = string.Format(CultureInfo.InvariantCulture, "{0}.bnf", pageInfo.Path);

            bool loaded = false;

            try
            {
                if (File.Exists(thlFile))
                {
                    BitmapInfo infoTemp = BitmapInfo.LoadFromDisk(bnfFile);
                    info.Bits = infoTemp.Bits;
                    info.Dpi = infoTemp.Dpi;
                    info.FileSize = infoTemp.FileSize;
                    info.Height = infoTemp.Height;
                    info.Width = infoTemp.Width;

                    using (Image bmp = Image.FromFile(thlFile))
                    {
                        bmp.Save(ms, ImageFormat.Jpeg);
                        ms.Position = 0;

                        loaded = true;
                    }
                }
            }
            catch
            {
                loaded = false;
            }

            if (!loaded)
            {
                try
                {
                    int i = 0;

                    while (true)
                    {
                        try
                        {
                            using (FileStream stream = File.OpenRead(pageInfo.Path))
                            {
                                using (Image bmpTemp = Bitmap.FromStream(stream))
                                {
                                    double maxSize = bmpTemp.Width;
                                    if (maxSize < bmpTemp.Height)
                                    {
                                        maxSize = bmpTemp.Height;
                                    }

                                    using (Image bmp = bmpTemp.GetThumbnailImage(
                                                            (int)(GScanPreviewDocument.DefaultPageWidth * (double)bmpTemp.Width / maxSize - 10),
                                                            (int)(GScanPreviewDocument.DefaultPageWidth * (double)bmpTemp.Height / maxSize - 10),
                                                            null, IntPtr.Zero))
                                    {
                                        bmp.Save(ms, ImageFormat.Jpeg);
                                        ms.Position = 0;
                                        info.Width = bmpTemp.Width;
                                        info.Height = bmpTemp.Height;
                                        info.Dpi = (int)(bmpTemp.HorizontalResolution + 0.5);
                                        info.Bits = GetBitsPerPixel(bmpTemp);
                                        info.FileSize = (decimal)stream.Length / (decimal)1024;

                                        if (generateThumbnailData)
                                        {
                                            byte[] cacheBitmapData = new byte[ms.Length];
                                            ms.Read(cacheBitmapData, 0, (int)ms.Length);
                                            ms.Position = 0;

                                            info.SaveToDisk(bnfFile);

                                            IOSupport.RepeatingBinaryDataSave(thlFile, ref cacheBitmapData);
                                        }
                                    }
                                }
                            }
                        }
                        catch
                        {
                            if (i == 4)
                            {
                                throw;
                            }

                            Thread.Sleep(200);

                            i++;
                        }

                        break;
                    }
                }
                catch
                {
                    System.Reflection.Assembly assembly = System.Reflection.Assembly.GetExecutingAssembly();

                    info = new BitmapInfo();

                    using (Stream errorStream = assembly.GetManifestResourceStream("Gradient.GScan.Konsolidacna.Plugin.Images.Cancel.png"))
                    {
                        using (Image bmp = Image.FromStream(errorStream))
                        {
                            ms.SetLength(0);

                            bmp.Save(ms, ImageFormat.Png);
                            ms.Position = 0;
                        }
                    }
                }
            }
        }

        public static int GetBitsPerPixel(Image bmpTemp)
        {
            if (bmpTemp == null)
            {
                throw new ArgumentNullException("bmpTemp");
            }

            int bits = 0;

            switch (bmpTemp.PixelFormat)
            {
                case System.Drawing.Imaging.PixelFormat.Format16bppArgb1555:
                    bits = 16;
                    break;
                case System.Drawing.Imaging.PixelFormat.Format16bppGrayScale:
                    bits = 16;
                    break;
                case System.Drawing.Imaging.PixelFormat.Format16bppRgb555:
                    bits = 16;
                    break;
                case System.Drawing.Imaging.PixelFormat.Format16bppRgb565:
                    bits = 16;
                    break;
                case System.Drawing.Imaging.PixelFormat.Format1bppIndexed:
                    bits = 1;
                    break;
                case System.Drawing.Imaging.PixelFormat.Format24bppRgb:
                    bits = 24;
                    break;
                case System.Drawing.Imaging.PixelFormat.Format32bppArgb:
                    bits = 32;
                    break;
                case System.Drawing.Imaging.PixelFormat.Format32bppPArgb:
                    bits = 32;
                    break;
                case System.Drawing.Imaging.PixelFormat.Format32bppRgb:
                    bits = 32;
                    break;
                case System.Drawing.Imaging.PixelFormat.Format48bppRgb:
                    bits = 48;
                    break;
                case System.Drawing.Imaging.PixelFormat.Format4bppIndexed:
                    bits = 4;
                    break;
                case System.Drawing.Imaging.PixelFormat.Format64bppArgb:
                    bits = 64;
                    break;
                case System.Drawing.Imaging.PixelFormat.Format64bppPArgb:
                    bits = 64;
                    break;
                case System.Drawing.Imaging.PixelFormat.Format8bppIndexed:
                    bits = 8;
                    break;
                default:
                    break;
            }
            return bits;
        }
    }
}
