using DynamicCompoundCalculator.Models;

namespace DynamicCompoundCalculator.Services.Validation;

/// <summary>计算前的完整输入验证；错误消息可直接呈现在界面。</summary>
public sealed class ScenarioValidator : IScenarioValidator
{
    public ScenarioValidationResult Validate(CalculationScenario scenario)
    {
        ArgumentNullException.ThrowIfNull(scenario);

        var errors = new List<ValidationError>();
        ValidateScenario(scenario, errors);
        ValidateRateStages(scenario, errors);
        ValidateFundEvents(scenario, errors);
        ValidateRecurringPlans(scenario, errors);
        ValidateSpecialEvents(scenario, errors);
        return new ScenarioValidationResult(errors);
    }

    public void ValidateAndThrow(CalculationScenario scenario)
    {
        var result = Validate(scenario);
        if (!result.IsValid)
        {
            throw new ScenarioValidationException(result.Errors);
        }
    }

    private static void ValidateScenario(CalculationScenario scenario, ICollection<ValidationError> errors)
    {
        if (string.IsNullOrWhiteSpace(scenario.Name))
        {
            Add(errors, "Scenario.Name.Required", "Name", "方案名称不能为空。");
        }

        if (scenario.InitialPrincipal < 0m)
        {
            Add(errors, "Scenario.InitialPrincipal.Negative", "InitialPrincipal", "初始本金不能小于 0。");
        }

        if (string.IsNullOrWhiteSpace(scenario.Currency))
        {
            Add(errors, "Scenario.Currency.Required", "Currency", "货币单位不能为空。");
        }

        if (scenario.StartDate.Date > scenario.EndDate.Date)
        {
            Add(errors, "Scenario.DateRange.Invalid", "EndDate", "方案结束日期不能早于开始日期。");
        }
    }

    private static void ValidateRateStages(CalculationScenario scenario, ICollection<ValidationError> errors)
    {
        // 禁用项保留给用户以后继续编辑，不应阻止当前方案计算。
        foreach (var stage in scenario.RateStages.Where(item => item.IsEnabled))
        {
            var label = Label(stage.Name, "未命名复利阶段");
            if (string.IsNullOrWhiteSpace(stage.Name))
            {
                Add(errors, "RateStage.Name.Required", $"RateStages[{stage.Id}].Name", "复利阶段名称不能为空。");
            }

            ValidateContainedDateRange(
                scenario,
                stage.StartDate,
                stage.EndDate,
                $"复利阶段“{label}”",
                $"RateStages[{stage.Id}]",
                errors);

            if (!Enum.IsDefined(stage.RateType))
            {
                Add(errors, "RateStage.Type.Invalid", $"RateStages[{stage.Id}].RateType", $"复利阶段“{label}”的利率类型无效。");
                continue;
            }

            if (stage.RateValue is null)
            {
                Add(errors, "RateStage.Value.Required", $"RateStages[{stage.Id}].RateValue", $"复利阶段“{label}”的利率或数值不能为空。");
                continue;
            }

            var value = stage.RateValue.Value;
            switch (stage.RateType)
            {
                case InterestRateType.DailyPercentage:
                case InterestRateType.WeeklyPercentage:
                case InterestRateType.MonthlyPercentage:
                case InterestRateType.AnnualPercentage:
                case InterestRateType.EveryNDaysPercentage:
                    if (value < -100m)
                    {
                        Add(errors, "RateStage.Percentage.BelowMinimum", $"RateStages[{stage.Id}].RateValue", $"复利阶段“{label}”的百分比不能小于 -100%。");
                    }

                    break;
                case InterestRateType.FixedMultiplier when value <= 0m:
                    Add(errors, "RateStage.Multiplier.NotPositive", $"RateStages[{stage.Id}].RateValue", $"复利阶段“{label}”的固定倍数必须大于 0。");
                    break;
            }

            if (stage.RateType == InterestRateType.EveryNDaysPercentage && stage.IntervalDays <= 0)
            {
                Add(errors, "RateStage.Interval.Invalid", $"RateStages[{stage.Id}].IntervalDays", $"复利阶段“{label}”的间隔天数必须大于 0。");
            }
        }

        var enabledStages = scenario.RateStages
            .Where(stage => stage.IsEnabled)
            .OrderBy(stage => stage.StartDate.Date)
            .ThenBy(stage => stage.EndDate.Date)
            .ToArray();

        for (var i = 0; i < enabledStages.Length; i++)
        {
            for (var j = i + 1; j < enabledStages.Length; j++)
            {
                if (enabledStages[j].StartDate.Date > enabledStages[i].EndDate.Date)
                {
                    break;
                }

                if (RangesOverlap(enabledStages[i].StartDate, enabledStages[i].EndDate, enabledStages[j].StartDate, enabledStages[j].EndDate))
                {
                    Add(
                        errors,
                        "RateStage.DateRange.Conflict",
                        "RateStages",
                        $"复利阶段“{Label(enabledStages[i].Name, "未命名阶段")}”与“{Label(enabledStages[j].Name, "未命名阶段")}”日期冲突（{enabledStages[j].StartDate:yyyy-MM-dd} 位于重叠区间）。");
                }
            }
        }
    }

    private static void ValidateFundEvents(CalculationScenario scenario, ICollection<ValidationError> errors)
    {
        foreach (var fundEvent in scenario.FundEvents.Where(item => item.IsEnabled))
        {
            var label = Label(fundEvent.Name, "未命名资金事件");
            if (string.IsNullOrWhiteSpace(fundEvent.Name))
            {
                Add(errors, "FundEvent.Name.Required", $"FundEvents[{fundEvent.Id}].Name", "资金事件名称不能为空。");
            }

            if (!Enum.IsDefined(fundEvent.Type))
            {
                Add(errors, "FundEvent.Type.Invalid", $"FundEvents[{fundEvent.Id}].Type", $"资金事件“{label}”的类型无效。");
            }

            if (fundEvent.Amount <= 0m)
            {
                Add(errors, "FundEvent.Amount.NotPositive", $"FundEvents[{fundEvent.Id}].Amount", $"资金事件“{label}”的金额必须大于 0。");
            }

            if (!IsInsideScenario(scenario, fundEvent.Date))
            {
                Add(errors, "FundEvent.Date.OutsideScenario", $"FundEvents[{fundEvent.Id}].Date", $"资金事件“{label}”的日期 {fundEvent.Date:yyyy-MM-dd} 不在方案日期范围内。");
            }
        }
    }

    private static void ValidateRecurringPlans(CalculationScenario scenario, ICollection<ValidationError> errors)
    {
        foreach (var plan in scenario.RecurringFundPlans.Where(item => item.IsEnabled))
        {
            var label = Label(plan.Name, "未命名定期计划");
            if (string.IsNullOrWhiteSpace(plan.Name))
            {
                Add(errors, "RecurringPlan.Name.Required", $"RecurringFundPlans[{plan.Id}].Name", "定期资金计划名称不能为空。");
            }

            ValidateContainedDateRange(
                scenario,
                plan.StartDate,
                plan.EndDate,
                $"定期资金计划“{label}”",
                $"RecurringFundPlans[{plan.Id}]",
                errors);

            if (!Enum.IsDefined(plan.Type))
            {
                Add(errors, "RecurringPlan.FundType.Invalid", $"RecurringFundPlans[{plan.Id}].Type", $"定期资金计划“{label}”的资金类型无效。");
            }

            if (!Enum.IsDefined(plan.RecurrenceType))
            {
                Add(errors, "RecurringPlan.Recurrence.Invalid", $"RecurringFundPlans[{plan.Id}].RecurrenceType", $"定期资金计划“{label}”的重复方式无效。");
            }

            if (plan.Amount <= 0m)
            {
                Add(errors, "RecurringPlan.Amount.NotPositive", $"RecurringFundPlans[{plan.Id}].Amount", $"定期资金计划“{label}”的金额必须大于 0。");
            }

            if (plan.RecurrenceType == RecurrenceType.EveryNDays && plan.IntervalDays <= 0)
            {
                Add(errors, "RecurringPlan.Interval.Invalid", $"RecurringFundPlans[{plan.Id}].IntervalDays", $"定期资金计划“{label}”的间隔天数必须大于 0。");
            }

            if (plan.WeeklyDay is not null && !Enum.IsDefined(plan.WeeklyDay.Value))
            {
                Add(errors, "RecurringPlan.WeeklyDay.Invalid", $"RecurringFundPlans[{plan.Id}].WeeklyDay", $"定期资金计划“{label}”的星期设置无效。");
            }

            if (plan.MonthlyDay is < 1 or > 31)
            {
                Add(errors, "RecurringPlan.MonthlyDay.Invalid", $"RecurringFundPlans[{plan.Id}].MonthlyDay", $"定期资金计划“{label}”的每月日期必须在 1 到 31 之间。");
            }
        }
    }

    private static void ValidateSpecialEvents(CalculationScenario scenario, ICollection<ValidationError> errors)
    {
        foreach (var specialEvent in scenario.SpecialEvents.Where(item => item.IsEnabled))
        {
            var label = Label(specialEvent.Name, "未命名特殊事件");
            if (string.IsNullOrWhiteSpace(specialEvent.Name))
            {
                Add(errors, "SpecialEvent.Name.Required", $"SpecialEvents[{specialEvent.Id}].Name", "特殊事件名称不能为空。");
            }

            ValidateContainedDateRange(
                scenario,
                specialEvent.StartDate,
                specialEvent.EndDate,
                $"特殊事件“{label}”",
                $"SpecialEvents[{specialEvent.Id}]",
                errors);

            if (!Enum.IsDefined(specialEvent.Type))
            {
                Add(errors, "SpecialEvent.Type.Invalid", $"SpecialEvents[{specialEvent.Id}].Type", $"特殊事件“{label}”的类型无效。");
                continue;
            }

            switch (specialEvent.Type)
            {
                case SpecialEventType.ManualGain:
                case SpecialEventType.ManualLoss:
                    if (specialEvent.Amount is null or <= 0m)
                    {
                        Add(errors, "SpecialEvent.Amount.NotPositive", $"SpecialEvents[{specialEvent.Id}].Amount", $"特殊事件“{label}”的金额必须大于 0。");
                    }

                    break;
                case SpecialEventType.OverrideBalance:
                    if (specialEvent.Amount is null or < 0m)
                    {
                        Add(errors, "SpecialEvent.OverrideBalance.Invalid", $"SpecialEvents[{specialEvent.Id}].Amount", $"覆盖余额事件“{label}”的目标余额不能小于 0，且不能为空。");
                    }

                    break;
                case SpecialEventType.Fee:
                case SpecialEventType.Tax:
                    ValidateCharge(specialEvent, label, errors);
                    break;
            }
        }

        var overrides = scenario.SpecialEvents
            .Where(item => item.IsEnabled && item.Type == SpecialEventType.OverrideBalance)
            .OrderBy(item => item.StartDate.Date)
            .ToArray();

        for (var i = 0; i < overrides.Length; i++)
        {
            for (var j = i + 1; j < overrides.Length; j++)
            {
                if (overrides[j].StartDate.Date > overrides[i].EndDate.Date)
                {
                    break;
                }

                if (RangesOverlap(overrides[i].StartDate, overrides[i].EndDate, overrides[j].StartDate, overrides[j].EndDate))
                {
                    Add(errors, "SpecialEvent.OverrideBalance.Conflict", "SpecialEvents", $"覆盖余额事件“{Label(overrides[i].Name, "未命名事件")}”与“{Label(overrides[j].Name, "未命名事件")}”日期冲突，同一天只能执行一次覆盖余额。");
                }
            }
        }
    }

    private static void ValidateCharge(SpecialEvent specialEvent, string label, ICollection<ValidationError> errors)
    {
        if (!Enum.IsDefined(specialEvent.ChargeMethod))
        {
            Add(errors, "SpecialEvent.ChargeMethod.Invalid", $"SpecialEvents[{specialEvent.Id}].ChargeMethod", $"收费事件“{label}”的计算方式无效。");
            return;
        }

        if (specialEvent.Type == SpecialEventType.Tax && specialEvent.ChargeMethod == ChargeMethod.BalancePercentage)
        {
            Add(errors, "SpecialEvent.Tax.BalancePercentageUnsupported", $"SpecialEvents[{specialEvent.Id}].ChargeMethod", $"税费事件“{label}”不支持按余额比例计税，只能使用固定税或收益比例税。");
        }

        if (specialEvent.ChargeMethod == ChargeMethod.FixedAmount)
        {
            if (specialEvent.Amount is null or <= 0m)
            {
                Add(errors, "SpecialEvent.ChargeAmount.NotPositive", $"SpecialEvents[{specialEvent.Id}].Amount", $"收费事件“{label}”的固定金额必须大于 0。");
            }

            return;
        }

        if (specialEvent.Rate is null)
        {
            Add(errors, "SpecialEvent.ChargeRate.Required", $"SpecialEvents[{specialEvent.Id}].Rate", $"收费事件“{label}”的比例不能为空。");
        }
        else if (specialEvent.Rate is <= 0m or > 100m)
        {
            Add(errors, "SpecialEvent.ChargeRate.Invalid", $"SpecialEvents[{specialEvent.Id}].Rate", $"收费事件“{label}”的比例必须大于 0% 且不超过 100%。");
        }
    }

    private static void ValidateContainedDateRange(
        CalculationScenario scenario,
        DateTime startDate,
        DateTime endDate,
        string itemLabel,
        string propertyPrefix,
        ICollection<ValidationError> errors)
    {
        if (startDate.Date > endDate.Date)
        {
            Add(errors, "DateRange.Invalid", $"{propertyPrefix}.EndDate", $"{itemLabel}的结束日期不能早于开始日期。");
        }

        if (!IsInsideScenario(scenario, startDate) || !IsInsideScenario(scenario, endDate))
        {
            Add(errors, "DateRange.OutsideScenario", propertyPrefix, $"{itemLabel}的日期范围必须完全位于方案日期范围内。");
        }
    }

    private static bool IsInsideScenario(CalculationScenario scenario, DateTime date) =>
        date.Date >= scenario.StartDate.Date && date.Date <= scenario.EndDate.Date;

    private static bool RangesOverlap(DateTime leftStart, DateTime leftEnd, DateTime rightStart, DateTime rightEnd) =>
        leftStart.Date <= rightEnd.Date && rightStart.Date <= leftEnd.Date;

    private static string Label(string? value, string fallback) => string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();

    private static void Add(ICollection<ValidationError> errors, string code, string property, string message) =>
        errors.Add(new ValidationError(code, property, message));
}
