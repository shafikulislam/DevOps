using LocalAutomationOrchestrator.Handlers;

namespace LocalAutomationOrchestrator.Services;

public interface IStepHandlerResolver
{
    IStepHandler Resolve(string type);
}
