using System.Diagnostics;
using LocalAutomationOrchestrator.Models;

namespace LocalAutomationOrchestrator.Handlers;

public sealed class ServiceHandler : IStepHandler
{
    public string Type => "service";

    public async Task<StepExecutionResult> ExecuteAsync(WorkflowStep step, WorkflowExecutionContext context, CancellationToken cancellationToken)
    {
        var startedAt = DateTimeOffset.UtcNow;
        var serviceName = context.ResolveInput<string>(step, "serviceName");
        var action = context.ResolveInput<string>(step, "action")?.ToLowerInvariant() ?? "query";

        if (string.IsNullOrWhiteSpace(serviceName))
        {
            return StepExecutionResult.CreateFailure(step.Id, Type, context.CurrentAttempt, startedAt, DateTimeOffset.UtcNow, "serviceName is required.", "failure");
        }

        var arguments = action switch
        {
            "start" => $"start \"{serviceName}\"",
            "stop" => $"stop \"{serviceName}\"",
            _ => $"query \"{serviceName}\""
        };

        var result = await RunScAsync(arguments, cancellationToken);
        if (action == "restart" && result.ExitCode == 0)
        {
            result = await RunScAsync($"start \"{serviceName}\"", cancellationToken);
        }

        var output = new { serviceName, action, result.ExitCode, result.StdOut, result.StdErr };
        return result.ExitCode == 0
            ? StepExecutionResult.CreateSuccess(step.Id, Type, context.CurrentAttempt, startedAt, DateTimeOffset.UtcNow, $"Service action '{action}' completed.", output)
            : StepExecutionResult.CreateFailure(step.Id, Type, context.CurrentAttempt, startedAt, DateTimeOffset.UtcNow, $"Service action '{action}' failed.", "failure", output);
    }

    private static async Task<(int ExitCode, string StdOut, string StdErr)> RunScAsync(string arguments, CancellationToken cancellationToken)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "cmd.exe",
            Arguments = $"/c sc.exe {arguments}",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var process = Process.Start(psi) ?? throw new InvalidOperationException("Unable to start sc.exe.");
        var stdoutTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var stderrTask = process.StandardError.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken);
        return (process.ExitCode, await stdoutTask, await stderrTask);
    }
}
