using DynamicCompoundCalculator.Models;
using DynamicCompoundCalculator.Services.Validation;

namespace DynamicCompoundCalculator.Tests.Validation;

public sealed class ScenarioValidatorTests
{
    private readonly ScenarioValidator _validator = new();

    [Fact]
    public void EmptyRateValue_ReturnsSpecificChineseMessage()
    {
        var scenario = ValidScenario();
        scenario.RateStages.Add(new RateStage
        {
            Name = "缺少利率",
            StartDate = scenario.StartDate,
            EndDate = scenario.EndDate,
            RateType = InterestRateType.DailyPercentage,
            RateValue = null
        });

        var result = _validator.Validate(scenario);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Code == "RateStage.Value.Required" && error.Message.Contains("利率或数值不能为空"));
    }

    [Fact]
    public void OverlappingEnabledStages_ReportsBothNamesAndConflictDate()
    {
        var scenario = ValidScenario();
        scenario.RateStages.Add(Stage("阶段一", scenario.StartDate, scenario.StartDate.AddDays(10)));
        scenario.RateStages.Add(Stage("阶段二", scenario.StartDate.AddDays(10), scenario.EndDate));

        var result = _validator.Validate(scenario);
        var error = Assert.Single(result.Errors, item => item.Code == "RateStage.DateRange.Conflict");

        Assert.Contains("阶段一", error.Message);
        Assert.Contains("阶段二", error.Message);
        Assert.Contains("2026-01-11", error.Message);
    }

    [Fact]
    public void DisabledStage_DoesNotCreateOverlapConflict()
    {
        var scenario = ValidScenario();
        scenario.RateStages.Add(Stage("启用", scenario.StartDate, scenario.EndDate));
        var disabled = Stage("禁用", scenario.StartDate, scenario.EndDate);
        disabled.IsEnabled = false;
        scenario.RateStages.Add(disabled);

        var result = _validator.Validate(scenario);

        Assert.DoesNotContain(result.Errors, error => error.Code == "RateStage.DateRange.Conflict");
    }

    [Fact]
    public void DisabledIncompleteItems_DoNotBlockCalculationValidation()
    {
        var scenario = ValidScenario();
        scenario.RateStages.Add(new RateStage
        {
            Name = "暂不使用",
            StartDate = scenario.StartDate,
            EndDate = scenario.EndDate,
            RateValue = null,
            IsEnabled = false
        });
        scenario.FundEvents.Add(new FundEvent
        {
            Name = "暂不使用",
            Date = scenario.StartDate.AddYears(5),
            Amount = -1m,
            IsEnabled = false
        });

        var result = _validator.Validate(scenario);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void InvalidDatesAndValues_ReturnConcreteReasons()
    {
        var scenario = ValidScenario();
        scenario.Name = " ";
        scenario.InitialPrincipal = -1m;
        scenario.Currency = "";
        scenario.StartDate = new DateTime(2026, 2, 1);
        scenario.EndDate = new DateTime(2026, 1, 1);

        var result = _validator.Validate(scenario);

        Assert.Contains(result.Errors, error => error.Message == "方案名称不能为空。");
        Assert.Contains(result.Errors, error => error.Message == "初始本金不能小于 0。");
        Assert.Contains(result.Errors, error => error.Message == "货币单位不能为空。");
        Assert.Contains(result.Errors, error => error.Message == "方案结束日期不能早于开始日期。");
    }

    [Theory]
    [InlineData(InterestRateType.DailyPercentage, -100.01)]
    [InlineData(InterestRateType.FixedMultiplier, 0)]
    public void IllegalRateValue_IsRejected(InterestRateType type, double value)
    {
        var scenario = ValidScenario();
        scenario.RateStages.Add(new RateStage
        {
            Name = "非法利率",
            StartDate = scenario.StartDate,
            EndDate = scenario.EndDate,
            RateType = type,
            RateValue = (decimal)value
        });

        var result = _validator.Validate(scenario);

        Assert.Contains(result.Errors, error => error.Code is "RateStage.Percentage.BelowMinimum" or "RateStage.Multiplier.NotPositive");
    }

    [Fact]
    public void InvalidEveryNDaysIntervals_AreRejected()
    {
        var scenario = ValidScenario();
        scenario.RateStages.Add(new RateStage
        {
            Name = "每N天",
            StartDate = scenario.StartDate,
            EndDate = scenario.EndDate,
            RateType = InterestRateType.EveryNDaysPercentage,
            RateValue = 1m,
            IntervalDays = 0
        });
        scenario.RecurringFundPlans.Add(new RecurringFundPlan
        {
            Name = "间隔追加",
            Amount = 10m,
            StartDate = scenario.StartDate,
            EndDate = scenario.EndDate,
            RecurrenceType = RecurrenceType.EveryNDays,
            IntervalDays = 0
        });

        var result = _validator.Validate(scenario);

        Assert.Contains(result.Errors, error => error.Code == "RateStage.Interval.Invalid");
        Assert.Contains(result.Errors, error => error.Code == "RecurringPlan.Interval.Invalid");
    }

    [Fact]
    public void EventsOutsideScenarioAndNonPositiveAmounts_AreRejected()
    {
        var scenario = ValidScenario();
        scenario.FundEvents.Add(new FundEvent
        {
            Name = "错误资金事件",
            Date = scenario.StartDate.AddDays(-1),
            Amount = 0m
        });
        scenario.RecurringFundPlans.Add(new RecurringFundPlan
        {
            Name = "错误定投",
            StartDate = scenario.StartDate,
            EndDate = scenario.EndDate.AddDays(1),
            Amount = -10m,
            RecurrenceType = RecurrenceType.Monthly,
            MonthlyDay = 32
        });

        var result = _validator.Validate(scenario);

        Assert.Contains(result.Errors, error => error.Code == "FundEvent.Date.OutsideScenario");
        Assert.Contains(result.Errors, error => error.Code == "FundEvent.Amount.NotPositive");
        Assert.Contains(result.Errors, error => error.Code == "DateRange.OutsideScenario");
        Assert.Contains(result.Errors, error => error.Code == "RecurringPlan.Amount.NotPositive");
        Assert.Contains(result.Errors, error => error.Code == "RecurringPlan.MonthlyDay.Invalid");
    }

    [Fact]
    public void InvalidFeeAndTaxSettings_ReturnSpecificMessages()
    {
        var scenario = ValidScenario();
        scenario.SpecialEvents.Add(new SpecialEvent
        {
            Name = "空比例手续费",
            Type = SpecialEventType.Fee,
            StartDate = scenario.StartDate,
            EndDate = scenario.EndDate,
            ChargeMethod = ChargeMethod.ProfitPercentage,
            Rate = null
        });
        scenario.SpecialEvents.Add(new SpecialEvent
        {
            Name = "余额比例税",
            Type = SpecialEventType.Tax,
            StartDate = scenario.StartDate,
            EndDate = scenario.EndDate,
            ChargeMethod = ChargeMethod.BalancePercentage,
            Rate = 10m
        });

        var result = _validator.Validate(scenario);

        Assert.Contains(result.Errors, error => error.Code == "SpecialEvent.ChargeRate.Required" && error.Message.Contains("空比例手续费"));
        Assert.Contains(result.Errors, error => error.Code == "SpecialEvent.Tax.BalancePercentageUnsupported" && error.Message.Contains("余额比例税"));
    }

    [Fact]
    public void ConflictingBalanceOverrides_AreRejected()
    {
        var scenario = ValidScenario();
        scenario.SpecialEvents.Add(Override("覆盖A", scenario.StartDate, scenario.StartDate.AddDays(2)));
        scenario.SpecialEvents.Add(Override("覆盖B", scenario.StartDate.AddDays(2), scenario.StartDate.AddDays(3)));

        var result = _validator.Validate(scenario);

        Assert.Contains(result.Errors, error => error.Code == "SpecialEvent.OverrideBalance.Conflict" && error.Message.Contains("同一天只能执行一次"));
    }

    [Fact]
    public void ValidateAndThrow_ExposesAllStructuredErrors()
    {
        var scenario = ValidScenario();
        scenario.Name = "";
        scenario.Currency = "";

        var exception = Assert.Throws<ScenarioValidationException>(() => _validator.ValidateAndThrow(scenario));

        Assert.Equal(2, exception.Errors.Count);
        Assert.Contains("2 个错误", exception.Message);
    }

    private static CalculationScenario ValidScenario() =>
        new()
        {
            Name = "有效方案",
            Currency = "CNY",
            InitialPrincipal = 10_000m,
            StartDate = new DateTime(2026, 1, 1),
            EndDate = new DateTime(2026, 1, 31)
        };

    private static RateStage Stage(string name, DateTime start, DateTime end) =>
        new()
        {
            Name = name,
            StartDate = start,
            EndDate = end,
            RateType = InterestRateType.DailyPercentage,
            RateValue = 1m
        };

    private static SpecialEvent Override(string name, DateTime start, DateTime end) =>
        new()
        {
            Name = name,
            Type = SpecialEventType.OverrideBalance,
            StartDate = start,
            EndDate = end,
            Amount = 1_000m
        };
}
