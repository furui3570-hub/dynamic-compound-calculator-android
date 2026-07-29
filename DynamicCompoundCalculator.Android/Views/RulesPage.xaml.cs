using DynamicCompoundCalculator.Android.ViewModels;

namespace DynamicCompoundCalculator.Android.Views;

public partial class RulesPage : ContentPage
{
    public RulesPage(AppViewModel viewModel) { InitializeComponent(); BindingContext = viewModel; }
}
