using System.Collections.ObjectModel;
using System.Globalization;
using DynamicCompoundCalculator.Models;
using DynamicCompoundCalculator.Services.Validation;

namespace DynamicCompoundCalculator.Services.Simulation;

/// <summary>
/// 使用 decimal 和真实日历逐日推进的模拟引擎。
/// 当天顺序：期初余额 → 本金变化 → 收益 → 手续费/税费 → 其他特殊事件 → 期末余额。
/// </summary>
public sealed class SimulationEngine : ISimulationEngine
{
    private readonly IScenarioValidator _validator;

    public SimulationEngine()
        : this(new ScenarioValidator())
    {
    }

    public SimulationEngine(IScenarioValidator validator)
    {
        _validator = validator ?? throw new ArgumentNullException(nameof(validator));
    }

    public SimulationResult Calculate(CalculationScenario scenario, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scenario);
        _validator.ValidateAndThrow(scenario);

        var scenarioStart = scenario.StartDate.Date;
        var scenarioEnd = scenario.EndDate.Date;
        var enabledStages = scenario.RateStages
            .Where(stage => stage.IsEnabled)
            .OrderBy(stage => stage.StartDate.Date)
            .ToArray();
        var oneTimeEvents = scenario.FundEvents
            .Where(item => item.IsEnabled)
            .GroupBy(item => item.Date.Date)
            .ToDictionary(group => group.Key, group => group.ToArray());
        var recurringPlans = scenario.RecurringFundPlans.Where(item => item.IsEnabled).ToArray();
        var specialEvents = scenario.SpecialEvents.Where(item => item.IsEnabled).ToArray();

        var dailyResults = new ObservableCollection<DailyResult>();
        var balance = scenario.InitialPrincipal;
        var cumulativeContributions = 0m;
        var cumulativeWithdrawals = 0m;
        var historicalPeak = scenario.InitialPrincipal;

        var date = scenarioStart;
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                var day = CalculateDay(
                    scenario,
                    date,
                    balance,
                    cumulativeContributions,
                    cumulativeWithdrawals,
                    historicalPeak,
                    enabledStages,
                    oneTimeEvents,
                    recurringPlans,
                    specialEvents);

                dailyResults.Add(day);
                balance = day.EndingBalance;
                cumulativeContributions = day.CumulativeContributions;
                cumulativeWithdrawals = day.CumulativeWithdrawals;
                if (balance > historicalPeak)
                {
                    historicalPeak = balance;
                }
            }
            catch (SimulationCalculationException)
            {
                throw;
            }
            catch (OverflowException exception)
            {
                throw new SimulationCalculationException(
                    date,
                    "金额超出 decimal 可表示范围，请缩短计算周期、降低利率/倍数或减少初始金额。",
                    exception);
            }

            if (date == scenarioEnd)
            {
                break;
            }

            date = date.AddDays(1);
        }

        SimulationSummary summary;
        try
        {
            summary = BuildSummary(scenario, dailyResults);
        }
        catch (OverflowException exception)
        {
            throw new SimulationCalculationException(
                scenarioEnd,
                "汇总金额或收益率超出 decimal 可表示范围，请调整方案参数。",
                exception);
        }

        return new SimulationResult
        {
            ScenarioId = scenario.Id,
            CalculatedAtUtc = DateTime.UtcNow,
            DailyResults = dailyResults,
            Summary = summary
        };
    }

    private static DailyResult CalculateDay(
        CalculationScenario scenario,
        DateTime date,
        decimal startingBalance,
        decimal previousContributions,
        decimal previousWithdrawals,
        decimal historicalPeak,
        IReadOnlyList<RateStage> enabledStages,
        IReadOnlyDictionary<DateTime, FundEvent[]> oneTimeEvents,
        IReadOnlyList<RecurringFundPlan> recurringPlans,
        IReadOnlyList<SpecialEvent> specialEvents)
    {
        var events = new List<string>();
        var balance = startingBalance;
        var depositAmount = 0m;
        var withdrawalAmount = 0m;

        var fundActions = GetFundActions(date, oneTimeEvents, recurringPlans);
        foreach (var action in fundActions)
        {
            if (action.Type == FundChangeType.Deposit)
            {
                balance = checked(balance + action.Amount);
                depositAmount = checked(depositAmount + action.Amount);
                events.Add($"追加本金“{action.Name}” {FormatAmount(action.Amount)}");
            }
            else
            {
                if (action.Amount > balance)
                {
                    throw new SimulationCalculationException(
                        date,
                        $"资金事件“{action.Name}”计划取出 {FormatAmount(action.Amount)}，但执行前余额仅为 {FormatAmount(balance)}，余额不足。");
                }

                balance = checked(balance - action.Amount);
                withdrawalAmount = checked(withdrawalAmount + action.Amount);
                events.Add($"取出本金“{action.Name}” {FormatAmount(action.Amount)}");
            }
        }

        var activeSpecialEvents = specialEvents
            .Where(item => date >= item.StartDate.Date && date <= item.EndDate.Date)
            .OrderBy(item => item.SortOrder)
            .ThenBy(item => item.Id)
            .ToArray();
        var earningsPaused = activeSpecialEvents.Any(item => item.Type == SpecialEventType.PauseEarnings);
        if (earningsPaused)
        {
            var pauseNames = activeSpecialEvents
                .Where(item => item.Type == SpecialEventType.PauseEarnings)
                .Select(item => item.Name);
            events.Add($"暂停收益：{string.Join("、", pauseNames)}");
        }

        var activeStage = enabledStages.FirstOrDefault(stage => date >= stage.StartDate.Date && date <= stage.EndDate.Date);
        decimal? appliedRateValue = null;
        InterestRateType? appliedRateType = null;
        var grossEarnings = 0m;

        if (!earningsPaused && activeStage is not null && ShouldApplyRate(activeStage, date))
        {
            appliedRateValue = activeStage.RateValue!.Value;
            appliedRateType = activeStage.RateType;
            grossEarnings = CalculateRateEarnings(balance, activeStage);
            balance = checked(balance + grossEarnings);
            events.Add($"应用“{activeStage.Name}”，收益 {FormatSignedAmount(grossEarnings)}");
        }

        // 费税以收益计算后的余额为基准，多个同类比例费用均基于同一余额，避免顺序改变结果。
        var balanceBeforeCharges = balance;
        var fee = 0m;
        var tax = 0m;
        foreach (var chargeEvent in activeSpecialEvents.Where(item => item.Type is SpecialEventType.Fee or SpecialEventType.Tax))
        {
            var charge = CalculateCharge(chargeEvent, grossEarnings, balanceBeforeCharges);
            balance = checked(balance - charge);
            if (chargeEvent.Type == SpecialEventType.Fee)
            {
                fee = checked(fee + charge);
                events.Add($"手续费“{chargeEvent.Name}” -{FormatAmount(charge)}");
            }
            else
            {
                tax = checked(tax + charge);
                events.Add($"税费“{chargeEvent.Name}” -{FormatAmount(charge)}");
            }
        }

        var specialAdjustment = 0m;
        foreach (var specialEvent in activeSpecialEvents.Where(item => item.Type is SpecialEventType.ManualGain or SpecialEventType.ManualLoss or SpecialEventType.OverrideBalance))
        {
            switch (specialEvent.Type)
            {
                case SpecialEventType.ManualGain:
                    balance = checked(balance + specialEvent.Amount!.Value);
                    specialAdjustment = checked(specialAdjustment + specialEvent.Amount.Value);
                    events.Add($"手动收益“{specialEvent.Name}” +{FormatAmount(specialEvent.Amount.Value)}");
                    break;
                case SpecialEventType.ManualLoss:
                    balance = checked(balance - specialEvent.Amount!.Value);
                    specialAdjustment = checked(specialAdjustment - specialEvent.Amount.Value);
                    events.Add($"手动亏损“{specialEvent.Name}” -{FormatAmount(specialEvent.Amount.Value)}");
                    break;
                case SpecialEventType.OverrideBalance:
                    var adjustment = checked(specialEvent.Amount!.Value - balance);
                    balance = specialEvent.Amount.Value;
                    specialAdjustment = checked(specialAdjustment + adjustment);
                    events.Add($"覆盖余额“{specialEvent.Name}” → {FormatAmount(balance)}");
                    break;
            }
        }

        var cumulativeContributions = checked(previousContributions + depositAmount);
        var cumulativeWithdrawals = checked(previousWithdrawals + withdrawalAmount);
        var actualInvestedPrincipal = checked(scenario.InitialPrincipal + cumulativeContributions - cumulativeWithdrawals);
        var cumulativeProfit = checked(balance - actualInvestedPrincipal);
        var netEarnings = checked(balance - startingBalance - depositAmount + withdrawalAmount);
        var currentPeak = Math.Max(historicalPeak, balance);
        // 写成 1 - 当前值/峰值，避免峰值很大且余额为负时中间差值溢出。
        var drawdown = currentPeak > 0m ? checked(1m - (balance / currentPeak)) : 0m;

        return new DailyResult
        {
            Date = date,
            StartingBalance = startingBalance,
            DepositAmount = depositAmount,
            WithdrawalAmount = withdrawalAmount,
            AppliedRateValue = appliedRateValue,
            AppliedRateType = appliedRateType,
            ActiveRateStageName = activeStage?.Name,
            GrossEarnings = grossEarnings,
            Fee = fee,
            Tax = tax,
            SpecialAdjustment = specialAdjustment,
            NetEarnings = netEarnings,
            EndingBalance = balance,
            CumulativeContributions = cumulativeContributions,
            CumulativeWithdrawals = cumulativeWithdrawals,
            ActualInvestedPrincipal = actualInvestedPrincipal,
            CumulativeProfit = cumulativeProfit,
            DrawdownRate = drawdown,
            EarningsPaused = earningsPaused,
            EventsSummary = string.Join("；", events)
        };
    }

    private static IReadOnlyList<FundAction> GetFundActions(
        DateTime date,
        IReadOnlyDictionary<DateTime, FundEvent[]> oneTimeEvents,
        IReadOnlyList<RecurringFundPlan> recurringPlans)
    {
        var actions = new List<FundAction>();
        if (oneTimeEvents.TryGetValue(date, out var dayEvents))
        {
            actions.AddRange(dayEvents.Select(item => new FundAction(item.Type, item.Amount, item.Name, item.SortOrder, item.Id)));
        }

        actions.AddRange(
            recurringPlans
                .Where(plan => OccursOn(plan, date))
                .Select(plan => new FundAction(plan.Type, plan.Amount, plan.Name, plan.SortOrder, plan.Id)));

        return actions
            .OrderBy(action => action.SortOrder)
            // 未显式设置顺序时先入金再出金，避免 Guid 顺序造成结果不确定。
            .ThenBy(action => action.Type == FundChangeType.Deposit ? 0 : 1)
            .ThenBy(action => action.SourceId)
            .ToArray();
    }

    private static bool OccursOn(RecurringFundPlan plan, DateTime date)
    {
        var day = date.Date;
        var start = plan.StartDate.Date;
        if (day < start || day > plan.EndDate.Date)
        {
            return false;
        }

        return plan.RecurrenceType switch
        {
            RecurrenceType.Daily => true,
            RecurrenceType.EveryNDays => (day - start).Days % plan.IntervalDays == 0,
            RecurrenceType.Weekly => day.DayOfWeek == (plan.WeeklyDay ?? start.DayOfWeek),
            RecurrenceType.Monthly => day.Day == Math.Min(plan.MonthlyDay ?? start.Day, DateTime.DaysInMonth(day.Year, day.Month)),
            _ => false
        };
    }

    private static bool ShouldApplyRate(RateStage stage, DateTime date)
    {
        var day = date.Date;
        var start = stage.StartDate.Date;
        var inclusiveDayNumber = (day - start).Days + 1;

        return stage.RateType switch
        {
            InterestRateType.DailyPercentage => true,
            InterestRateType.FixedMultiplier => true,
            InterestRateType.FixedAmount => true,
            InterestRateType.WeeklyPercentage => inclusiveDayNumber % 7 == 0,
            InterestRateType.EveryNDaysPercentage => inclusiveDayNumber % stage.IntervalDays == 0,
            InterestRateType.MonthlyPercentage => IsMonthlyAnniversary(start, day),
            InterestRateType.AnnualPercentage => IsAnnualAnniversary(start, day),
            _ => false
        };
    }

    private static bool IsMonthlyAnniversary(DateTime start, DateTime day)
    {
        var elapsedMonths = checked(((day.Year - start.Year) * 12) + day.Month - start.Month);
        return elapsedMonths >= 1 && start.AddMonths(elapsedMonths) == day;
    }

    private static bool IsAnnualAnniversary(DateTime start, DateTime day)
    {
        var elapsedYears = day.Year - start.Year;
        return elapsedYears >= 1 && start.AddYears(elapsedYears) == day;
    }

    private static decimal CalculateRateEarnings(decimal balance, RateStage stage)
    {
        var value = stage.RateValue!.Value;
        return stage.RateType switch
        {
            InterestRateType.FixedMultiplier => checked((balance * value) - balance),
            InterestRateType.FixedAmount => value,
            // 先归一化百分比，避免最终结果本可表示时，中间乘积提前溢出。
            _ => checked(balance * (value / 100m))
        };
    }

    private static decimal CalculateCharge(SpecialEvent chargeEvent, decimal grossEarnings, decimal balanceBeforeCharges)
    {
        return chargeEvent.ChargeMethod switch
        {
            ChargeMethod.FixedAmount => chargeEvent.Amount!.Value,
            ChargeMethod.ProfitPercentage => checked(Math.Max(grossEarnings, 0m) * (chargeEvent.Rate!.Value / 100m)),
            ChargeMethod.BalancePercentage => checked(Math.Max(balanceBeforeCharges, 0m) * (chargeEvent.Rate!.Value / 100m)),
            _ => 0m
        };
    }

    private static SimulationSummary BuildSummary(CalculationScenario scenario, IReadOnlyList<DailyResult> days)
    {
        var finalBalance = days[^1].EndingBalance;
        var contributions = days[^1].CumulativeContributions;
        var withdrawals = days[^1].CumulativeWithdrawals;
        var actualInvestedPrincipal = checked(scenario.InitialPrincipal + contributions - withdrawals);
        var totalProfit = checked(finalBalance - actualInvestedPrincipal);
        var totalReturnRate = actualInvestedPrincipal > 0m ? checked(totalProfit / actualInvestedPrincipal) : 0m;
        var averageDailyProfit = checked(totalProfit / days.Count);
        var maximumDailyProfit = days.Max(day => day.NetEarnings);
        if (maximumDailyProfit < 0m)
        {
            maximumDailyProfit = 0m;
        }

        var maximumDailyLoss = days.Min(day => day.NetEarnings);
        if (maximumDailyLoss > 0m)
        {
            maximumDailyLoss = 0m;
        }

        var maximumDrawdown = days.Max(day => day.DrawdownRate);
        return new SimulationSummary
        {
            InitialPrincipal = scenario.InitialPrincipal,
            FinalBalance = finalBalance,
            TotalProfit = totalProfit,
            TotalReturnRate = totalReturnRate,
            TotalContributions = contributions,
            TotalWithdrawals = withdrawals,
            ActualInvestedPrincipal = actualInvestedPrincipal,
            CalculationDays = days.Count,
            AverageDailyProfit = averageDailyProfit,
            MaximumDailyProfit = maximumDailyProfit,
            MaximumDailyLoss = maximumDailyLoss,
            MaximumDrawdown = maximumDrawdown,
            TextSummary = BuildTextSummary(
                scenario,
                days.Count,
                finalBalance,
                contributions,
                withdrawals,
                totalProfit,
                totalReturnRate)
        };
    }

    private static string BuildTextSummary(
        CalculationScenario scenario,
        int calculationDays,
        decimal finalBalance,
        decimal contributions,
        decimal withdrawals,
        decimal totalProfit,
        decimal totalReturnRate)
    {
        return $"初始本金 {FormatAmount(scenario.InitialPrincipal)} {scenario.Currency}。\n\n" +
               $"期间追加资金 {FormatAmount(contributions)} {scenario.Currency}，取出资金 {FormatAmount(withdrawals)} {scenario.Currency}。\n\n" +
               $"经过 {calculationDays} 天模拟，最终余额 {FormatAmount(finalBalance)} {scenario.Currency}。\n\n" +
               $"累计净收益 {FormatSignedAmount(totalProfit)} {scenario.Currency}，总收益率 {totalReturnRate * 100m:N2}%。";
    }

    private static string FormatAmount(decimal value) => value.ToString("N2", CultureInfo.GetCultureInfo("zh-CN"));

    private static string FormatSignedAmount(decimal value) => value >= 0m ? $"+{FormatAmount(value)}" : FormatAmount(value);

    private sealed record FundAction(FundChangeType Type, decimal Amount, string Name, int SortOrder, Guid SourceId);
}
