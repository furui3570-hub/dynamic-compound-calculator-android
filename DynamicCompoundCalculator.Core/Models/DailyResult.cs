namespace DynamicCompoundCalculator.Models;

/// <summary>每日模拟流水，也是明细表和图表的统一数据源。</summary>
public sealed class DailyResult
{
    public DateTime Date { get; set; }

    public decimal StartingBalance { get; set; }

    public decimal DepositAmount { get; set; }

    public decimal WithdrawalAmount { get; set; }

    /// <summary>实际触发的百分比、倍数或固定金额原值；未触发为 null。</summary>
    public decimal? AppliedRateValue { get; set; }

    public InterestRateType? AppliedRateType { get; set; }

    public string? ActiveRateStageName { get; set; }

    /// <summary>规则产生、尚未扣费税的收益。</summary>
    public decimal GrossEarnings { get; set; }

    public decimal Fee { get; set; }

    public decimal Tax { get; set; }

    /// <summary>手动收益、手动亏损或覆盖余额产生的差额。</summary>
    public decimal SpecialAdjustment { get; set; }

    /// <summary>剔除本金追加/取出后的当日净损益。</summary>
    public decimal NetEarnings { get; set; }

    public decimal EndingBalance { get; set; }

    public decimal CumulativeContributions { get; set; }

    public decimal CumulativeWithdrawals { get; set; }

    public decimal ActualInvestedPrincipal { get; set; }

    public decimal CumulativeProfit { get; set; }

    /// <summary>距离历史最高余额的回撤比例，范围通常为 0~1。</summary>
    public decimal DrawdownRate { get; set; }

    public bool EarningsPaused { get; set; }

    public string EventsSummary { get; set; } = string.Empty;
}
