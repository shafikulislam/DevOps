using LocalAutomationOrchestrator.Handlers;

namespace LocalAutomationOrchestrator.Services;

public sealed class StepHandlerResolver : IStepHandlerResolver
{
    private readonly IReadOnlyDictionary<string, IStepHandler> _handlers;

    public StepHandlerResolver(IEnumerable<IStepHandler> handlers)
    {
        _handlers = handlers.ToDictionary(handler => handler.Type, StringComparer.OrdinalIgnoreCase);
    }

    public IStepHandler Resolve(string type)
    {
        if (_handlers.TryGetValue(type, out var handler))
        {
            return handler;
        }

        throw new InvalidOperationException($"No handler is registered for step type '{type}'.");
    }
}
