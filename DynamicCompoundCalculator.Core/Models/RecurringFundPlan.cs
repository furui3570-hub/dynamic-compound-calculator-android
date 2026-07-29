using System.Text.Json.Serialization;

namespace DynamicCompoundCalculator.Models;

/// <summary>一段日期范围内的定期追加或取出计划。</summary>
public sealed class RecurringFundPlan
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid ScenarioId { get; set; }

    public string Name { get; set; } = "定期资金计划";

    public FundChangeType Type { get; set; } = FundChangeType.Deposit;

    public decimal Amount { get; set; }

    public DateTime StartDate { get; set; } = DateTime.Today;

    public DateTime EndDate { get; set; } = DateTime.Today;

    public RecurrenceType RecurrenceType { get; set; } = RecurrenceType.Daily;

    /// <summary>每隔 N 天使用；起始日视为第一次执行。</summary>
    public int IntervalDays { get; set; } = 1;

    /// <summary>每周计划使用；null 时沿用开始日期的星期。</summary>
    public DayOfWeek? WeeklyDay { get; set; }

    /// <summary>每月计划使用（1~31）；null 时沿用开始日期的日，短月自动取月末。</summary>
    public int? MonthlyDay { get; set; }

    public bool IsEnabled { get; set; } = true;

    public int SortOrder { get; set; }

    public string? Notes { get; set; }

    [JsonIgnore]
    public CalculationScenario? Scenario { get; set; }
}
