using System.Text.Json;

namespace LocalAutomationOrchestrator.Services;

public interface IWorkflowSchemaValidator
{
    IReadOnlyList<string> Validate(JsonElement root);
}
