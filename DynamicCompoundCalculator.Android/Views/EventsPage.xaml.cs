using DynamicCompoundCalculator.Android.ViewModels;

namespace DynamicCompoundCalculator.Android.Views;

public partial class EventsPage : ContentPage
{
    public EventsPage(AppViewModel viewModel) { InitializeComponent(); BindingContext = viewModel; }
}
