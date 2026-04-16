namespace LocalAutomationOrchestrator.Services;

public sealed class WorkflowLoadException : Exception
{
    public WorkflowLoadException(string error)
        : this(new[] { error })
    {
    }

    public WorkflowLoadException(IReadOnlyList<string> errors)
        : base("Workflow loading failed.")
    {
        Errors = errors;
    }

    public IReadOnlyList<string> Errors { get; }
}
