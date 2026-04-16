using System.Text.Json;

namespace LocalAutomationOrchestrator.Services;

public sealed class WorkflowSchemaValidator : IWorkflowSchemaValidator
{
    public IReadOnlyList<string> Validate(JsonElement root)
    {
        var errors = new List<string>();

        if (root.ValueKind != JsonValueKind.Object)
        {
            errors.Add("Workflow document must be a JSON object.");
            return errors;
        }

        RequireString(root, "name", errors, required: false);
        RequireString(root, "entry", errors, required: true);

        if (root.TryGetProperty("variables", out var variables) && variables.ValueKind != JsonValueKind.Object)
        {
            errors.Add("Property 'variables' must be a JSON object when provided.");
        }

        if (!root.TryGetProperty("steps", out var steps))
        {
            errors.Add("Property 'steps' is required.");
            return errors;
        }

        if (steps.ValueKind != JsonValueKind.Object)
        {
            errors.Add("Property 'steps' must be a JSON object keyed by step id.");
            return errors;
        }

        foreach (var property in steps.EnumerateObject())
        {
            ValidateStep(property.Name, property.Value, errors);
        }

        return errors;
    }

    private static void ValidateStep(string stepId, JsonElement step, ICollection<string> errors)
    {
        if (step.ValueKind != JsonValueKind.Object)
        {
            errors.Add($"Step '{stepId}' must be a JSON object.");
            return;
        }

        RequireString(step, "type", errors, required: true, prefix: $"Step '{stepId}'");
        RequireString(step, "name", errors, required: false, prefix: $"Step '{stepId}'");
        RequireNumber(step, "timeoutSeconds", errors, required: false, prefix: $"Step '{stepId}'");
        RequireString(step, "nextStepId", errors, required: false, prefix: $"Step '{stepId}'");
        RequireString(step, "rollbackStepId", errors, required: false, prefix: $"Step '{stepId}'");

        if (step.TryGetProperty("retry", out var retry))
        {
            if (retry.ValueKind != JsonValueKind.Object)
            {
                errors.Add($"Step '{stepId}' property 'retry' must be an object.");
            }
            else
            {
                RequireNumber(retry, "maxAttempts", errors, required: false, prefix: $"Step '{stepId}' retry");
                RequireNumber(retry, "delaySeconds", errors, required: false, prefix: $"Step '{stepId}' retry");
            }
        }

        if (step.TryGetProperty("transitions", out var transitions) && transitions.ValueKind != JsonValueKind.Object)
        {
            errors.Add($"Step '{stepId}' property 'transitions' must be an object.");
        }

        if (step.TryGetProperty("inputs", out var inputs) && inputs.ValueKind != JsonValueKind.Object)
        {
            errors.Add($"Step '{stepId}' property 'inputs' must be an object.");
        }
    }

    private static void RequireString(JsonElement parent, string propertyName, ICollection<string> errors, bool required, string? prefix = null)
    {
        if (!parent.TryGetProperty(propertyName, out var property))
        {
            if (required)
            {
                errors.Add($"{prefix ?? "Workflow"} property '{propertyName}' is required.");
            }

            return;
        }

        if (property.ValueKind != JsonValueKind.String)
        {
            errors.Add($"{prefix ?? "Workflow"} property '{propertyName}' must be a string.");
        }
    }

    private static void RequireNumber(JsonElement parent, string propertyName, ICollection<string> errors, bool required, string? prefix = null)
    {
        if (!parent.TryGetProperty(propertyName, out var property))
        {
            if (required)
            {
                errors.Add($"{prefix ?? "Workflow"} property '{propertyName}' is required.");
            }

            return;
        }

        if (property.ValueKind != JsonValueKind.Number)
        {
            errors.Add($"{prefix ?? "Workflow"} property '{propertyName}' must be a number.");
        }
    }
}
