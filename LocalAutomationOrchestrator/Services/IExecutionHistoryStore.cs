using LocalAutomationOrchestrator.Models;

namespace LocalAutomationOrchestrator.Services;

public interface IExecutionHistoryStore
{
    Task AppendAsync(ExecutionHistoryRecord record, CancellationToken cancellationToken);
}
