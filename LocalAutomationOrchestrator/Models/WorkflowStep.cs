using System.Text.Json;

namespace LocalAutomationOrchestrator.Models;

public sealed class WorkflowStep
{
    public string Id { get; set; } = string.Empty;
    public string Type { get; init; } = string.Empty;
    public string? Name { get; init; }
    public int? TimeoutSeconds { get; init; }
    public StepRetryPolicy? Retry { get; init; }
    public string? NextStepId { get; init; }
    public string? RollbackStepId { get; init; }
    public Dictionary<string, string> Transitions { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, JsonElement> Inputs { get; init; } = new(StringComparer.OrdinalIgnoreCase);
}
