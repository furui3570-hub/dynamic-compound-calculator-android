namespace DynamicCompoundCalculator.Services.Simulation;

/// <summary>输入已通过静态验证，但在逐日执行时出现的动态错误。</summary>
public sealed class SimulationCalculationException : Exception
{
    public SimulationCalculationException(DateTime date, string message, Exception? innerException = null)
        : base($"{date:yyyy-MM-dd}：{message}", innerException)
    {
        Date = date.Date;
    }

    public DateTime Date { get; }
}
