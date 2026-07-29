using System.Collections.ObjectModel;

namespace DynamicCompoundCalculator.Models;

public sealed class SimulationResult
{
    public Guid ScenarioId { get; set; }

    public DateTime CalculatedAtUtc { get; set; } = DateTime.UtcNow;

    public SimulationSummary Summary { get; set; } = new();

    public ObservableCollection<DailyResult> DailyResults { get; set; } = [];
}

/// <summary>结果页核心卡片及自动文字总结的数据。</summary>
public sealed class SimulationSummary
{
    public decimal InitialPrincipal { get; set; }

    public decimal FinalBalance { get; set; }

    public decimal TotalProfit { get; set; }

    /// <summary>总收益率，1 表示 100%。</summary>
    public decimal TotalReturnRate { get; set; }

    public decimal TotalContributions { get; set; }

    public decimal TotalWithdrawals { get; set; }

    public decimal ActualInvestedPrincipal { get; set; }

    public int CalculationDays { get; set; }

    public decimal AverageDailyProfit { get; set; }

    public decimal MaximumDailyProfit { get; set; }

    public decimal MaximumDailyLoss { get; set; }

    /// <summary>最大回撤比例，1 表示 100%。</summary>
    public decimal MaximumDrawdown { get; set; }

    public string TextSummary { get; set; } = string.Empty;
}
