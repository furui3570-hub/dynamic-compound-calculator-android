using System.Text.Json.Serialization;

namespace DynamicCompoundCalculator.Models;

/// <summary>
/// 暂停收益、手动盈亏、覆盖余额、手续费或税费事件。
/// StartDate/EndDate 可表示连续多日；单日事件令两者相同。
/// </summary>
public sealed class SpecialEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid ScenarioId { get; set; }

    public string Name { get; set; } = "特殊事件";

    public SpecialEventType Type { get; set; } = SpecialEventType.PauseEarnings;

    public DateTime StartDate { get; set; } = DateTime.Today;

    public DateTime EndDate { get; set; } = DateTime.Today;

    /// <summary>固定手续费、手动盈亏、覆盖余额等使用。</summary>
    public decimal? Amount { get; set; }

    /// <summary>比例收费使用，填写百分数（如 10 表示 10%）。</summary>
    public decimal? Rate { get; set; }

    public ChargeMethod ChargeMethod { get; set; } = ChargeMethod.FixedAmount;

    public bool IsEnabled { get; set; } = true;

    public int SortOrder { get; set; }

    public string? Notes { get; set; }

    [JsonIgnore]
    public CalculationScenario? Scenario { get; set; }
}
