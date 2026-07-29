namespace DynamicCompoundCalculator.Services.Validation;

public sealed class ScenarioValidationResult
{
    public ScenarioValidationResult(IEnumerable<ValidationError> errors)
    {
        Errors = errors.ToArray();
    }

    public IReadOnlyList<ValidationError> Errors { get; }

    public bool IsValid => Errors.Count == 0;
}
