using DynamicCompoundCalculator.Android.ViewModels;

namespace DynamicCompoundCalculator.Android.Views;

public partial class ResultsPage : ContentPage
{
    public ResultsPage(AppViewModel viewModel) { InitializeComponent(); BindingContext = viewModel; }
}
