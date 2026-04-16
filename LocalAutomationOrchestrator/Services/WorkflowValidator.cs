using LocalAutomationOrchestrator.Models;

namespace LocalAutomationOrchestrator.Services;

public sealed class WorkflowValidator : IWorkflowValidator
{
    public IReadOnlyList<string> Validate(WorkflowDefinition workflow)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(workflow.EntryStepId))
        {
            errors.Add("Workflow must define an entry step.");
        }
        else if (!workflow.Steps.ContainsKey(workflow.EntryStepId))
        {
            errors.Add($"Entry step '{workflow.EntryStepId}' was not found.");
        }

        foreach (var (stepId, step) in workflow.Steps)
        {
            if (string.IsNullOrWhiteSpace(step.Type))
            {
                errors.Add($"Step '{stepId}' is missing a type.");
            }

            if (!string.IsNullOrWhiteSpace(step.NextStepId) && !workflow.Steps.ContainsKey(step.NextStepId))
            {
                errors.Add($"Step '{stepId}' references missing next step '{step.NextStepId}'.");
            }

            if (!string.IsNullOrWhiteSpace(step.RollbackStepId) && !workflow.Steps.ContainsKey(step.RollbackStepId))
            {
                errors.Add($"Step '{stepId}' references missing rollback step '{step.RollbackStepId}'.");
            }

            foreach (var transition in step.Transitions)
            {
                if (!workflow.Steps.ContainsKey(transition.Value))
                {
                    errors.Add($"Step '{stepId}' transition '{transition.Key}' points to missing step '{transition.Value}'.");
                }
            }
        }

        return errors;
    }
}
