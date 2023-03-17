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
    public partial class ConfigurationView : Gradient.GScan.Configurator.Controls.CustomChromeWindow
    {
        public ConfigurationView()
        {
            InitializeComponent();
        }

        private void ButtonOK_Click(object sender, RoutedEventArgs e)
        {
            ConfigurationViewModel model = this.DataContext as ConfigurationViewModel;

            if (model != null && model.ValidateDialogData())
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
