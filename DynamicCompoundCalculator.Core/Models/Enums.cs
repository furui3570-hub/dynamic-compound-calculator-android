namespace DynamicCompoundCalculator.Models;

/// <summary>复利/收益规则类型。</summary>
public enum InterestRateType
{
    DailyPercentage,
    WeeklyPercentage,
    MonthlyPercentage,
    AnnualPercentage,
    EveryNDaysPercentage,
    FixedMultiplier,
    FixedAmount
}

/// <summary>本金变化方向。</summary>
public enum FundChangeType
{
    Deposit,
    Withdrawal
}

/// <summary>定期资金计划的重复方式。</summary>
public enum RecurrenceType
{
    Daily,
    Weekly,
    Monthly,
    EveryNDays
}

/// <summary>特殊事件类型。</summary>
public enum SpecialEventType
{
    PauseEarnings,
    ManualGain,
    ManualLoss,
    OverrideBalance,
    Fee,
    Tax
}

/// <summary>手续费或税费的计算方式。</summary>
public enum ChargeMethod
{
    FixedAmount,
    ProfitPercentage,
    BalancePercentage
}
