using System.Text.Json.Serialization;

namespace LocalAutomationOrchestrator.Models;

public sealed class WorkflowDefinition
{
    public string Name { get; init; } = "Unnamed Workflow";
    [JsonPropertyName("entry")]
    public string EntryStepId { get; init; } = string.Empty;
    public Dictionary<string, string> Variables { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, WorkflowStep> Steps { get; init; } = new(StringComparer.OrdinalIgnoreCase);
}
