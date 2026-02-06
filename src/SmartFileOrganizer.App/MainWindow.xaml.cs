using System.Windows;
using SmartFileOrganizer.App.ViewModels;

namespace SmartFileOrganizer.App;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContext = new MainViewModel();
    }
}