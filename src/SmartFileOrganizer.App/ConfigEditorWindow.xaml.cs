using System.Windows;
using SmartFileOrganizer.App.Localization;
using SmartFileOrganizer.App.ViewModels;

namespace SmartFileOrganizer.App;

public partial class ConfigEditorWindow : Window
{
    private ConfigEditorViewModel Vm => (ConfigEditorViewModel)DataContext;

    public ConfigEditorWindow(string configPath)
    {
        InitializeComponent();
        DataContext = new ConfigEditorViewModel(configPath);
        Loaded += async (_, _) => await Vm.LoadAsync().ConfigureAwait(true);
    }

    private void AddCategory_Click(object sender, RoutedEventArgs e) => Vm.AddCategory();

    private void RemoveCategory_Click(object sender, RoutedEventArgs e) => Vm.RemoveSelectedCategory();

    private void AddExtension_Click(object sender, RoutedEventArgs e) => Vm.AddExtensionToSelected();

    private void RemoveExtension_Click(object sender, RoutedEventArgs e)
    {
        if (Vm.SelectedCategory is null)
        {
            return;
        }

        if (sender is System.Windows.Controls.Button btn && btn.DataContext is string ext)
        {
            Vm.RemoveExtension(Vm.SelectedCategory, ext);
        }
    }

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        var (success, error) = await Vm.SaveAsync().ConfigureAwait(true);
        if (!success)
        {
            System.Windows.MessageBox.Show(error, AppLocalization.Current["Cfg.ErrorTitle"], MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}


