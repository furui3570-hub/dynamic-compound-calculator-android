using DynamicCompoundCalculator.Models;
using DynamicCompoundCalculator.Services.Validation;

namespace DynamicCompoundCalculator.Services.Simulation;

/// <summary>
/// 面向应用启动器/DI 的语义化入口；核心实现由 <see cref="SimulationEngine"/> 提供。
/// 保留独立类型名，便于从 UI 工作流一眼识别这是逐日引擎。
/// </summary>
public sealed class DailySimulationEngine : ISimulationEngine
{
    private readonly SimulationEngine _inner;

    public DailySimulationEngine()
        : this(new ScenarioValidator())
    {
    }

    public DailySimulationEngine(IScenarioValidator validator)
    {
        _inner = new SimulationEngine(validator);
    }

    public SimulationResult Calculate(CalculationScenario scenario, CancellationToken cancellationToken = default) =>
        _inner.Calculate(scenario, cancellationToken);

    public Task<SimulationResult> CalculateAsync(CalculationScenario scenario, CancellationToken cancellationToken = default) =>
        Task.Run(() => Calculate(scenario, cancellationToken), cancellationToken);
}
