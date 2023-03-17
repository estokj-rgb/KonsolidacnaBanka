using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Controls;
using System.Windows;
using System.Windows.Data;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows.Media;

namespace Gradient.GScan.Konsolidacna.Plugin.Controls
{
    public class ScrollViewerExtended : ScrollViewer
    {
        private Point dbMousePosition = new Point(-1, -1);
        private Point dbSelectionRectanglePosition = new Point(-1, -1);
        private double lastZoomFactor = 0;
        static private Brush selectionColor = new SolidColorBrush(new Color() { R = 109, G = 175, B = 223 });

        Grid mainGrid = null;
        Canvas mainCanvas = new Canvas() { Visibility = Visibility.Hidden };
        Canvas selectedCanvas = new Canvas() { Visibility = Visibility.Visible };

        //System.Drawing.Rectangle selectedZone = System.Drawing.Rectangle.Empty;

        System.Windows.Shapes.Rectangle selectedRectangle = new System.Windows.Shapes.Rectangle()
        {
            Opacity = 0.4,            
            Width = 0,
            Height = 0,            
            Stroke = new SolidColorBrush(Colors.Red),
            Fill = selectionColor
        };

        TextBlock textBlockSelectedText = new TextBlock()
        {
            Text = string.Empty,
            Background = Brushes.White,
            Margin = new Thickness(0,0,0,0),
            Foreground = Brushes.Red,
            FontWeight = FontWeights.Bold,
            FontSize = 20
        };

        System.Windows.Shapes.Rectangle selectionRectangle = new System.Windows.Shapes.Rectangle()
        {
            Opacity = 0.4,
            Width = 300,
            Height = 300,
            Stroke = new SolidColorBrush(Colors.Black),
            Fill = selectionColor
        };

        #region DependencyProperties

        public static readonly DependencyProperty HorizontalPositionProperty = DependencyProperty.Register(
            "HorizontalPosition",                                                   // The name of the dependency property to register
            typeof(double),                                            // The type of the property
            typeof(ScrollViewerExtended),                                     // The owner type that is registering the dependency property.            
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

        public double HorizontalPosition
        {
            get { return /*(double)GetValue(HorizontalPositionProperty);*/ HorizontalOffset; }
            set { ScrollToHorizontalOffset(value); SetValue(HorizontalPositionProperty, value); }
        }

        public static readonly DependencyProperty EnablePickRectangleProperty = DependencyProperty.Register(
            "EnablePickRectangle",                                                   // The name of the dependency property to register
            typeof(bool),                                            // The type of the property
            typeof(ScrollViewerExtended),                                     // The owner type that is registering the dependency property.            
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, new PropertyChangedCallback(OnEnablePickRectangleProperty)));

        public bool EnablePickRectangle
        {
            get { return (bool)GetValue(EnablePickRectangleProperty); }
            set { SetValue(EnablePickRectangleProperty, value); }
        }

        private static void OnEnablePickRectangleProperty(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ScrollViewerExtended scroll = d as ScrollViewerExtended;

            if (scroll != null && e.NewValue is bool)
            {
                scroll.EnablePickRectangle = (bool)e.NewValue;

                if (scroll.EnablePickRectangle)
                {
                    scroll.EnablePickRectangleSelection();
                }
            }
        }

        public static readonly DependencyProperty SelectionRectangleProperty = DependencyProperty.Register(
            "SelectionRectangle",                                                   // The name of the dependency property to register
            typeof(System.Drawing.Rectangle),                                            // The type of the property
            typeof(ScrollViewerExtended),                                     // The owner type that is registering the dependency property.            
            new FrameworkPropertyMetadata(System.Drawing.Rectangle.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

        public System.Drawing.Rectangle SelectionRectangle
        {
            get { return (System.Drawing.Rectangle)GetValue(SelectionRectangleProperty); }
            set { SetValue(SelectionRectangleProperty, value); }
        }

        public static readonly DependencyProperty SelectedRectangleProperty = DependencyProperty.Register(
            "SelectedRectangle",                                                   // The name of the dependency property to register
            typeof(System.Drawing.Rectangle),                                            // The type of the property
            typeof(ScrollViewerExtended),                                     // The owner type that is registering the dependency property.            
            new FrameworkPropertyMetadata(
                System.Drawing.Rectangle.Empty, 
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                new PropertyChangedCallback(OnSelectedRectangleProperty)));

        private static void OnSelectedRectangleProperty(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ScrollViewerExtended me = d as ScrollViewerExtended;

            if (e.NewValue != null && e.NewValue is System.Drawing.Rectangle)
            {
                System.Drawing.Rectangle selectedRectangle = (System.Drawing.Rectangle)e.NewValue;

                if (me != null)
                {
                    me.SelectedRectangle = selectedRectangle;
                }
            }
        }

        public System.Drawing.Rectangle SelectedRectangle
        {
            get { return (System.Drawing.Rectangle)GetValue(SelectedRectangleProperty); }
            set 
            { 
                SetValue(SelectedRectangleProperty, value);
                UpdateSelectedRectangle();
            }
        }

        public static readonly DependencyProperty SelectedRectangleTextProperty = DependencyProperty.Register(
            "SelectedRectangleText",                                                   // The name of the dependency property to register
            typeof(string),                                            // The type of the property
            typeof(ScrollViewerExtended),                                     // The owner type that is registering the dependency property.            
            new FrameworkPropertyMetadata(
                string.Empty,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                new PropertyChangedCallback(OnSelectedRectangleTextProperty)));

        private static void OnSelectedRectangleTextProperty(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ScrollViewerExtended me = d as ScrollViewerExtended;

            if (e.NewValue != null && e.NewValue is string)
            {
                string selectedRectangleText = (string)e.NewValue;

                if (me != null)
                {
                    me.SelectedRectangleText = selectedRectangleText;
                }
            }
        }

        public string SelectedRectangleText
        {
            get { return (string)GetValue(SelectedRectangleTextProperty); }
            set
            {
                SetValue(SelectedRectangleTextProperty, value);
                UpdateSelectedRectangle();
            }
        }


        public static readonly DependencyProperty ContentVerticalOffsetInfoProperty = DependencyProperty.Register(
            "ContentVerticalOffsetInfo",                                                   // The name of the dependency property to register
            typeof(double),                                            // The type of the property
            typeof(ScrollViewerExtended),
            new FrameworkPropertyMetadata(double.NaN, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, new PropertyChangedCallback(OnContentVerticalOffsetInfoProperty)));

        private static void OnContentVerticalOffsetInfoProperty(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ScrollViewerExtended scroll = d as ScrollViewerExtended;

            if (scroll != null && e.NewValue is double)
            {
                if ((double)e.NewValue > 0)
                {
                    scroll.ContentVerticalOffsetInfo = (double)e.NewValue;
                }
            }
        }

        public static readonly DependencyProperty ContentHorizontalOffsetInfoProperty = DependencyProperty.Register(
            "ContentHorizontalOffsetInfo",                                                   // The name of the dependency property to register
            typeof(double),                                            // The type of the property
            typeof(ScrollViewerExtended),
            new FrameworkPropertyMetadata(double.NaN, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, new PropertyChangedCallback(OnContentHorizontalOffsetInfoProperty)));

        private static void OnContentHorizontalOffsetInfoProperty(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ScrollViewerExtended scroll = d as ScrollViewerExtended;

            if (scroll != null && e.NewValue is double)
            {
                if ((double)e.NewValue > 0)
                {
                    scroll.ContentHorizontalOffsetInfo = (double)e.NewValue;
                }
            }
        }

        public double ContentVerticalOffsetInfo
        {
            get { return (double)GetValue(ContentVerticalOffsetInfoProperty); }
            set { SetValue(ContentVerticalOffsetInfoProperty, value); }
        }

        public double ContentHorizontalOffsetInfo
        {
            get { return (double)GetValue(ContentHorizontalOffsetInfoProperty); }
            set { SetValue(ContentHorizontalOffsetInfoProperty, value); }
        }

        public static readonly DependencyProperty VerticalPositionProperty = DependencyProperty.Register(
            "VerticalPosition",                                                   // The name of the dependency property to register
            typeof(double),                                            // The type of the property
            typeof(ScrollViewerExtended),                                     // The owner type that is registering the dependency property.            
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

        public double VerticalPosition
        {
            get { return /*(double)GetValue(HorizontalPositionProperty);*/ VerticalOffset; }
            set { ScrollToVerticalOffset(value); SetValue(VerticalPositionProperty, value); }
        }

        public static readonly DependencyProperty ZoomFactorProperty = DependencyProperty.Register(
            "ZoomFactor",                                                   // The name of the dependency property to register
            typeof(double),                                            // The type of the property
            typeof(ScrollViewerExtended),                                     // The owner type that is registering the dependency property.            
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, new PropertyChangedCallback(OnZoomFactorValueProperty)));

        public double ZoomFactor
        {
            get { return (double)GetValue(ZoomFactorProperty); }
            set 
            { 
                SetValue(ZoomFactorProperty, value);
            }
        }

        private static void OnZoomFactorValueProperty(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ScrollViewerExtended scroll = d as ScrollViewerExtended;

            if (scroll != null && e.NewValue is double)
            {
                if ((double)e.NewValue > 0)
                {
                    scroll.ZoomFactor = (double)e.NewValue;
                }                
            }
        }

        public static readonly DependencyProperty MinZoomValueProperty = DependencyProperty.Register(
            "MinZoomValue",                                                   // The name of the dependency property to register
            typeof(double),                                            // The type of the property
            typeof(ScrollViewerExtended),                                     // The owner type that is registering the dependency property.            
            new FrameworkPropertyMetadata(0.1, new PropertyChangedCallback(OnMinZoomValueProperty))
            );

        public static readonly DependencyProperty MaxZoomValueProperty = DependencyProperty.Register(
            "MaxZoomValue",                                                   // The name of the dependency property to register
            typeof(double),                                            // The type of the property
            typeof(ScrollViewerExtended),                                     // The owner type that is registering the dependency property.            
            new FrameworkPropertyMetadata(2.0, new PropertyChangedCallback(OnMaxZoomValueProperty)));

        private static void OnMinZoomValueProperty(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ScrollViewerExtended scroll = d as ScrollViewerExtended;

            if (scroll != null && e.NewValue is double)
            {
                scroll.MinZoomValue = (double)e.NewValue;
            }
        }

        private static void OnMaxZoomValueProperty(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ScrollViewerExtended scroll = d as ScrollViewerExtended;

            if (scroll != null && e.NewValue is double)
            {
                scroll.MaxZoomValue = (double)e.NewValue;
            }
        }

        public double MinZoomValue
        {
            get { return (double)GetValue(MinZoomValueProperty); }
            set { SetValue(MinZoomValueProperty, value); }
        }

        public double MaxZoomValue
        {
            get { return (double)GetValue(MaxZoomValueProperty); }
            set { SetValue(MaxZoomValueProperty, value); }
        }

        #endregion

        //static ScrollViewerExtended()
        //{
        //    //DefaultStyleKeyProperty.OverrideMetadata(typeof(ScrollViewerExtended), new FrameworkPropertyMetadata(typeof(ScrollViewerExtended)));
        //}

        public ScrollViewerExtended()
            : base()
        {
            this.ScrollChanged += ScrollViewerExtended_ScrollChanged;
            this.Loaded += new RoutedEventHandler(ScrollViewerExtended_Loaded);
            this.PreviewMouseWheel += ScrollViewerExtended_PreviewMouseWheel;
        }

        void ScrollViewerExtended_PreviewMouseWheel(object sender, System.Windows.Input.MouseWheelEventArgs e)
        {
            ScrollViewer scv = (ScrollViewer)sender;

            if (scv != null)
            {
                scv.ScrollToVerticalOffset(scv.VerticalOffset - e.Delta);
                e.Handled = true;
            }
        }    

        void ScrollViewerExtended_Loaded(object sender, RoutedEventArgs e)
        {
            EnablePickRectangleSelection();

            UpdateSelectedRectangle();
        }        

        private void EnablePickRectangleSelection()
        {
            GetMainGrid();

            if (mainGrid == null)
            {
                return;
            }

            bool addCanvas = false;

            if (EnablePickRectangle)
            {
                addCanvas = true;
            }

            if (addCanvas)
            {
                if (!mainGrid.Children.Contains(mainCanvas))
                {
                    mainGrid.Children.Add(mainCanvas);
                }

                if (!mainCanvas.Children.Contains(selectionRectangle))
                {
                    mainCanvas.Children.Add(selectionRectangle);
                }
            }
        }

        private Grid GetMainGrid()
        {
            if (mainGrid == null)
            {
                Grid grid = this.Content as Grid;
                UIElement element = this.Content as UIElement;

                if (grid != null || element != null)
                {
                    if (grid == null && element != null)
                    {
                        this.Content = null;
                        mainGrid = new Grid();
                        mainGrid.Children.Add(element);
                        this.Content = mainGrid;
                    }
                    else
                    {
                        mainGrid = grid;
                    }
                }
            }

            return mainGrid;
        }

        private void UpdateSelectedRectangle()
        {
            UpdateSelectedRectangle(true);
        }

        private void UpdateSelectedRectangle(bool validateScrollPosition)
        {
            GetMainGrid();

            if (mainGrid == null)
            {
                return;
            }

            if (!mainGrid.Children.Contains(selectedCanvas))
            {
                mainGrid.Children.Add(selectedCanvas);
            }

            if (!selectedCanvas.Children.Contains(selectedRectangle) )
            {
                selectedCanvas.Children.Add(selectedRectangle);
            }

            if (!selectedCanvas.Children.Contains(textBlockSelectedText))
            {
                selectedCanvas.Children.Add(textBlockSelectedText);
            }            

            System.Drawing.Rectangle selectedZone = SelectedRectangle; 

            if (!selectedZone.IsEmpty )
            {
                string text = SelectedRectangleText;

                textBlockSelectedText.Text = text;
                
                int tempX = (int)(this.ViewportWidth - this.ExtentWidth) / 2;
                int tempY = (int)(this.ViewportHeight - this.ExtentHeight) / 2;

                if (tempX < 0)
                {
                    tempX = 0;
                }

                if (tempY < 0)
                {
                    tempY = 0;
                }

                selectedCanvas.Visibility = System.Windows.Visibility.Visible;
                System.Drawing.Rectangle modifiedRectangle = new System.Drawing.Rectangle(
                            (int)((selectedZone.Left) * ZoomFactor + tempX),
                            (int)((selectedZone.Top) * ZoomFactor + tempY),
                            (int)(selectedZone.Width * ZoomFactor),
                            (int)(selectedZone.Height * ZoomFactor));

                if (modifiedRectangle.Width < 0 && modifiedRectangle.Height < 0)
                {
                    return;
                }

                if (validateScrollPosition)
                {
                    System.Drawing.Rectangle visibileRectangle = new System.Drawing.Rectangle(
                    (int)HorizontalPosition,
                    (int)VerticalPosition,
                    (int)ViewportWidth,
                    (int)ViewportHeight);

                    if (modifiedRectangle.Left < visibileRectangle.Left ||
                        modifiedRectangle.Top < visibileRectangle.Top ||
                        modifiedRectangle.Bottom > visibileRectangle.Bottom ||
                        modifiedRectangle.Right > visibileRectangle.Right)
                    {
                        // scroll to view

                        if (modifiedRectangle.Width < ViewportWidth)
                        {
                            //set center X
                            HorizontalPosition = (int)(modifiedRectangle.Left - (ViewportWidth - modifiedRectangle.Width) / 2.0 + .5);
                        }
                        else
                        {
                            HorizontalPosition = modifiedRectangle.Left;
                        }

                        if (modifiedRectangle.Height < ViewportHeight)
                        {
                            //set center Y
                            VerticalPosition = (int)(modifiedRectangle.Top - (ViewportHeight - modifiedRectangle.Height) / 2.0 + .5);
                        }
                        else
                        {
                            VerticalPosition = modifiedRectangle.Top;
                        }
                    }
                }

                Canvas.SetLeft(selectedRectangle, modifiedRectangle.X);
                Canvas.SetTop(selectedRectangle, modifiedRectangle.Y);

                Canvas.SetLeft(textBlockSelectedText, modifiedRectangle.X);
                Canvas.SetTop(textBlockSelectedText, modifiedRectangle.Y);                

                selectedRectangle.Width = modifiedRectangle.Width;
                selectedRectangle.Height = modifiedRectangle.Height;                
            }
            else
            {
                selectedCanvas.Visibility = System.Windows.Visibility.Hidden;
            }
        }

        void ScrollViewerExtended_ScrollChanged(object sender, ScrollChangedEventArgs e)
        {
            if (e.HorizontalChange != 0.0)
            {
                HorizontalPosition = e.HorizontalOffset;
            }
            if (e.VerticalChange != 0.0)
            {
                VerticalPosition = e.VerticalOffset;
            }

            if (lastZoomFactor != ZoomFactor && lastZoomFactor != 0.0)
            {
                if (e.ExtentWidthChange != 0.0)
                {
                    double divide = e.ExtentWidth / (e.ExtentWidth - e.ExtentWidthChange);

                    double posx = (HorizontalOffset + ViewportWidth / 2) * divide;

                    if (posx > ViewportWidth / 2)
                    {
                        ScrollToHorizontalOffset(posx - ViewportWidth / 2);
                    }
                }

                if (e.ExtentHeightChange != 0.0)
                {
                    double divide = e.ExtentHeight / (e.ExtentHeight - e.ExtentHeightChange);

                    double posy = (VerticalOffset + ViewportHeight / 2) * divide;

                    if (posy > ViewportHeight / 2)
                    {
                        ScrollToVerticalOffset(posy - ViewportHeight / 2);
                    }
                }
            }

            lastZoomFactor = ZoomFactor;

            ContentVerticalOffsetInfo = ViewportHeight;
            ContentHorizontalOffsetInfo = ViewportWidth;

            UpdateSelectedRectangle(false);
        }        

        protected override void OnMouseWheel(System.Windows.Input.MouseWheelEventArgs e)
        {
            if (e != null)
            {
                double zoom;
                if (e.Delta < 0)
                {
                    zoom = ZoomFactor * 0.9;
                    if (zoom < MinZoomValue)
                    {
                        zoom = MinZoomValue;
                    }
                }
                else
                {
                    zoom = ZoomFactor * 1.1;
                    if (zoom > MaxZoomValue)
                    {
                        zoom = MaxZoomValue;
                    }
                }

                ZoomFactor = zoom;

                e.Handled = true;
            }
        }

        protected override void OnMouseLeftButtonDown(System.Windows.Input.MouseButtonEventArgs e)
        {
            if (e != null)
            {
                this.dbMousePosition = e.GetPosition(this);

                if (!EnablePickRectangle)
                {                    
                    Cursor = System.Windows.Input.Cursors.Hand;
                }
                else
                {
                    dbSelectionRectanglePosition = new Point(
                        dbMousePosition.X + ContentHorizontalOffset,
                        dbMousePosition.Y + ContentVerticalOffset);

                    Canvas.SetLeft(selectionRectangle, dbSelectionRectanglePosition.X);
                    Canvas.SetTop(selectionRectangle, dbSelectionRectanglePosition.Y);
                    selectionRectangle.Width = 0;
                    selectionRectangle.Height = 0;

                    Cursor = System.Windows.Input.Cursors.Cross;
                    mainCanvas.Visibility = System.Windows.Visibility.Visible;
                }
            }
        }

        protected override void OnMouseRightButtonDown(System.Windows.Input.MouseButtonEventArgs e)
        {
            if (e != null)
            {
                this.dbMousePosition = e.GetPosition(this);
                Cursor = System.Windows.Input.Cursors.Hand;
            }
        }

        protected override void OnMouseLeftButtonUp(System.Windows.Input.MouseButtonEventArgs e)
        {
            if (e != null)
            {
                if (EnablePickRectangle && Cursor == System.Windows.Input.Cursors.Cross)
                {
                    double x = this.dbSelectionRectanglePosition.X;
                    double y = this.dbSelectionRectanglePosition.Y;

                    if (ExtentWidth < ContentHorizontalOffsetInfo)
                    {
                        x -= (ContentHorizontalOffsetInfo - ExtentWidth) / 2.0;
                    }

                    if (ExtentHeight < ContentVerticalOffsetInfo)
                    {
                        y -= (ContentVerticalOffsetInfo - ExtentHeight) / 2.0;
                    }

                    SelectionRectangle = new System.Drawing.Rectangle(
                        (int)(x / ZoomFactor),
                        (int)(y / ZoomFactor),
                        (int)(selectionRectangle.Width / ZoomFactor),
                        (int)(selectionRectangle.Height / ZoomFactor));
                }

                this.dbMousePosition = new Point(-1, -1);
                Cursor = System.Windows.Input.Cursors.Arrow;

                mainCanvas.Visibility = System.Windows.Visibility.Hidden;                
            }
        }

        protected override void OnMouseRightButtonUp(System.Windows.Input.MouseButtonEventArgs e)
        {
            if (e != null)
            {
                this.dbMousePosition = new Point(-1, -1);
                Cursor = System.Windows.Input.Cursors.Arrow;
                mainCanvas.Visibility = System.Windows.Visibility.Hidden;
            }
        }

        protected override void OnMouseLeave(System.Windows.Input.MouseEventArgs e)
        {
            this.dbMousePosition = new Point(-1, -1);
            Cursor = System.Windows.Input.Cursors.Arrow;
            mainCanvas.Visibility = System.Windows.Visibility.Hidden;
        }

        protected override void OnMouseMove(System.Windows.Input.MouseEventArgs e)
        {
            if (EnablePickRectangle && 
                e.RightButton != System.Windows.Input.MouseButtonState.Pressed &&                
                Cursor != System.Windows.Input.Cursors.Cross)
            {
                Cursor = System.Windows.Input.Cursors.Cross;
            }

            if (e != null)
            {
                double dbX = e.GetPosition(this).X;
                double dbY = e.GetPosition(this).Y;
                double dbDeltaX = dbX - this.dbMousePosition.X;
                double dbDeltaY = dbY - this.dbMousePosition.Y;
                double dbCurOffsetX = ContentHorizontalOffset;
                double dbCurOffsetY = ContentVerticalOffset;

                if (this.dbMousePosition.X > 0 && this.dbMousePosition.Y > 0)
                {
                    if (!EnablePickRectangle || e.RightButton == System.Windows.Input.MouseButtonState.Pressed)
                    {
                        double dbNewX = dbCurOffsetX - dbDeltaX;
                        HorizontalPosition = dbNewX;
                        double dbNewY = dbCurOffsetY - dbDeltaY;
                        VerticalPosition = dbNewY;
                        this.dbMousePosition = e.GetPosition(this);
                    }
                    else
                    {
                        if (dbDeltaX < 0)
                        {
                            dbSelectionRectanglePosition.X = dbX + dbCurOffsetX;

                            Canvas.SetLeft(selectionRectangle, dbSelectionRectanglePosition.X);
                            dbDeltaX = -dbDeltaX;                            
                        }

                        if (dbDeltaY < 0)
                        {
                            dbSelectionRectanglePosition.Y = dbY + dbCurOffsetY;

                            Canvas.SetTop(selectionRectangle, dbSelectionRectanglePosition.Y);
                            dbDeltaY = -dbDeltaY;
                        }

                        if (dbDeltaX > 0 && dbDeltaY > 0)
                        {
                            selectionRectangle.Width = dbDeltaX;
                            selectionRectangle.Height = dbDeltaY;
                        }
                    }
                }
            }
        }
    }
}
