using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DynamicCompoundCalculator.Models;

namespace DynamicCompoundCalculator.ViewModels;

public partial class ScenarioEditorViewModel : ObservableObject
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public DateTime CreatedAtUtc { get; private set; } = DateTime.UtcNow;

    [ObservableProperty] private string _name = "我的复利方案";
    [ObservableProperty] private decimal _initialPrincipal = 10_000m;
    [ObservableProperty] private string _currency = "CNY";
    [ObservableProperty] private DateTime _startDate = new(2026, 1, 1);
    [ObservableProperty] private DateTime _endDate = new(2026, 12, 31);
    [ObservableProperty] private string? _validationMessage;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(DeleteRateStageCommand), nameof(DuplicateRateStageCommand))]
    private RateStageEditorViewModel? _selectedRateStage;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(DeleteFundEventCommand), nameof(DuplicateFundEventCommand))]
    private FundEventEditorViewModel? _selectedFundEvent;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(DeleteRecurringPlanCommand), nameof(DuplicateRecurringPlanCommand))]
    private RecurringPlanEditorViewModel? _selectedRecurringPlan;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(DeleteSpecialEventCommand), nameof(DuplicateSpecialEventCommand))]
    private SpecialEventEditorViewModel? _selectedSpecialEvent;

    public ObservableCollection<RateStageEditorViewModel> RateStages { get; } = [];
    public ObservableCollection<FundEventEditorViewModel> FundEvents { get; } = [];
    public ObservableCollection<RecurringPlanEditorViewModel> RecurringPlans { get; } = [];
    public ObservableCollection<SpecialEventEditorViewModel> SpecialEvents { get; } = [];

    public IReadOnlyList<string> Currencies { get; } = ["CNY", "USD", "EUR", "GBP", "JPY", "HKD"];
    public IReadOnlyList<EnumOption<InterestRateType>> RateTypeOptions => UiOptions.InterestRateTypes;
    public IReadOnlyList<EnumOption<FundChangeType>> FundTypeOptions => UiOptions.FundChangeTypes;
    public IReadOnlyList<EnumOption<RecurrenceType>> RecurrenceTypeOptions => UiOptions.RecurrenceTypes;
    public IReadOnlyList<EnumOption<SpecialEventType>> SpecialTypeOptions => UiOptions.SpecialEventTypes;
    public IReadOnlyList<EnumOption<ChargeMethod>> ChargeMethodOptions => UiOptions.ChargeMethods;
    public IReadOnlyList<DayOfWeek> WeekDays { get; } = Enum.GetValues<DayOfWeek>();
    public IReadOnlyList<EnumOption<DayOfWeek>> WeekDayOptions => UiOptions.WeekDays;

    public ScenarioEditorViewModel()
    {
        RateStages.Add(new RateStageEditorViewModel
        {
            Name = "默认每日复利",
            StartDate = StartDate,
            EndDate = EndDate,
            RateType = InterestRateType.DailyPercentage,
            RateValue = 1m
        });
    }

    [RelayCommand]
    private void AddRateStage()
    {
        var item = new RateStageEditorViewModel { StartDate = StartDate, EndDate = EndDate };
        RateStages.Add(item);
        SelectedRateStage = item;
    }

    [RelayCommand(CanExecute = nameof(HasSelectedRateStage))]
    private void DuplicateRateStage()
    {
        var copy = SelectedRateStage!.Copy();
        RateStages.Add(copy);
        SelectedRateStage = copy;
    }

    [RelayCommand(CanExecute = nameof(HasSelectedRateStage))]
    private void DeleteRateStage()
    {
        var index = RateStages.IndexOf(SelectedRateStage!);
        RateStages.Remove(SelectedRateStage!);
        SelectedRateStage = RateStages.Count == 0 ? null : RateStages[Math.Clamp(index, 0, RateStages.Count - 1)];
    }

    private bool HasSelectedRateStage() => SelectedRateStage is not null;

    [RelayCommand]
    private void AddFundEvent()
    {
        var item = new FundEventEditorViewModel { Date = StartDate };
        FundEvents.Add(item);
        SelectedFundEvent = item;
    }

    [RelayCommand(CanExecute = nameof(HasSelectedFundEvent))]
    private void DuplicateFundEvent()
    {
        var copy = SelectedFundEvent!.Copy();
        FundEvents.Add(copy);
        SelectedFundEvent = copy;
    }

    [RelayCommand(CanExecute = nameof(HasSelectedFundEvent))]
    private void DeleteFundEvent()
    {
        FundEvents.Remove(SelectedFundEvent!);
        SelectedFundEvent = null;
    }

    private bool HasSelectedFundEvent() => SelectedFundEvent is not null;

    [RelayCommand]
    private void AddRecurringPlan()
    {
        var item = new RecurringPlanEditorViewModel { StartDate = StartDate, EndDate = EndDate };
        RecurringPlans.Add(item);
        SelectedRecurringPlan = item;
    }

    [RelayCommand(CanExecute = nameof(HasSelectedRecurringPlan))]
    private void DuplicateRecurringPlan()
    {
        var copy = SelectedRecurringPlan!.Copy();
        RecurringPlans.Add(copy);
        SelectedRecurringPlan = copy;
    }

    [RelayCommand(CanExecute = nameof(HasSelectedRecurringPlan))]
    private void DeleteRecurringPlan()
    {
        RecurringPlans.Remove(SelectedRecurringPlan!);
        SelectedRecurringPlan = null;
    }

    private bool HasSelectedRecurringPlan() => SelectedRecurringPlan is not null;

    [RelayCommand]
    private void AddSpecialEvent()
    {
        var item = new SpecialEventEditorViewModel { StartDate = StartDate, EndDate = StartDate };
        SpecialEvents.Add(item);
        SelectedSpecialEvent = item;
    }

    [RelayCommand(CanExecute = nameof(HasSelectedSpecialEvent))]
    private void DuplicateSpecialEvent()
    {
        var copy = SelectedSpecialEvent!.Copy();
        SpecialEvents.Add(copy);
        SelectedSpecialEvent = copy;
    }

    [RelayCommand(CanExecute = nameof(HasSelectedSpecialEvent))]
    private void DeleteSpecialEvent()
    {
        SpecialEvents.Remove(SelectedSpecialEvent!);
        SelectedSpecialEvent = null;
    }

    private bool HasSelectedSpecialEvent() => SelectedSpecialEvent is not null;

    public bool Validate()
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(Name)) errors.Add("方案名称不能为空。 ");
        if (InitialPrincipal < 0) errors.Add("初始本金不能为负数。 ");
        if (EndDate.Date < StartDate.Date) errors.Add("方案结束日期不能早于开始日期。 ");

        foreach (var stage in RateStages.Where(item => item.IsEnabled))
        {
            if (string.IsNullOrWhiteSpace(stage.Name)) errors.Add("复利阶段名称不能为空。 ");
            if (stage.EndDate.Date < stage.StartDate.Date) errors.Add($"阶段“{stage.Name}”结束日期早于开始日期。 ");
            if (stage.RateValue is null) errors.Add($"阶段“{stage.Name}”未填写利率或数值。 ");
            if (stage.IntervalDays < 1) errors.Add($"阶段“{stage.Name}”的间隔天数必须大于 0。 ");
            if (stage.RateType == InterestRateType.FixedMultiplier && stage.RateValue <= 0)
                errors.Add($"阶段“{stage.Name}”的固定倍数必须大于 0。 ");
        }

        var enabledStages = RateStages.Where(item => item.IsEnabled).OrderBy(item => item.StartDate).ToList();
        for (var index = 1; index < enabledStages.Count; index++)
        {
            if (enabledStages[index].StartDate.Date <= enabledStages[index - 1].EndDate.Date)
                errors.Add($"阶段“{enabledStages[index - 1].Name}”与“{enabledStages[index].Name}”日期重叠。 ");
        }

        foreach (var plan in RecurringPlans.Where(item => item.IsEnabled))
        {
            if (plan.EndDate.Date < plan.StartDate.Date) errors.Add($"定期计划“{plan.Name}”结束日期早于开始日期。 ");
            if (plan.Amount < 0) errors.Add($"定期计划“{plan.Name}”金额不能为负数。 ");
            if (plan.IntervalDays < 1) errors.Add($"定期计划“{plan.Name}”间隔天数必须大于 0。 ");
        }

        foreach (var specialEvent in SpecialEvents.Where(item => item.IsEnabled))
        {
            if (specialEvent.EndDate.Date < specialEvent.StartDate.Date)
                errors.Add($"特殊事件“{specialEvent.Name}”结束日期早于开始日期。 ");
        }

        ValidationMessage = errors.Count == 0 ? null : string.Concat(errors);
        return errors.Count == 0;
    }

    [RelayCommand]
    private void ValidateInput() => Validate();

    public CalculationScenario ToModel()
    {
        var scenario = new CalculationScenario
        {
            Id = Id,
            Name = Name.Trim(),
            InitialPrincipal = InitialPrincipal,
            Currency = Currency,
            StartDate = StartDate.Date,
            EndDate = EndDate.Date,
            CreatedAtUtc = CreatedAtUtc,
            UpdatedAtUtc = DateTime.UtcNow
        };

        foreach (var item in RateStages) scenario.RateStages.Add(item.ToModel(Id));
        foreach (var item in FundEvents) scenario.FundEvents.Add(item.ToModel(Id));
        foreach (var item in RecurringPlans) scenario.RecurringFundPlans.Add(item.ToModel(Id));
        foreach (var item in SpecialEvents) scenario.SpecialEvents.Add(item.ToModel(Id));
        return scenario;
    }

    public void Load(CalculationScenario scenario)
    {
        Id = scenario.Id;
        CreatedAtUtc = scenario.CreatedAtUtc;
        Name = scenario.Name;
        InitialPrincipal = scenario.InitialPrincipal;
        Currency = scenario.Currency;
        StartDate = scenario.StartDate;
        EndDate = scenario.EndDate;

        RateStages.Clear();
        FundEvents.Clear();
        RecurringPlans.Clear();
        SpecialEvents.Clear();
        foreach (var item in scenario.RateStages) RateStages.Add(RateStageEditorViewModel.FromModel(item));
        foreach (var item in scenario.FundEvents) FundEvents.Add(FundEventEditorViewModel.FromModel(item));
        foreach (var item in scenario.RecurringFundPlans) RecurringPlans.Add(RecurringPlanEditorViewModel.FromModel(item));
        foreach (var item in scenario.SpecialEvents) SpecialEvents.Add(SpecialEventEditorViewModel.FromModel(item));
        ValidationMessage = null;
    }
}
