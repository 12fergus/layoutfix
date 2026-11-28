using System;
using System.Windows;
using LayoutFix.App.ViewModels;

namespace LayoutFix.App.Views;

public partial class SettingsWindow : Window
{
    private readonly SettingsViewModel _viewModel;

    public SettingsWindow(SettingsViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        DataContext = viewModel;
    }

    private void OnSave(object sender, RoutedEventArgs e)
    {
        if (_viewModel.Save())
        {
            Close();
        }
    }

    private void OnClose(object sender, RoutedEventArgs e) => Close();
}
