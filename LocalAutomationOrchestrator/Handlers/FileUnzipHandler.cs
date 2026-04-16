using System.IO.Compression;
using LocalAutomationOrchestrator.Models;

namespace LocalAutomationOrchestrator.Handlers;

public sealed class FileUnzipHandler : IStepHandler
{
    public string Type => "unzip";

    public Task<StepExecutionResult> ExecuteAsync(WorkflowStep step, WorkflowExecutionContext context, CancellationToken cancellationToken)
    {
        var startedAt = DateTimeOffset.UtcNow;
        var zipPath = context.ResolveInput<string>(step, "zipPath");
        var destinationPath = context.ResolveInput<string>(step, "destinationPath");
        var overwrite = context.ResolveInput<bool?>(step, "overwrite") ?? true;

        if (string.IsNullOrWhiteSpace(zipPath) || string.IsNullOrWhiteSpace(destinationPath))
        {
            return Task.FromResult(StepExecutionResult.CreateFailure(step.Id, Type, context.CurrentAttempt, startedAt, DateTimeOffset.UtcNow, "zipPath and destinationPath are required.", "failure"));
        }

        var fullZip = Path.GetFullPath(zipPath);
        var fullDestination = Path.GetFullPath(destinationPath);
        Directory.CreateDirectory(fullDestination);
        ZipFile.ExtractToDirectory(fullZip, fullDestination, overwrite);
        var output = new { zipPath = fullZip, destinationPath = fullDestination };
        return Task.FromResult(StepExecutionResult.CreateSuccess(step.Id, Type, context.CurrentAttempt, startedAt, DateTimeOffset.UtcNow, "Archive extracted successfully.", output));
    }
}
