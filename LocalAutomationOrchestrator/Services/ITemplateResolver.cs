namespace LocalAutomationOrchestrator.Services;

public interface ITemplateResolver
{
    string Resolve(string template, IReadOnlyDictionary<string, object?> globalVariables, IReadOnlyDictionary<string, object?> runtimeVariables, IReadOnlyDictionary<string, object?> stepOutputs);
}
