using Gradient.GScan.Konsolidacna.Plugin.ViewModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Navigation;

namespace Gradient.GScan.Konsolidacna.Plugin.View
{
    /// <summary>
    /// Interaction logic for GScanMessageBox.xaml
    /// </summary>
    public partial class BatchEditorView : Gradient.GScan.Configurator.Controls.CustomChromeWindow
    {
        public BatchEditorView()
        {
            InitializeComponent();
        }

        private void ButtonOK_Click(object sender, RoutedEventArgs e)
        {
            BatchEditorViewModel model = this.DataContext as BatchEditorViewModel;

            if (model != null )
            {
                this.DialogResult = true;
            }
        }              

        private void ButtonCancel_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;            
        }
    }
}
