namespace LocalAutomationOrchestrator.Models;

public sealed record StepExecutionResult(
    string StepId,
    string StepType,
    bool Succeeded,
    int Attempt,
    DateTimeOffset StartedAtUtc,
    DateTimeOffset CompletedAtUtc,
    string Message,
    string? TransitionKey,
    string? NextStepId,
    object? Output)
{
    public static StepExecutionResult CreateSuccess(string stepId, string stepType, int attempt, DateTimeOffset startedAtUtc, DateTimeOffset completedAtUtc, string message, object? output = null, string? transitionKey = null, string? nextStepId = null) =>
        new(stepId, stepType, true, attempt, startedAtUtc, completedAtUtc, message, transitionKey, nextStepId, output);

    public static StepExecutionResult CreateFailure(string stepId, string stepType, int attempt, DateTimeOffset startedAtUtc, DateTimeOffset completedAtUtc, string message, string? transitionKey = null, object? output = null) =>
        new(stepId, stepType, false, attempt, startedAtUtc, completedAtUtc, message, transitionKey, null, output);

    public static StepExecutionResult CreateFrameworkFailure(string stepId, string message)
    {
        var now = DateTimeOffset.UtcNow;
        return CreateFailure(stepId, "framework", 1, now, now, message, "failure");
    }
}
