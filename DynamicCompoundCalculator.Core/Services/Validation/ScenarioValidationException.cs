namespace DynamicCompoundCalculator.Services.Validation;

public sealed class ScenarioValidationException : Exception
{
    public ScenarioValidationException(IReadOnlyList<ValidationError> errors)
        : base(BuildMessage(errors))
    {
        Errors = errors;
    }

    public IReadOnlyList<ValidationError> Errors { get; }

    private static string BuildMessage(IReadOnlyList<ValidationError> errors) =>
        errors.Count == 0
            ? "计算方案验证失败。"
            : $"计算方案存在 {errors.Count} 个错误：{string.Join("；", errors.Select(error => error.Message))}";
}
