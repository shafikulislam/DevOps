using LocalAutomationOrchestrator.Models;
using LocalAutomationOrchestrator.Services;
using Microsoft.Extensions.Logging;

namespace LocalAutomationOrchestrator.Engine;

public sealed class WorkflowRunner
{
    private readonly IStepHandlerResolver _handlerResolver;
    private readonly IWorkflowValidator _validator;
    private readonly IExecutionHistoryStore _historyStore;
    private readonly ILogger<WorkflowRunner> _logger;

    public WorkflowRunner(
        IStepHandlerResolver handlerResolver,
        IWorkflowValidator validator,
        IExecutionHistoryStore historyStore,
        ILogger<WorkflowRunner> logger)
    {
        _handlerResolver = handlerResolver;
        _validator = validator;
        _historyStore = historyStore;
        _logger = logger;
    }

    public async Task<WorkflowExecutionResult> RunAsync(WorkflowDefinition workflow, string workflowPath, CancellationToken cancellationToken)
    {
        var validationErrors = _validator.Validate(workflow);
        if (validationErrors.Count > 0)
        {
            return WorkflowExecutionResult.FromValidationFailure(validationErrors);
        }

        var context = new WorkflowExecutionContext(workflow);
        var stepResults = new List<StepExecutionResult>();
        string? currentStepId = workflow.EntryStepId;

        while (!string.IsNullOrWhiteSpace(currentStepId))
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!workflow.Steps.TryGetValue(currentStepId, out var step))
            {
                var missingStepResult = StepExecutionResult.CreateFrameworkFailure(currentStepId, $"Referenced step '{currentStepId}' was not found.");
                stepResults.Add(missingStepResult);
                context.MarkFailure();
                break;
            }

            var stepResult = await ExecuteStepWithPolicyAsync(step, context, cancellationToken);
            stepResults.Add(stepResult);
            context.RecordStepResult(stepResult);
            currentStepId = ResolveNextStepId(step, stepResult);
        }

        var result = new WorkflowExecutionResult(
            !context.HasFailures,
            context.HasFailures ? "Workflow completed with one or more failures." : "Workflow completed successfully.",
            stepResults,
            context.StepOutputs,
            validationErrors);

        await _historyStore.AppendAsync(new ExecutionHistoryRecord
        {
            ExecutionId = context.ExecutionId,
            WorkflowName = workflow.Name,
            WorkflowPath = Path.GetFullPath(workflowPath),
            StartedAtUtc = context.StartedAtUtc,
            CompletedAtUtc = DateTimeOffset.UtcNow,
            Succeeded = result.Succeeded,
            StepResults = stepResults
        }, cancellationToken);

        return result;
    }

    private async Task<StepExecutionResult> ExecuteStepWithPolicyAsync(WorkflowStep step, WorkflowExecutionContext context, CancellationToken cancellationToken)
    {
        var retries = Math.Max(step.Retry?.MaxAttempts ?? 1, 1);
        var delay = TimeSpan.FromSeconds(Math.Max(step.Retry?.DelaySeconds ?? 0, 0));
        StepExecutionResult? lastResult = null;

        for (var attempt = 1; attempt <= retries; attempt++)
        {
            context.SetCurrentStep(step, attempt);
            var startedAt = DateTimeOffset.UtcNow;

            using var scope = _logger.BeginScope(new Dictionary<string, object?>
            {
                ["ExecutionId"] = context.ExecutionId,
                ["StepId"] = step.Id,
                ["StepType"] = step.Type,
                ["Attempt"] = attempt
            });

            _logger.LogInformation("Starting step {StepId} ({StepType}) attempt {Attempt}/{Retries}", step.Id, step.Type, attempt, retries);

            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            if (step.TimeoutSeconds is > 0)
            {
                timeoutCts.CancelAfter(TimeSpan.FromSeconds(step.TimeoutSeconds.Value));
            }

            try
            {
                var handler = _handlerResolver.Resolve(step.Type);
                lastResult = await handler.ExecuteAsync(step, context, timeoutCts.Token);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                lastResult = StepExecutionResult.CreateFailure(step.Id, step.Type, attempt, startedAt, DateTimeOffset.UtcNow, "Step timed out.", "timeout");
            }
            catch (Exception exception)
            {
                lastResult = StepExecutionResult.CreateFailure(step.Id, step.Type, attempt, startedAt, DateTimeOffset.UtcNow, exception.Message, "failure");
            }

            lastResult = lastResult with { StartedAtUtc = startedAt, CompletedAtUtc = DateTimeOffset.UtcNow };
            if (lastResult.Output is not null)
            {
                context.StoreStepOutput(step.Id, lastResult.Output);
            }

            if (lastResult.Succeeded)
            {
                _logger.LogInformation("Completed step {StepId} successfully.", step.Id);
                return lastResult;
            }

            _logger.LogWarning("Step {StepId} failed on attempt {Attempt}/{Retries}: {Message}", step.Id, attempt, retries, lastResult.Message);
            if (attempt < retries && delay > TimeSpan.Zero)
            {
                await Task.Delay(delay, cancellationToken);
            }
        }

        context.MarkFailure();
        return lastResult ?? StepExecutionResult.CreateFailure(step.Id, step.Type, retries, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, $"Step '{step.Id}' failed after {retries} attempt(s).", string.IsNullOrWhiteSpace(step.RollbackStepId) ? "failure" : "rollback");
    }

    private static string? ResolveNextStepId(WorkflowStep step, StepExecutionResult result)
    {
        if (!string.IsNullOrWhiteSpace(result.NextStepId))
        {
            return result.NextStepId;
        }

        if (!string.IsNullOrWhiteSpace(result.TransitionKey) && step.Transitions.TryGetValue(result.TransitionKey, out var transitionTarget))
        {
            return transitionTarget;
        }

        if (result.Succeeded)
        {
            if (step.Transitions.TryGetValue("success", out var successTarget))
            {
                return successTarget;
            }

            return step.NextStepId;
        }

        if (!string.IsNullOrWhiteSpace(step.RollbackStepId))
        {
            return step.RollbackStepId;
        }

        if (step.Transitions.TryGetValue("rollback", out var rollbackTarget))
        {
            return rollbackTarget;
        }

        if (step.Transitions.TryGetValue("failure", out var failureTarget))
        {
            return failureTarget;
        }

        return null;
    }
}
