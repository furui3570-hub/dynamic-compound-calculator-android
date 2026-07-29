using DynamicCompoundCalculator.Models;

namespace DynamicCompoundCalculator.Services.Simulation;

public interface ISimulationEngine
{
    SimulationResult Calculate(CalculationScenario scenario, CancellationToken cancellationToken = default);
}
