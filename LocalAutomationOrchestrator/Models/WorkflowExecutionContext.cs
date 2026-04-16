using LocalAutomationOrchestrator.Services;
using LocalAutomationOrchestrator.Utils;

namespace LocalAutomationOrchestrator.Models;

public sealed class WorkflowExecutionContext
{
    private readonly TemplateResolver _templateResolver = new();
    private readonly Dictionary<string, object?> _runtimeValues = new(StringComparer.OrdinalIgnoreCase);

    public WorkflowExecutionContext(WorkflowDefinition workflow)
    {
        Workflow = workflow;
        ExecutionId = Guid.NewGuid().ToString("N");
        StartedAtUtc = DateTimeOffset.UtcNow;
        GlobalVariables = workflow.Variables.ToDictionary(pair => pair.Key, pair => (object?)pair.Value, StringComparer.OrdinalIgnoreCase);
        StepOutputs = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        _runtimeValues["executionId"] = ExecutionId;
        _runtimeValues["timestamp"] = StartedAtUtc.ToString("O");
        _runtimeValues["workflowName"] = workflow.Name;
        _runtimeValues["currentDirectory"] = Environment.CurrentDirectory;
    }

    public string ExecutionId { get; }
    public DateTimeOffset StartedAtUtc { get; }
    public int CurrentAttempt { get; private set; } = 1;
    public WorkflowDefinition Workflow { get; }
    public Dictionary<string, object?> GlobalVariables { get; }
    public Dictionary<string, object?> StepOutputs { get; }
    public bool HasFailures { get; private set; }

    public void MarkFailure() => HasFailures = true;

    public void SetCurrentStep(WorkflowStep step, int attempt)
    {
        CurrentAttempt = attempt;
        _runtimeValues["currentStepId"] = step.Id;
        _runtimeValues["currentStepType"] = step.Type;
        _runtimeValues["currentStepName"] = step.Name ?? step.Id;
        _runtimeValues["attempt"] = attempt;
        _runtimeValues["stepTimestamp"] = DateTimeOffset.UtcNow.ToString("O");
    }

    public void StoreStepOutput(string stepId, object? output) => StepOutputs[stepId] = output;

    public void RecordStepResult(StepExecutionResult result)
    {
        _runtimeValues["lastStepId"] = result.StepId;
        _runtimeValues["lastStepSucceeded"] = result.Succeeded;
        _runtimeValues["lastStepMessage"] = result.Message;
    }

    public string ResolveString(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? string.Empty : _templateResolver.Resolve(value, GlobalVariables, _runtimeValues, StepOutputs);
    }

    public T? ResolveInput<T>(WorkflowStep step, string inputName)
    {
        if (!step.Inputs.TryGetValue(inputName, out var element))
        {
            return default;
        }

        var resolved = JsonElementConverter.ToObject(element);
        var materialized = ResolveValue(resolved);
        return JsonElementConverter.ConvertTo<T>(materialized);
    }

    private object? ResolveValue(object? value)
    {
        return value switch
        {
            null => null,
            string text => ResolveString(text),
            Dictionary<string, object?> dictionary => dictionary.ToDictionary(pair => pair.Key, pair => ResolveValue(pair.Value), StringComparer.OrdinalIgnoreCase),
            List<object?> list => list.Select(ResolveValue).ToList(),
            _ => value
        };
    }
}
