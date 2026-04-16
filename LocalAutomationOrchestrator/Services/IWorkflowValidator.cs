using LocalAutomationOrchestrator.Models;

namespace LocalAutomationOrchestrator.Services;

public interface IWorkflowValidator
{
    IReadOnlyList<string> Validate(WorkflowDefinition workflow);
}
