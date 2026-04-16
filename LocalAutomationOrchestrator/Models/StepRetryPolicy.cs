namespace LocalAutomationOrchestrator.Models;

public sealed class StepRetryPolicy
{
    public int MaxAttempts { get; init; } = 1;
    public int DelaySeconds { get; init; }
}
