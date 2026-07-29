using DynamicCompoundCalculator.Models;
using DynamicCompoundCalculator.Services.Simulation;

namespace DynamicCompoundCalculator.Tests.Engine;

public sealed class SimulationEngineTests
{
    private readonly SimulationEngine _engine = new();

    [Fact]
    public void DailyOnePercent_ForThirtyDays_UsesDailyCompounding()
    {
        var scenario = CreateScenario(new DateTime(2026, 1, 1), 30, 10_000m);
        scenario.RateStages.Add(Stage(scenario, scenario.StartDate, scenario.EndDate, InterestRateType.DailyPercentage, 1m));

        var result = _engine.Calculate(scenario);

        Assert.Equal(30, result.Summary.CalculationDays);
        Assert.Equal(DecimalPow(1.01m, 30) * 10_000m, result.Summary.FinalBalance);
        Assert.Equal(10_000m, result.DailyResults[0].StartingBalance);
        Assert.Equal(100m, result.DailyResults[0].GrossEarnings);
    }

    [Fact]
    public void DepositOnTenthDay_IsAppliedBeforeThatDaysInterest()
    {
        var scenario = CreateScenario(new DateTime(2026, 1, 1), 30, 10_000m);
        scenario.RateStages.Add(Stage(scenario, scenario.StartDate, scenario.EndDate, InterestRateType.DailyPercentage, 1m));
        scenario.FundEvents.Add(new FundEvent
        {
            ScenarioId = scenario.Id,
            Name = "第十天追加",
            Date = scenario.StartDate.AddDays(9),
            Type = FundChangeType.Deposit,
            Amount = 5_000m
        });

        var result = _engine.Calculate(scenario);
        var expected = 10_000m;
        for (var day = 1; day <= 30; day++)
        {
            if (day == 10)
            {
                expected += 5_000m;
            }

            expected *= 1.01m;
        }

        Assert.Equal(expected, result.Summary.FinalBalance);
        Assert.Equal(5_000m, result.DailyResults[9].DepositAmount);
        Assert.Equal((result.DailyResults[9].StartingBalance + 5_000m) * 0.01m, result.DailyResults[9].GrossEarnings);
        Assert.Equal(5_000m, result.Summary.TotalContributions);
    }

    [Fact]
    public void DailyDepositPlan_ForTenDays_ExecutesTenTimes()
    {
        var scenario = CreateScenario(new DateTime(2026, 1, 1), 10, 10_000m);
        scenario.RecurringFundPlans.Add(new RecurringFundPlan
        {
            ScenarioId = scenario.Id,
            Name = "每天追加100",
            Type = FundChangeType.Deposit,
            Amount = 100m,
            StartDate = scenario.StartDate,
            EndDate = scenario.EndDate,
            RecurrenceType = RecurrenceType.Daily
        });

        var result = _engine.Calculate(scenario);

        Assert.All(result.DailyResults, day => Assert.Equal(100m, day.DepositAmount));
        Assert.Equal(1_000m, result.Summary.TotalContributions);
        Assert.Equal(11_000m, result.Summary.FinalBalance);
        Assert.Equal(0m, result.Summary.TotalProfit);
    }

    [Fact]
    public void TwoNonOverlappingRateStages_ApplyTheirOwnRates()
    {
        var scenario = CreateScenario(new DateTime(2026, 1, 1), 30, 10_000m);
        scenario.RateStages.Add(Stage(scenario, scenario.StartDate, scenario.StartDate.AddDays(9), InterestRateType.DailyPercentage, 1m, "前10天"));
        scenario.RateStages.Add(Stage(scenario, scenario.StartDate.AddDays(10), scenario.EndDate, InterestRateType.DailyPercentage, 0.5m, "后20天"));

        var result = _engine.Calculate(scenario);

        Assert.Equal(10_000m * DecimalPow(1.01m, 10) * DecimalPow(1.005m, 20), result.Summary.FinalBalance);
        Assert.Equal("前10天", result.DailyResults[9].ActiveRateStageName);
        Assert.Equal("后20天", result.DailyResults[10].ActiveRateStageName);
    }

    [Fact]
    public void NegativeRateStage_ProducesLoss()
    {
        var scenario = CreateScenario(new DateTime(2026, 1, 1), 10, 10_000m);
        scenario.RateStages.Add(Stage(scenario, scenario.StartDate, scenario.EndDate, InterestRateType.DailyPercentage, -1m));

        var result = _engine.Calculate(scenario);

        Assert.Equal(10_000m * DecimalPow(0.99m, 10), result.Summary.FinalBalance);
        Assert.True(result.Summary.TotalProfit < 0m);
        Assert.True(result.Summary.MaximumDailyLoss < 0m);
    }

    [Fact]
    public void ProfitPercentageFee_IsDeductedAfterInterest()
    {
        var scenario = CreateScenario(new DateTime(2026, 1, 1), 1, 10_000m);
        scenario.RateStages.Add(Stage(scenario, scenario.StartDate, scenario.EndDate, InterestRateType.DailyPercentage, 1m));
        scenario.SpecialEvents.Add(new SpecialEvent
        {
            ScenarioId = scenario.Id,
            Name = "收益手续费",
            Type = SpecialEventType.Fee,
            StartDate = scenario.StartDate,
            EndDate = scenario.EndDate,
            ChargeMethod = ChargeMethod.ProfitPercentage,
            Rate = 10m
        });

        var result = _engine.Calculate(scenario);

        Assert.Equal(100m, result.DailyResults[0].GrossEarnings);
        Assert.Equal(10m, result.DailyResults[0].Fee);
        Assert.Equal(10_090m, result.Summary.FinalBalance);
    }

    [Fact]
    public void ProfitPercentageTax_IsDeductedAfterInterest()
    {
        var scenario = CreateScenario(new DateTime(2026, 1, 1), 1, 10_000m);
        scenario.RateStages.Add(Stage(scenario, scenario.StartDate, scenario.EndDate, InterestRateType.DailyPercentage, 1m));
        scenario.SpecialEvents.Add(new SpecialEvent
        {
            ScenarioId = scenario.Id,
            Name = "收益税",
            Type = SpecialEventType.Tax,
            StartDate = scenario.StartDate,
            EndDate = scenario.EndDate,
            ChargeMethod = ChargeMethod.ProfitPercentage,
            Rate = 20m
        });

        var result = _engine.Calculate(scenario);

        Assert.Equal(20m, result.DailyResults[0].Tax);
        Assert.Equal(10_080m, result.Summary.FinalBalance);
    }

    [Fact]
    public void LeapYear_IncludesFebruaryTwentyNinth()
    {
        var scenario = CreateScenario(new DateTime(2024, 2, 28), 3, 1_000m);
        scenario.RateStages.Add(Stage(scenario, scenario.StartDate, scenario.EndDate, InterestRateType.FixedAmount, 100m));

        var result = _engine.Calculate(scenario);

        Assert.Equal(3, result.DailyResults.Count);
        Assert.Equal(new DateTime(2024, 2, 29), result.DailyResults[1].Date);
        Assert.Equal(1_300m, result.Summary.FinalBalance);
    }

    [Fact]
    public void CrossYear_RunsEveryCalendarDay()
    {
        var scenario = CreateScenario(new DateTime(2026, 12, 31), 2, 1_000m);
        scenario.RateStages.Add(Stage(scenario, scenario.StartDate, scenario.EndDate, InterestRateType.DailyPercentage, 10m));

        var result = _engine.Calculate(scenario);

        Assert.Equal(new DateTime(2027, 1, 1), result.DailyResults[1].Date);
        Assert.Equal(1_210m, result.Summary.FinalBalance);
    }

    [Fact]
    public void FixedMultiplier_OfOnePointOneEightFour_AppliesEveryDay()
    {
        var scenario = CreateScenario(new DateTime(2026, 1, 1), 3, 10_000m);
        scenario.RateStages.Add(Stage(scenario, scenario.StartDate, scenario.EndDate, InterestRateType.FixedMultiplier, 1.184m));

        var result = _engine.Calculate(scenario);

        Assert.Equal(10_000m * DecimalPow(1.184m, 3), result.Summary.FinalBalance);
        Assert.Equal(1_840m, result.DailyResults[0].GrossEarnings);
    }

    [Fact]
    public void PercentageCalculation_DoesNotOverflowFromAvoidableIntermediateProduct()
    {
        var principal = decimal.MaxValue / 4m;
        var scenario = CreateScenario(new DateTime(2026, 1, 1), 1, principal);
        scenario.RateStages.Add(Stage(scenario, scenario.StartDate, scenario.EndDate, InterestRateType.DailyPercentage, 100m));

        var result = _engine.Calculate(scenario);

        Assert.Equal(principal * 2m, result.Summary.FinalBalance);
        Assert.Equal(principal, result.DailyResults[0].GrossEarnings);
    }

    [Fact]
    public void SamePriorityFundEvents_DefaultToDepositBeforeWithdrawal()
    {
        var scenario = CreateScenario(new DateTime(2026, 1, 1), 1, 100m);
        scenario.FundEvents.Add(new FundEvent
        {
            ScenarioId = scenario.Id,
            Name = "先录入的取出",
            Date = scenario.StartDate,
            Type = FundChangeType.Withdrawal,
            Amount = 150m
        });
        scenario.FundEvents.Add(new FundEvent
        {
            ScenarioId = scenario.Id,
            Name = "同优先级追加",
            Date = scenario.StartDate,
            Type = FundChangeType.Deposit,
            Amount = 100m
        });

        var result = _engine.Calculate(scenario);

        Assert.Equal(50m, result.Summary.FinalBalance);
        Assert.Equal(100m, result.Summary.TotalContributions);
        Assert.Equal(150m, result.Summary.TotalWithdrawals);
        Assert.Equal(0m, result.Summary.TotalProfit);
    }

    [Fact]
    public void WeeklyAndEveryNDaysRates_ApplyAtCompletedIntervals()
    {
        var weekly = CreateScenario(new DateTime(2026, 1, 1), 14, 1_000m);
        weekly.RateStages.Add(Stage(weekly, weekly.StartDate, weekly.EndDate, InterestRateType.WeeklyPercentage, 10m));

        var everyThreeDays = CreateScenario(new DateTime(2026, 1, 1), 6, 1_000m);
        everyThreeDays.RateStages.Add(Stage(everyThreeDays, everyThreeDays.StartDate, everyThreeDays.EndDate, InterestRateType.EveryNDaysPercentage, 10m, intervalDays: 3));

        var weeklyResult = _engine.Calculate(weekly);
        var intervalResult = _engine.Calculate(everyThreeDays);

        Assert.Equal(1_210m, weeklyResult.Summary.FinalBalance);
        Assert.Null(weeklyResult.DailyResults[5].AppliedRateValue);
        Assert.Equal(10m, weeklyResult.DailyResults[6].AppliedRateValue);
        Assert.Equal(1_210m, intervalResult.Summary.FinalBalance);
        Assert.Equal(10m, intervalResult.DailyResults[2].AppliedRateValue);
        Assert.Equal(10m, intervalResult.DailyResults[5].AppliedRateValue);
    }

    [Fact]
    public void MonthlyRate_UsesCalendarAnniversaryAndClampsMonthEnd()
    {
        var scenario = CreateScenario(new DateTime(2026, 1, 31), new DateTime(2026, 3, 31), 1_000m);
        scenario.RateStages.Add(Stage(scenario, scenario.StartDate, scenario.EndDate, InterestRateType.MonthlyPercentage, 10m));

        var result = _engine.Calculate(scenario);

        Assert.Equal(1_210m, result.Summary.FinalBalance);
        Assert.Equal(10m, result.DailyResults.Single(day => day.Date == new DateTime(2026, 2, 28)).AppliedRateValue);
        Assert.Equal(10m, result.DailyResults.Single(day => day.Date == new DateTime(2026, 3, 31)).AppliedRateValue);
    }

    [Fact]
    public void AnnualRate_FromLeapDay_UsesFebruaryTwentyEighthNextYear()
    {
        var scenario = CreateScenario(new DateTime(2024, 2, 29), new DateTime(2025, 2, 28), 1_000m);
        scenario.RateStages.Add(Stage(scenario, scenario.StartDate, scenario.EndDate, InterestRateType.AnnualPercentage, 10m));

        var result = _engine.Calculate(scenario);

        Assert.Equal(1_100m, result.Summary.FinalBalance);
        Assert.Equal(10m, result.DailyResults[^1].AppliedRateValue);
    }

    [Fact]
    public void MonthlyDepositPlan_ClampsDayThirtyOneToMonthEnd()
    {
        var scenario = CreateScenario(new DateTime(2026, 1, 31), new DateTime(2026, 3, 31), 0m);
        scenario.RecurringFundPlans.Add(new RecurringFundPlan
        {
            ScenarioId = scenario.Id,
            Name = "月末追加",
            Type = FundChangeType.Deposit,
            Amount = 100m,
            StartDate = scenario.StartDate,
            EndDate = scenario.EndDate,
            RecurrenceType = RecurrenceType.Monthly,
            MonthlyDay = 31
        });

        var result = _engine.Calculate(scenario);

        Assert.Equal(300m, result.Summary.TotalContributions);
        Assert.Equal(100m, result.DailyResults.Single(day => day.Date == new DateTime(2026, 2, 28)).DepositAmount);
    }

    [Fact]
    public void PauseEarnings_SkipsRateButKeepsFundChanges()
    {
        var scenario = CreateScenario(new DateTime(2026, 1, 1), 2, 1_000m);
        scenario.RateStages.Add(Stage(scenario, scenario.StartDate, scenario.EndDate, InterestRateType.DailyPercentage, 10m));
        scenario.SpecialEvents.Add(new SpecialEvent
        {
            ScenarioId = scenario.Id,
            Name = "首日暂停",
            Type = SpecialEventType.PauseEarnings,
            StartDate = scenario.StartDate,
            EndDate = scenario.StartDate
        });

        var result = _engine.Calculate(scenario);

        Assert.True(result.DailyResults[0].EarningsPaused);
        Assert.Equal(0m, result.DailyResults[0].GrossEarnings);
        Assert.Equal(1_100m, result.Summary.FinalBalance);
    }

    [Fact]
    public void DailyOrder_IsFundsThenInterestThenChargesThenManualEvents()
    {
        var scenario = CreateScenario(new DateTime(2026, 1, 1), 1, 1_000m);
        scenario.RateStages.Add(Stage(scenario, scenario.StartDate, scenario.EndDate, InterestRateType.DailyPercentage, 10m));
        scenario.FundEvents.Add(new FundEvent
        {
            ScenarioId = scenario.Id,
            Name = "追加",
            Date = scenario.StartDate,
            Type = FundChangeType.Deposit,
            Amount = 100m
        });
        scenario.SpecialEvents.Add(Charge(scenario, "手续费", SpecialEventType.Fee, 10m));
        scenario.SpecialEvents.Add(Charge(scenario, "税", SpecialEventType.Tax, 20m));
        scenario.SpecialEvents.Add(Special(scenario, "手动收益", SpecialEventType.ManualGain, 50m, 10));
        scenario.SpecialEvents.Add(Special(scenario, "手动亏损", SpecialEventType.ManualLoss, 27m, 20));
        scenario.SpecialEvents.Add(Special(scenario, "覆盖", SpecialEventType.OverrideBalance, 1_500m, 30));

        var result = _engine.Calculate(scenario);
        var day = result.DailyResults[0];

        Assert.Equal(110m, day.GrossEarnings);
        Assert.Equal(11m, day.Fee);
        Assert.Equal(22m, day.Tax);
        Assert.Equal(323m, day.SpecialAdjustment);
        Assert.Equal(1_500m, day.EndingBalance);
        Assert.Equal(400m, day.NetEarnings);
    }

    [Fact]
    public void Drawdown_IsMeasuredAgainstHistoricalPeak()
    {
        var scenario = CreateScenario(new DateTime(2026, 1, 1), 2, 1_000m);
        scenario.RateStages.Add(Stage(scenario, scenario.StartDate, scenario.StartDate, InterestRateType.FixedAmount, 100m));
        scenario.SpecialEvents.Add(new SpecialEvent
        {
            ScenarioId = scenario.Id,
            Name = "第二天亏损",
            Type = SpecialEventType.ManualLoss,
            Amount = 220m,
            StartDate = scenario.EndDate,
            EndDate = scenario.EndDate
        });

        var result = _engine.Calculate(scenario);

        Assert.Equal(0.2m, result.DailyResults[1].DrawdownRate);
        Assert.Equal(0.2m, result.Summary.MaximumDrawdown);
    }

    [Fact]
    public void WithdrawalGreaterThanCurrentBalance_ReportsDateAndReason()
    {
        var scenario = CreateScenario(new DateTime(2026, 1, 1), 1, 100m);
        scenario.FundEvents.Add(new FundEvent
        {
            ScenarioId = scenario.Id,
            Name = "超额取出",
            Date = scenario.StartDate,
            Type = FundChangeType.Withdrawal,
            Amount = 101m
        });

        var exception = Assert.Throws<SimulationCalculationException>(() => _engine.Calculate(scenario));

        Assert.Equal(scenario.StartDate, exception.Date);
        Assert.Contains("余额不足", exception.Message);
        Assert.Contains("超额取出", exception.Message);
    }

    private static CalculationScenario CreateScenario(DateTime start, int dayCount, decimal initialPrincipal) =>
        CreateScenario(start, start.AddDays(dayCount - 1), initialPrincipal);

    private static CalculationScenario CreateScenario(DateTime start, DateTime end, decimal initialPrincipal) =>
        new()
        {
            Name = "测试方案",
            Currency = "CNY",
            InitialPrincipal = initialPrincipal,
            StartDate = start,
            EndDate = end
        };

    private static RateStage Stage(
        CalculationScenario scenario,
        DateTime start,
        DateTime end,
        InterestRateType type,
        decimal value,
        string name = "测试阶段",
        int intervalDays = 1) =>
        new()
        {
            ScenarioId = scenario.Id,
            Name = name,
            StartDate = start,
            EndDate = end,
            RateType = type,
            RateValue = value,
            IntervalDays = intervalDays
        };

    private static SpecialEvent Charge(CalculationScenario scenario, string name, SpecialEventType type, decimal rate) =>
        new()
        {
            ScenarioId = scenario.Id,
            Name = name,
            Type = type,
            StartDate = scenario.StartDate,
            EndDate = scenario.EndDate,
            ChargeMethod = ChargeMethod.ProfitPercentage,
            Rate = rate
        };

    private static SpecialEvent Special(CalculationScenario scenario, string name, SpecialEventType type, decimal amount, int order) =>
        new()
        {
            ScenarioId = scenario.Id,
            Name = name,
            Type = type,
            Amount = amount,
            StartDate = scenario.StartDate,
            EndDate = scenario.EndDate,
            SortOrder = order
        };

    private static decimal DecimalPow(decimal value, int exponent)
    {
        var result = 1m;
        for (var i = 0; i < exponent; i++)
        {
            result *= value;
        }

        return result;
    }
}
