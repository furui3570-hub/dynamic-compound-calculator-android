using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using DynamicCompoundCalculator.Models;

namespace DynamicCompoundCalculator.Export;

/// <summary>Android 与 Windows 之间可互换的完整方案 JSON。</summary>
public sealed class ScenarioJsonSerializer
{
    private static readonly JsonSerializerOptions Options = CreateOptions();

    public string Serialize(CalculationScenario scenario)
    {
        ArgumentNullException.ThrowIfNull(scenario);
        NormalizeGraph(scenario);
        return JsonSerializer.Serialize(scenario, Options);
    }

    public CalculationScenario Deserialize(string json, bool createAsCopy = false)
    {
        if (string.IsNullOrWhiteSpace(json)) throw new InvalidDataException("JSON 文件为空。");
        CalculationScenario scenario;
        try
        {
            scenario = JsonSerializer.Deserialize<CalculationScenario>(json, Options)
                ?? throw new InvalidDataException("JSON 中没有有效方案。");
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException($"JSON 格式错误：{ex.Message}", ex);
        }

        ValidateEnums(scenario);
        if (createAsCopy)
        {
            RegenerateIds(scenario);
            scenario.Name = $"{scenario.Name}（导入）";
            scenario.CreatedAtUtc = DateTime.UtcNow;
            scenario.UpdatedAtUtc = DateTime.UtcNow;
        }
        NormalizeGraph(scenario);
        return scenario;
    }

    public CalculationScenario Clone(CalculationScenario scenario, string? name = null)
    {
        var clone = Deserialize(Serialize(scenario), createAsCopy: true);
        clone.Name = string.IsNullOrWhiteSpace(name) ? $"{scenario.Name}（副本）" : name.Trim();
        return clone;
    }

    public static void NormalizeGraph(CalculationScenario scenario)
    {
        if (scenario.Id == Guid.Empty) scenario.Id = Guid.NewGuid();
        scenario.Name = string.IsNullOrWhiteSpace(scenario.Name) ? "未命名方案" : scenario.Name.Trim();
        scenario.Currency = string.IsNullOrWhiteSpace(scenario.Currency) ? "CNY" : scenario.Currency.Trim().ToUpperInvariant();
        scenario.RateStages ??= [];
        scenario.FundEvents ??= [];
        scenario.RecurringFundPlans ??= [];
        scenario.SpecialEvents ??= [];

        NormalizeChildren(scenario.RateStages, scenario.Id, item => item.Id, (item, id) =>
        {
            item.Id = id; item.ScenarioId = scenario.Id; item.Scenario = scenario;
        });
        NormalizeChildren(scenario.FundEvents, scenario.Id, item => item.Id, (item, id) =>
        {
            item.Id = id; item.ScenarioId = scenario.Id; item.Scenario = scenario;
        });
        NormalizeChildren(scenario.RecurringFundPlans, scenario.Id, item => item.Id, (item, id) =>
        {
            item.Id = id; item.ScenarioId = scenario.Id; item.Scenario = scenario;
        });
        NormalizeChildren(scenario.SpecialEvents, scenario.Id, item => item.Id, (item, id) =>
        {
            item.Id = id; item.ScenarioId = scenario.Id; item.Scenario = scenario;
        });
    }

    private static void NormalizeChildren<T>(IEnumerable<T> items, Guid scenarioId, Func<T, Guid> idSelector, Action<T, Guid> apply)
    {
        var seen = new HashSet<Guid>();
        foreach (var item in items)
        {
            var id = idSelector(item);
            if (id == Guid.Empty) id = Guid.NewGuid();
            if (!seen.Add(id)) throw new InvalidDataException($"方案包含重复的子项 ID：{id}。");
            apply(item, id);
        }
    }

    private static void RegenerateIds(CalculationScenario scenario)
    {
        scenario.Id = Guid.NewGuid();
        foreach (var item in scenario.RateStages ?? []) item.Id = Guid.NewGuid();
        foreach (var item in scenario.FundEvents ?? []) item.Id = Guid.NewGuid();
        foreach (var item in scenario.RecurringFundPlans ?? []) item.Id = Guid.NewGuid();
        foreach (var item in scenario.SpecialEvents ?? []) item.Id = Guid.NewGuid();
    }

    private static void ValidateEnums(CalculationScenario scenario)
    {
        foreach (var item in scenario.RateStages ?? [])
            if (!Enum.IsDefined(item.RateType)) throw new InvalidDataException("JSON 包含未知的利率类型。");
        foreach (var item in scenario.FundEvents ?? [])
            if (!Enum.IsDefined(item.Type)) throw new InvalidDataException("JSON 包含未知的资金事件类型。");
        foreach (var item in scenario.RecurringFundPlans ?? [])
            if (!Enum.IsDefined(item.Type) || !Enum.IsDefined(item.RecurrenceType))
                throw new InvalidDataException("JSON 包含未知的定期计划类型。");
        foreach (var item in scenario.SpecialEvents ?? [])
            if (!Enum.IsDefined(item.Type) || !Enum.IsDefined(item.ChargeMethod))
                throw new InvalidDataException("JSON 包含未知的特殊事件类型。");
    }

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true,
            AllowTrailingCommas = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }
}
