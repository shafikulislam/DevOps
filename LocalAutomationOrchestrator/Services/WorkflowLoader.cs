using System.Text.Json;
using LocalAutomationOrchestrator.Models;

namespace LocalAutomationOrchestrator.Services;

public sealed class WorkflowLoader : IWorkflowLoader
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    private readonly IWorkflowSchemaValidator _schemaValidator;

    public WorkflowLoader(IWorkflowSchemaValidator schemaValidator)
    {
        _schemaValidator = schemaValidator;
    }

    public async Task<WorkflowDefinition> LoadAsync(string path, CancellationToken cancellationToken)
    {
        var fullPath = Path.GetFullPath(path);
        if (!File.Exists(fullPath))
        {
            throw new WorkflowLoadException($"Workflow file '{fullPath}' was not found.");
        }

        var json = await File.ReadAllTextAsync(fullPath, cancellationToken);
        using var document = JsonDocument.Parse(json, new JsonDocumentOptions
        {
            AllowTrailingCommas = true,
            CommentHandling = JsonCommentHandling.Skip
        });

        var schemaErrors = _schemaValidator.Validate(document.RootElement);
        if (schemaErrors.Count > 0)
        {
            throw new WorkflowLoadException(schemaErrors);
        }

        var workflow = JsonSerializer.Deserialize<WorkflowDefinition>(json, SerializerOptions)
            ?? throw new WorkflowLoadException("Workflow file could not be deserialized.");

        foreach (var pair in workflow.Steps)
        {
            pair.Value.Id = pair.Key;
        }

        return workflow;
    }
}
