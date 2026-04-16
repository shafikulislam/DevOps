using System.IO.Compression;
using LocalAutomationOrchestrator.Models;

namespace LocalAutomationOrchestrator.Handlers;

public sealed class FileZipHandler : IStepHandler
{
    public string Type => "zip";

    public Task<StepExecutionResult> ExecuteAsync(WorkflowStep step, WorkflowExecutionContext context, CancellationToken cancellationToken)
    {
        var startedAt = DateTimeOffset.UtcNow;
        var sourcePath = context.ResolveInput<string>(step, "sourcePath");
        var destinationPath = context.ResolveInput<string>(step, "destinationPath");
        var overwrite = context.ResolveInput<bool?>(step, "overwrite") ?? true;
        var includeBaseDirectory = context.ResolveInput<bool?>(step, "includeBaseDirectory") ?? false;

        if (string.IsNullOrWhiteSpace(sourcePath) || string.IsNullOrWhiteSpace(destinationPath))
        {
            return Task.FromResult(StepExecutionResult.CreateFailure(step.Id, Type, context.CurrentAttempt, startedAt, DateTimeOffset.UtcNow, "sourcePath and destinationPath are required.", "failure"));
        }

        var fullSource = Path.GetFullPath(sourcePath);
        var fullDestination = Path.GetFullPath(destinationPath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullDestination) ?? Environment.CurrentDirectory);
        if (File.Exists(fullDestination) && overwrite)
        {
            File.Delete(fullDestination);
        }

        var stagingArchive = NeedsStaging(fullSource, fullDestination)
            ? Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.zip")
            : fullDestination;

        ZipFile.CreateFromDirectory(fullSource, stagingArchive, CompressionLevel.Optimal, includeBaseDirectory);

        if (!string.Equals(stagingArchive, fullDestination, StringComparison.OrdinalIgnoreCase))
        {
            File.Move(stagingArchive, fullDestination, overwrite);
        }

        var output = new { sourcePath = fullSource, destinationPath = fullDestination };
        return Task.FromResult(StepExecutionResult.CreateSuccess(step.Id, Type, context.CurrentAttempt, startedAt, DateTimeOffset.UtcNow, "Archive created successfully.", output));
    }

    private static bool NeedsStaging(string sourceDirectory, string destinationFile)
    {
        var sourceRoot = Path.TrimEndingDirectorySeparator(sourceDirectory) + Path.DirectorySeparatorChar;
        return destinationFile.StartsWith(sourceRoot, StringComparison.OrdinalIgnoreCase);
    }
}
