namespace LocalAutomationOrchestrator.Models;

public sealed class WorkflowExecutionResult
{
    public WorkflowExecutionResult(bool succeeded, string message, IReadOnlyList<StepExecutionResult> stepResults, IReadOnlyDictionary<string, object?> stepOutputs, IReadOnlyList<string> validationErrors)
    {
        Succeeded = succeeded;
        Message = message;
        StepResults = stepResults;
        StepOutputs = stepOutputs;
        ValidationErrors = validationErrors;
    }

    public bool Succeeded { get; }
    public string Message { get; }
    public IReadOnlyList<StepExecutionResult> StepResults { get; }
    public IReadOnlyDictionary<string, object?> StepOutputs { get; }
    public IReadOnlyList<string> ValidationErrors { get; }

    public static WorkflowExecutionResult FromValidationFailure(IReadOnlyList<string> validationErrors) =>
        new(false, "Workflow validation failed.", Array.Empty<StepExecutionResult>(), new Dictionary<string, object?>(), validationErrors);
}
