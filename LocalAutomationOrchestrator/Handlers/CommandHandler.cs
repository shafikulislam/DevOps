using System.Diagnostics;
using System.Text;
using LocalAutomationOrchestrator.Models;

namespace LocalAutomationOrchestrator.Handlers;

public sealed class CommandHandler : IStepHandler
{
    public string Type => "command";

    public async Task<StepExecutionResult> ExecuteAsync(WorkflowStep step, WorkflowExecutionContext context, CancellationToken cancellationToken)
    {
        var startedAt = DateTimeOffset.UtcNow;
        var shell = context.ResolveInput<string>(step, "shell")?.ToLowerInvariant() ?? "powershell";
        var command = context.ResolveInput<string>(step, "command");
        var workingDirectory = context.ResolveInput<string>(step, "workingDirectory");

        if (string.IsNullOrWhiteSpace(command))
        {
            return StepExecutionResult.CreateFailure(step.Id, Type, context.CurrentAttempt, startedAt, DateTimeOffset.UtcNow, "Command input is required.", "failure");
        }

        var fileName = shell switch
        {
            "cmd" => "cmd.exe",
            _ => "powershell.exe"
        };

        var arguments = shell switch
        {
            "cmd" => $"/c {command}",
            _ => $"-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command \"{command.Replace("\"", "\\\"")}\""
        };

        var psi = new ProcessStartInfo
        {
            FileName = fileName,
            Arguments = arguments,
            WorkingDirectory = string.IsNullOrWhiteSpace(workingDirectory) ? Environment.CurrentDirectory : workingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var process = new Process { StartInfo = psi };
        var stdout = new StringBuilder();
        var stderr = new StringBuilder();

        process.OutputDataReceived += (_, eventArgs) =>
        {
            if (eventArgs.Data is not null)
            {
                stdout.AppendLine(eventArgs.Data);
            }
        };

        process.ErrorDataReceived += (_, eventArgs) =>
        {
            if (eventArgs.Data is not null)
            {
                stderr.AppendLine(eventArgs.Data);
            }
        };

        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        await process.WaitForExitAsync(cancellationToken);

        var output = new { exitCode = process.ExitCode, stdout = stdout.ToString().Trim(), stderr = stderr.ToString().Trim() };
        return process.ExitCode == 0
            ? StepExecutionResult.CreateSuccess(step.Id, Type, context.CurrentAttempt, startedAt, DateTimeOffset.UtcNow, "Command executed successfully.", output)
            : StepExecutionResult.CreateFailure(step.Id, Type, context.CurrentAttempt, startedAt, DateTimeOffset.UtcNow, $"Command failed with exit code {process.ExitCode}.", "failure", output);
    }
}
