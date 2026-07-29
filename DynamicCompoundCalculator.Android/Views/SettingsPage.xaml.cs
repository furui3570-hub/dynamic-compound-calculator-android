using DynamicCompoundCalculator.Android.ViewModels;

namespace DynamicCompoundCalculator.Android.Views;

public partial class SettingsPage : ContentPage
{
    public SettingsPage(AppViewModel viewModel) { InitializeComponent(); BindingContext = viewModel; }
}
