using DynamicCompoundCalculator.Android.ViewModels;

namespace DynamicCompoundCalculator.Android.Views;

public partial class DetailsPage : ContentPage
{
    public DetailsPage(AppViewModel viewModel) { InitializeComponent(); BindingContext = viewModel; }
}
