using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DynamicCompoundCalculator.Android.Services;
using DynamicCompoundCalculator.Export;
using DynamicCompoundCalculator.Models;
using DynamicCompoundCalculator.Services.Simulation;
using DynamicCompoundCalculator.Services.Validation;
using DynamicCompoundCalculator.ViewModels;

namespace DynamicCompoundCalculator.Android.ViewModels;

public partial class AppViewModel : ObservableObject
{
    private readonly IAndroidScenarioRepository _repository;
    private readonly ISimulationEngine _engine;
    private readonly IScenarioValidator _validator;
    private readonly ScenarioJsonSerializer _json;
    private readonly IUserFileService _files;
    private readonly IUserInteractionService _ui;
    private readonly IAndroidSettingsService _settings;
    private bool _initialized;

    public ScenarioEditorViewModel Scenario { get; } = new();
    public ObservableCollection<CalculationScenario> SavedScenarios { get; } = [];
    public ObservableCollection<DailyResult> VisibleDailyRows { get; } = [];
    public IReadOnlyList<string> DailyFilterOptions { get; } = ["全部", "仅盈利", "仅亏损", "有资金变化", "有特殊事件"];
    public IReadOnlyList<string> ThemeOptions { get; } = ["跟随系统", "浅色", "深色"];

    [ObservableProperty] private CalculationScenario? _selectedSavedScenario;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(HasResult))] private SimulationResult? _result;
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private string _statusMessage = "正在初始化…";
    [ObservableProperty] private string _dailySearchText = string.Empty;
    [ObservableProperty] private string _dailyFilter = "全部";
    [ObservableProperty] private string _selectedTheme = "跟随系统";
    [ObservableProperty] private bool _smoothCharts = true;

    public bool HasResult => Result is not null;
    public int RateStageCount => Scenario.RateStages.Count;
    public int FundEventCount => Scenario.FundEvents.Count + Scenario.RecurringPlans.Count;
    public int SpecialEventCount => Scenario.SpecialEvents.Count;

    public AppViewModel(
        IAndroidScenarioRepository repository,
        ISimulationEngine engine,
        IScenarioValidator validator,
        ScenarioJsonSerializer json,
        IUserFileService files,
        IUserInteractionService ui,
        IAndroidSettingsService settings)
    {
        _repository = repository;
        _engine = engine;
        _validator = validator;
        _json = json;
        _files = files;
        _ui = ui;
        _settings = settings;
    }

    public async Task InitializeAsync()
    {
        if (_initialized) return;
        _initialized = true;
        await RunAsync(async () =>
        {
            await _repository.InitializeAsync();
            await RefreshSavedScenariosAsync();
            var scenario = (_settings.LastScenarioId is { } id ? SavedScenarios.FirstOrDefault(x => x.Id == id) : null)
                           ?? SavedScenarios.FirstOrDefault()
                           ?? CreateDefaultScenario();
            Scenario.Load(scenario);
            SelectedSavedScenario = SavedScenarios.FirstOrDefault(x => x.Id == scenario.Id);
            Result = await _repository.GetLatestResultAsync(scenario.Id);
            ApplyDailyFilter();
            SelectedTheme = _settings.Theme;
            SmoothCharts = _settings.SmoothCharts;
            ApplyTheme(SelectedTheme);
            NotifyScenarioCounts();
            StatusMessage = SavedScenarios.Count == 0 ? "已创建本地默认方案" : $"已加载 {SavedScenarios.Count} 个本地方案";
        });
    }

    [RelayCommand]
    private async Task CalculateAsync()
    {
        if (!Scenario.Validate())
        {
            await _ui.AlertAsync("输入有误", Scenario.ValidationMessage ?? "请检查方案参数。");
            return;
        }

        await RunAsync(async () =>
        {
            var model = Scenario.ToModel();
            _validator.ValidateAndThrow(model);
            var result = await Task.Run(() => _engine.Calculate(model));
            await _repository.SaveAsync(model);
            await _repository.SaveResultAsync(result);
            Result = result;
            _settings.LastScenarioId = model.Id;
            ApplyDailyFilter();
            await RefreshSavedScenariosAsync();
            StatusMessage = $"计算完成：{result.Summary.CalculationDays} 天，最终余额 {result.Summary.FinalBalance:N2}";
            await Shell.Current.GoToAsync("//results");
        });
    }

    [RelayCommand]
    private async Task SaveScenarioAsync()
    {
        if (!Scenario.Validate())
        {
            await _ui.AlertAsync("无法保存", Scenario.ValidationMessage ?? "请检查方案参数。");
            return;
        }
        await RunAsync(async () =>
        {
            var model = Scenario.ToModel();
            _validator.ValidateAndThrow(model);
            await _repository.SaveAsync(model);
            _settings.LastScenarioId = model.Id;
            await RefreshSavedScenariosAsync();
            StatusMessage = "方案已保存到本机 SQLite";
        });
    }

    [RelayCommand]
    private void NewScenario()
    {
        Scenario.Load(CreateDefaultScenario());
        Result = null;
        VisibleDailyRows.Clear();
        SelectedSavedScenario = null;
        NotifyScenarioCounts();
        StatusMessage = "已创建新方案，保存后写入数据库";
    }

    [RelayCommand]
    private async Task LoadSelectedScenarioAsync()
    {
        if (SelectedSavedScenario is null) return;
        Scenario.Load(SelectedSavedScenario);
        Result = await _repository.GetLatestResultAsync(SelectedSavedScenario.Id);
        _settings.LastScenarioId = SelectedSavedScenario.Id;
        ApplyDailyFilter();
        NotifyScenarioCounts();
        StatusMessage = $"已打开：{SelectedSavedScenario.Name}";
    }

    [RelayCommand]
    private void DuplicateScenario()
    {
        var clone = _json.Clone(Scenario.ToModel());
        Scenario.Load(clone);
        Result = null;
        VisibleDailyRows.Clear();
        SelectedSavedScenario = null;
        NotifyScenarioCounts();
        StatusMessage = "已复制方案，请保存副本";
    }

    [RelayCommand]
    private async Task DeleteScenarioAsync()
    {
        var id = Scenario.Id;
        if (!SavedScenarios.Any(x => x.Id == id))
        {
            NewScenario();
            return;
        }
        if (!await _ui.ConfirmAsync("删除方案", "方案及其最近计算结果将从本机删除，是否继续？", "删除", "取消")) return;
        await RunAsync(async () =>
        {
            await _repository.DeleteAsync(id);
            await RefreshSavedScenariosAsync();
            var next = SavedScenarios.FirstOrDefault() ?? CreateDefaultScenario();
            Scenario.Load(next);
            Result = SavedScenarios.Count > 0 ? await _repository.GetLatestResultAsync(next.Id) : null;
            ApplyDailyFilter();
            NotifyScenarioCounts();
            StatusMessage = "方案已删除";
        });
    }

    [RelayCommand]
    private async Task ExportJsonAsync() => await RunAsync(() => _files.ShareScenarioJsonAsync(Scenario.ToModel()));

    [RelayCommand]
    private async Task ImportJsonAsync()
    {
        await RunAsync(async () =>
        {
            var scenario = await _files.PickScenarioJsonAsync();
            if (scenario is null) { StatusMessage = "已取消导入"; return; }
            _validator.ValidateAndThrow(scenario);
            await _repository.SaveAsync(scenario);
            Scenario.Load(scenario);
            Result = null;
            ApplyDailyFilter();
            await RefreshSavedScenariosAsync();
            _settings.LastScenarioId = scenario.Id;
            NotifyScenarioCounts();
            StatusMessage = $"已导入：{scenario.Name}";
        });
    }

    [RelayCommand]
    private async Task ExportExcelAsync()
    {
        if (Result is null) { await _ui.AlertAsync("尚无结果", "请先执行计算，再导出 Excel。"); return; }
        await RunAsync(() => _files.ShareExcelAsync(Scenario.Name, Result));
    }

    [RelayCommand] private void AddRateStage() { Scenario.AddRateStageCommand.Execute(null); NotifyScenarioCounts(); }
    [RelayCommand] private void AddFundEvent() { Scenario.AddFundEventCommand.Execute(null); NotifyScenarioCounts(); }
    [RelayCommand] private void AddRecurringPlan() { Scenario.AddRecurringPlanCommand.Execute(null); NotifyScenarioCounts(); }
    [RelayCommand] private void AddSpecialEvent() { Scenario.AddSpecialEventCommand.Execute(null); NotifyScenarioCounts(); }
    [RelayCommand] private void DeleteRateStage(RateStageEditorViewModel item) { Scenario.SelectedRateStage = item; Scenario.DeleteRateStageCommand.Execute(null); NotifyScenarioCounts(); }
    [RelayCommand] private void DuplicateRateStage(RateStageEditorViewModel item) { Scenario.SelectedRateStage = item; Scenario.DuplicateRateStageCommand.Execute(null); NotifyScenarioCounts(); }
    [RelayCommand] private void DeleteFundEvent(FundEventEditorViewModel item) { Scenario.SelectedFundEvent = item; Scenario.DeleteFundEventCommand.Execute(null); NotifyScenarioCounts(); }
    [RelayCommand] private void DuplicateFundEvent(FundEventEditorViewModel item) { Scenario.SelectedFundEvent = item; Scenario.DuplicateFundEventCommand.Execute(null); NotifyScenarioCounts(); }
    [RelayCommand] private void DeleteRecurringPlan(RecurringPlanEditorViewModel item) { Scenario.SelectedRecurringPlan = item; Scenario.DeleteRecurringPlanCommand.Execute(null); NotifyScenarioCounts(); }
    [RelayCommand] private void DuplicateRecurringPlan(RecurringPlanEditorViewModel item) { Scenario.SelectedRecurringPlan = item; Scenario.DuplicateRecurringPlanCommand.Execute(null); NotifyScenarioCounts(); }
    [RelayCommand] private void DeleteSpecialEvent(SpecialEventEditorViewModel item) { Scenario.SelectedSpecialEvent = item; Scenario.DeleteSpecialEventCommand.Execute(null); NotifyScenarioCounts(); }
    [RelayCommand] private void DuplicateSpecialEvent(SpecialEventEditorViewModel item) { Scenario.SelectedSpecialEvent = item; Scenario.DuplicateSpecialEventCommand.Execute(null); NotifyScenarioCounts(); }

    partial void OnDailySearchTextChanged(string value) => ApplyDailyFilter();
    partial void OnDailyFilterChanged(string value) => ApplyDailyFilter();
    partial void OnSelectedThemeChanged(string value)
    {
        _settings.Theme = value;
        ApplyTheme(value);
    }
    partial void OnSmoothChartsChanged(bool value) => _settings.SmoothCharts = value;

    private void ApplyDailyFilter()
    {
        VisibleDailyRows.Clear();
        if (Result is null) return;
        var search = DailySearchText.Trim();
        foreach (var row in Result.DailyResults)
        {
            var category = DailyFilter switch
            {
                "仅盈利" => row.NetEarnings > 0,
                "仅亏损" => row.NetEarnings < 0,
                "有资金变化" => row.DepositAmount != 0 || row.WithdrawalAmount != 0,
                "有特殊事件" => row.SpecialAdjustment != 0 || row.Fee != 0 || row.Tax != 0 || row.EarningsPaused,
                _ => true
            };
            var keyword = string.IsNullOrEmpty(search) || row.Date.ToString("yyyy-MM-dd").Contains(search, StringComparison.OrdinalIgnoreCase)
                || (row.ActiveRateStageName?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false)
                || row.EventsSummary.Contains(search, StringComparison.OrdinalIgnoreCase);
            if (category && keyword) VisibleDailyRows.Add(row);
        }
    }

    private async Task RefreshSavedScenariosAsync()
    {
        var currentId = Scenario.Id;
        SavedScenarios.Clear();
        foreach (var scenario in await _repository.GetAllAsync()) SavedScenarios.Add(scenario);
        SelectedSavedScenario = SavedScenarios.FirstOrDefault(x => x.Id == currentId) ?? SavedScenarios.FirstOrDefault();
    }

    private async Task RunAsync(Func<Task> action)
    {
        if (IsBusy) return;
        try { IsBusy = true; await action(); }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
            await _ui.AlertAsync("操作失败", ex.Message);
        }
        finally { IsBusy = false; }
    }

    private void NotifyScenarioCounts()
    {
        OnPropertyChanged(nameof(RateStageCount));
        OnPropertyChanged(nameof(FundEventCount));
        OnPropertyChanged(nameof(SpecialEventCount));
    }

    private static void ApplyTheme(string theme)
    {
        if (Application.Current is null) return;
        Application.Current.UserAppTheme = theme switch { "浅色" => AppTheme.Light, "深色" => AppTheme.Dark, _ => AppTheme.Unspecified };
    }

    private static CalculationScenario CreateDefaultScenario()
    {
        var scenario = new CalculationScenario
        {
            Name = "我的复利方案", InitialPrincipal = 10_000m, Currency = "CNY",
            StartDate = DateTime.Today, EndDate = DateTime.Today.AddYears(1)
        };
        scenario.RateStages.Add(new RateStage
        {
            ScenarioId = scenario.Id, Name = "默认每日复利", StartDate = scenario.StartDate,
            EndDate = scenario.EndDate, RateType = InterestRateType.DailyPercentage, RateValue = 1m, IsEnabled = true
        });
        return scenario;
    }
}
