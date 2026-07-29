namespace DynamicCompoundCalculator.Android;

public partial class App : Application
{
    private readonly AppShell _shell;

    public App(IServiceProvider services)
    {
        // 必须先加载应用级样式，再创建包含页面的 Shell；否则页面解析时找不到资源。
        InitializeComponent();
        _shell = services.GetRequiredService<AppShell>();
    }

    protected override Window CreateWindow(IActivationState? activationState) => new(_shell);
}
