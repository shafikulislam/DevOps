namespace LocalAutomationOrchestrator.Models;

public sealed class ExecutionHistoryRecord
{
    public string ExecutionId { get; init; } = string.Empty;
    public string WorkflowName { get; init; } = string.Empty;
    public string WorkflowPath { get; init; } = string.Empty;
    public DateTimeOffset StartedAtUtc { get; init; }
    public DateTimeOffset CompletedAtUtc { get; init; }
    public bool Succeeded { get; init; }
    public IReadOnlyList<StepExecutionResult> StepResults { get; init; } = Array.Empty<StepExecutionResult>();
}
