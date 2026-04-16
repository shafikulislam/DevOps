using System.Text.Json;
using LocalAutomationOrchestrator.Models;

namespace LocalAutomationOrchestrator.Services;

public sealed class ExecutionHistoryStore : IExecutionHistoryStore
{
    private static readonly JsonSerializerOptions SerializerOptions = new() { WriteIndented = false };

    public async Task AppendAsync(ExecutionHistoryRecord record, CancellationToken cancellationToken)
    {
        var historyDirectory = Path.Combine(AppContext.BaseDirectory, "history");
        Directory.CreateDirectory(historyDirectory);
        var historyFile = Path.Combine(historyDirectory, "execution-history.jsonl");
        var line = JsonSerializer.Serialize(record, SerializerOptions) + Environment.NewLine;
        await File.AppendAllTextAsync(historyFile, line, cancellationToken);
    }
}
