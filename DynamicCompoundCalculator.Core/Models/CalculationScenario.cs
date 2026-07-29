using System.Collections.ObjectModel;

namespace DynamicCompoundCalculator.Models;

/// <summary>一个可保存、复制和执行的完整计算方案。</summary>
public sealed class CalculationScenario
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Name { get; set; } = "新建方案";

    public decimal InitialPrincipal { get; set; } = 10_000m;

    /// <summary>ISO 4217 货币代码，如 CNY、USD。</summary>
    public string Currency { get; set; } = "CNY";

    public DateTime StartDate { get; set; } = DateTime.Today;

    public DateTime EndDate { get; set; } = DateTime.Today.AddYears(1);

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    public ObservableCollection<RateStage> RateStages { get; set; } = [];

    public ObservableCollection<FundEvent> FundEvents { get; set; } = [];

    public ObservableCollection<RecurringFundPlan> RecurringFundPlans { get; set; } = [];

    public ObservableCollection<SpecialEvent> SpecialEvents { get; set; } = [];
}
