using LocalAutomationOrchestrator.Models;

namespace LocalAutomationOrchestrator.Services;

public interface IWorkflowLoader
{
    Task<WorkflowDefinition> LoadAsync(string path, CancellationToken cancellationToken);
}
