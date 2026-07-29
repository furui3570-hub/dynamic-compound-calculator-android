using CommunityToolkit.Mvvm.ComponentModel;
using DynamicCompoundCalculator.Models;

namespace DynamicCompoundCalculator.ViewModels;

public sealed record EnumOption<T>(T Value, string Display) where T : struct, Enum;

public static class UiOptions
{
    public static IReadOnlyList<EnumOption<InterestRateType>> InterestRateTypes { get; } =
    [
        new(InterestRateType.DailyPercentage, "每日百分比"),
        new(InterestRateType.WeeklyPercentage, "每周复利"),
        new(InterestRateType.MonthlyPercentage, "每月复利"),
        new(InterestRateType.AnnualPercentage, "每年复利"),
        new(InterestRateType.EveryNDaysPercentage, "每 N 天复利"),
        new(InterestRateType.FixedMultiplier, "固定倍数"),
        new(InterestRateType.FixedAmount, "固定金额变化")
    ];

    public static IReadOnlyList<EnumOption<FundChangeType>> FundChangeTypes { get; } =
    [
        new(FundChangeType.Deposit, "追加本金"),
        new(FundChangeType.Withdrawal, "取出本金")
    ];

    public static IReadOnlyList<EnumOption<RecurrenceType>> RecurrenceTypes { get; } =
    [
        new(RecurrenceType.Daily, "每天"),
        new(RecurrenceType.Weekly, "每周"),
        new(RecurrenceType.Monthly, "每月"),
        new(RecurrenceType.EveryNDays, "每隔 N 天")
    ];

    public static IReadOnlyList<EnumOption<SpecialEventType>> SpecialEventTypes { get; } =
    [
        new(SpecialEventType.PauseEarnings, "暂停收益"),
        new(SpecialEventType.ManualGain, "手动收益"),
        new(SpecialEventType.ManualLoss, "手动亏损"),
        new(SpecialEventType.OverrideBalance, "覆盖余额"),
        new(SpecialEventType.Fee, "手续费"),
        new(SpecialEventType.Tax, "税费")
    ];

    public static IReadOnlyList<EnumOption<ChargeMethod>> ChargeMethods { get; } =
    [
        new(ChargeMethod.FixedAmount, "固定金额"),
        new(ChargeMethod.ProfitPercentage, "按收益比例"),
        new(ChargeMethod.BalancePercentage, "按余额比例")
    ];

    public static IReadOnlyList<EnumOption<DayOfWeek>> WeekDays { get; } =
    [
        new(DayOfWeek.Sunday, "周日"), new(DayOfWeek.Monday, "周一"), new(DayOfWeek.Tuesday, "周二"),
        new(DayOfWeek.Wednesday, "周三"), new(DayOfWeek.Thursday, "周四"),
        new(DayOfWeek.Friday, "周五"), new(DayOfWeek.Saturday, "周六")
    ];
}

public partial class RateStageEditorViewModel : ObservableObject
{
    public Guid Id { get; set; } = Guid.NewGuid();

    [ObservableProperty] private string _name = "复利阶段";
    [ObservableProperty] private DateTime _startDate = DateTime.Today;
    [ObservableProperty] private DateTime _endDate = DateTime.Today.AddMonths(1);
    [ObservableProperty] private InterestRateType _rateType = InterestRateType.DailyPercentage;
    [ObservableProperty] private decimal? _rateValue = 1m;
    [ObservableProperty] private int _intervalDays = 1;
    [ObservableProperty] private bool _isEnabled = true;
    [ObservableProperty] private string? _notes;

    public RateStage ToModel(Guid scenarioId) => new()
    {
        Id = Id,
        ScenarioId = scenarioId,
        Name = Name,
        StartDate = StartDate.Date,
        EndDate = EndDate.Date,
        RateType = RateType,
        RateValue = RateValue,
        IntervalDays = IntervalDays,
        IsEnabled = IsEnabled,
        Notes = Notes
    };

    public static RateStageEditorViewModel FromModel(RateStage item) => new()
    {
        Id = item.Id,
        Name = item.Name,
        StartDate = item.StartDate,
        EndDate = item.EndDate,
        RateType = item.RateType,
        RateValue = item.RateValue,
        IntervalDays = item.IntervalDays,
        IsEnabled = item.IsEnabled,
        Notes = item.Notes
    };

    public RateStageEditorViewModel Copy() => new()
    {
        Name = $"{Name} - 副本",
        StartDate = StartDate,
        EndDate = EndDate,
        RateType = RateType,
        RateValue = RateValue,
        IntervalDays = IntervalDays,
        IsEnabled = IsEnabled,
        Notes = Notes
    };
}

public partial class FundEventEditorViewModel : ObservableObject
{
    public Guid Id { get; set; } = Guid.NewGuid();

    [ObservableProperty] private string _name = "资金事件";
    [ObservableProperty] private DateTime _date = DateTime.Today;
    [ObservableProperty] private FundChangeType _type = FundChangeType.Deposit;
    [ObservableProperty] private decimal _amount;
    [ObservableProperty] private bool _isEnabled = true;
    [ObservableProperty] private string? _notes;
    [ObservableProperty] private int _sortOrder;

    public FundEvent ToModel(Guid scenarioId) => new()
    {
        Id = Id,
        ScenarioId = scenarioId,
        Name = Name,
        Date = Date.Date,
        Type = Type,
        Amount = Amount,
        IsEnabled = IsEnabled,
        Notes = Notes,
        SortOrder = SortOrder
    };

    public static FundEventEditorViewModel FromModel(FundEvent item) => new()
    {
        Id = item.Id,
        Name = item.Name,
        Date = item.Date,
        Type = item.Type,
        Amount = item.Amount,
        IsEnabled = item.IsEnabled,
        Notes = item.Notes,
        SortOrder = item.SortOrder
    };

    public FundEventEditorViewModel Copy() => new()
    {
        Name = $"{Name} - 副本",
        Date = Date,
        Type = Type,
        Amount = Amount,
        IsEnabled = IsEnabled,
        Notes = Notes,
        SortOrder = SortOrder
    };
}

public partial class RecurringPlanEditorViewModel : ObservableObject
{
    public Guid Id { get; set; } = Guid.NewGuid();

    [ObservableProperty] private string _name = "定期投入计划";
    [ObservableProperty] private FundChangeType _type = FundChangeType.Deposit;
    [ObservableProperty] private decimal _amount = 100m;
    [ObservableProperty] private DateTime _startDate = DateTime.Today;
    [ObservableProperty] private DateTime _endDate = DateTime.Today.AddMonths(1);
    [ObservableProperty] private RecurrenceType _recurrenceType = RecurrenceType.Daily;
    [ObservableProperty] private int _intervalDays = 1;
    [ObservableProperty] private DayOfWeek? _weeklyDay;
    [ObservableProperty] private int? _monthlyDay;
    [ObservableProperty] private bool _isEnabled = true;
    [ObservableProperty] private string? _notes;
    [ObservableProperty] private int _sortOrder;

    public RecurringFundPlan ToModel(Guid scenarioId) => new()
    {
        Id = Id,
        ScenarioId = scenarioId,
        Name = Name,
        Type = Type,
        Amount = Amount,
        StartDate = StartDate.Date,
        EndDate = EndDate.Date,
        RecurrenceType = RecurrenceType,
        IntervalDays = IntervalDays,
        WeeklyDay = WeeklyDay,
        MonthlyDay = MonthlyDay,
        IsEnabled = IsEnabled,
        Notes = Notes,
        SortOrder = SortOrder
    };

    public static RecurringPlanEditorViewModel FromModel(RecurringFundPlan item) => new()
    {
        Id = item.Id,
        Name = item.Name,
        Type = item.Type,
        Amount = item.Amount,
        StartDate = item.StartDate,
        EndDate = item.EndDate,
        RecurrenceType = item.RecurrenceType,
        IntervalDays = item.IntervalDays,
        WeeklyDay = item.WeeklyDay,
        MonthlyDay = item.MonthlyDay,
        IsEnabled = item.IsEnabled,
        Notes = item.Notes,
        SortOrder = item.SortOrder
    };

    public RecurringPlanEditorViewModel Copy() => new()
    {
        Name = $"{Name} - 副本",
        Type = Type,
        Amount = Amount,
        StartDate = StartDate,
        EndDate = EndDate,
        RecurrenceType = RecurrenceType,
        IntervalDays = IntervalDays,
        WeeklyDay = WeeklyDay,
        MonthlyDay = MonthlyDay,
        IsEnabled = IsEnabled,
        Notes = Notes,
        SortOrder = SortOrder
    };
}

public partial class SpecialEventEditorViewModel : ObservableObject
{
    public Guid Id { get; set; } = Guid.NewGuid();

    [ObservableProperty] private string _name = "特殊事件";
    [ObservableProperty] private SpecialEventType _type = SpecialEventType.PauseEarnings;
    [ObservableProperty] private DateTime _startDate = DateTime.Today;
    [ObservableProperty] private DateTime _endDate = DateTime.Today;
    [ObservableProperty] private decimal? _amount;
    [ObservableProperty] private decimal? _rate;
    [ObservableProperty] private ChargeMethod _chargeMethod = ChargeMethod.FixedAmount;
    [ObservableProperty] private bool _isEnabled = true;
    [ObservableProperty] private string? _notes;
    [ObservableProperty] private int _sortOrder;

    public SpecialEvent ToModel(Guid scenarioId) => new()
    {
        Id = Id,
        ScenarioId = scenarioId,
        Name = Name,
        Type = Type,
        StartDate = StartDate.Date,
        EndDate = EndDate.Date,
        Amount = Amount,
        Rate = Rate,
        ChargeMethod = ChargeMethod,
        IsEnabled = IsEnabled,
        Notes = Notes,
        SortOrder = SortOrder
    };

    public static SpecialEventEditorViewModel FromModel(SpecialEvent item) => new()
    {
        Id = item.Id,
        Name = item.Name,
        Type = item.Type,
        StartDate = item.StartDate,
        EndDate = item.EndDate,
        Amount = item.Amount,
        Rate = item.Rate,
        ChargeMethod = item.ChargeMethod,
        IsEnabled = item.IsEnabled,
        Notes = item.Notes,
        SortOrder = item.SortOrder
    };

    public SpecialEventEditorViewModel Copy() => new()
    {
        Name = $"{Name} - 副本",
        Type = Type,
        StartDate = StartDate,
        EndDate = EndDate,
        Amount = Amount,
        Rate = Rate,
        ChargeMethod = ChargeMethod,
        IsEnabled = IsEnabled,
        Notes = Notes,
        SortOrder = SortOrder
    };
}
