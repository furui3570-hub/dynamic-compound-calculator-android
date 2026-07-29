using System.Text.Json.Serialization;

namespace DynamicCompoundCalculator.Models;

/// <summary>一段互不重叠的收益规则。</summary>
public sealed class RateStage
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid ScenarioId { get; set; }

    public string Name { get; set; } = "复利阶段";

    public DateTime StartDate { get; set; } = DateTime.Today;

    public DateTime EndDate { get; set; } = DateTime.Today;

    public InterestRateType RateType { get; set; } = InterestRateType.DailyPercentage;

    /// <summary>
    /// 百分比类型填写百分数（1 表示 1%）；固定倍数填写倍数；固定金额填写金额。
    /// nullable 使 UI/JSON 能区分“未输入”和合法的 0。
    /// </summary>
    public decimal? RateValue { get; set; } = 1m;

    /// <summary>仅 EveryNDaysPercentage 使用。</summary>
    public int IntervalDays { get; set; } = 1;

    public bool IsEnabled { get; set; } = true;

    public string? Notes { get; set; }

    [JsonIgnore]
    public CalculationScenario? Scenario { get; set; }
}
