using DynamicCompoundCalculator.Android.ViewModels;

namespace DynamicCompoundCalculator.Android.Views;

public partial class DashboardPage : ContentPage
{
    public DashboardPage(AppViewModel viewModel) { InitializeComponent(); BindingContext = viewModel; }
}
