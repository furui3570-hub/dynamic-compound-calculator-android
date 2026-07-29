using System.Text.Json.Serialization;

namespace DynamicCompoundCalculator.Models;

/// <summary>发生在某一天的一次性追加或取出本金事件。</summary>
public sealed class FundEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid ScenarioId { get; set; }

    public DateTime Date { get; set; } = DateTime.Today;

    public FundChangeType Type { get; set; } = FundChangeType.Deposit;

    public decimal Amount { get; set; }

    public string Name { get; set; } = "资金事件";

    public string? Notes { get; set; }

    public bool IsEnabled { get; set; } = true;

    /// <summary>同一天内按此值从小到大执行。</summary>
    public int SortOrder { get; set; }

    [JsonIgnore]
    public CalculationScenario? Scenario { get; set; }
}
