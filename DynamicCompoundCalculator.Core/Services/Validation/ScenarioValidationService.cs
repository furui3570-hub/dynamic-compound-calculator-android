using DynamicCompoundCalculator.Models;

namespace DynamicCompoundCalculator.Services.Validation;

/// <summary>面向应用启动器/DI 的方案验证入口。</summary>
public sealed class ScenarioValidationService : IScenarioValidator
{
    private readonly ScenarioValidator _inner = new();

    public ScenarioValidationResult Validate(CalculationScenario scenario) => _inner.Validate(scenario);

    public void ValidateAndThrow(CalculationScenario scenario) => _inner.ValidateAndThrow(scenario);
}
