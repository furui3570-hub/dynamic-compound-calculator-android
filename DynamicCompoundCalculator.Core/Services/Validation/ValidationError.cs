namespace DynamicCompoundCalculator.Services.Validation;

/// <summary>可直接显示在中文 UI 中的输入错误。</summary>
public sealed record ValidationError(string Code, string PropertyName, string Message);
