using LocalAutomationOrchestrator.Models;

namespace LocalAutomationOrchestrator.Handlers;

public interface IStepHandler
{
    string Type { get; }
    Task<StepExecutionResult> ExecuteAsync(WorkflowStep step, WorkflowExecutionContext context, CancellationToken cancellationToken);
}
