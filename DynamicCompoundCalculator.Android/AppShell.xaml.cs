using DynamicCompoundCalculator.Android.ViewModels;
using DynamicCompoundCalculator.Android.Views;

namespace DynamicCompoundCalculator.Android;

public partial class AppShell : Shell
{
    private readonly AppViewModel _viewModel;

    public AppShell(AppViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        var tabs = new TabBar();
        AddTab(tabs, "首页", "home", new DashboardPage(viewModel));
        AddTab(tabs, "规则", "rules", new RulesPage(viewModel));
        AddTab(tabs, "事件", "events", new EventsPage(viewModel));
        AddTab(tabs, "结果", "results", new ResultsPage(viewModel));
        AddTab(tabs, "明细", "details", new DetailsPage(viewModel));
        AddTab(tabs, "设置", "settings", new SettingsPage(viewModel));
        Items.Add(tabs);
        Loaded += AppShell_Loaded;
    }

    private async void AppShell_Loaded(object? sender, EventArgs e)
    {
        Loaded -= AppShell_Loaded;
        await _viewModel.InitializeAsync();
    }

    private static void AddTab(TabBar bar, string title, string route, Page page)
    {
        var tab = new Tab { Title = title, Route = route };
        tab.Items.Add(new ShellContent { Title = title, Content = page, Route = route + "Page" });
        bar.Items.Add(tab);
    }
}
