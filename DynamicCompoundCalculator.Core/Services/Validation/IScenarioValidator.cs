using DynamicCompoundCalculator.Models;

namespace DynamicCompoundCalculator.Services.Validation;

public interface IScenarioValidator
{
    ScenarioValidationResult Validate(CalculationScenario scenario);

    void ValidateAndThrow(CalculationScenario scenario);
}
