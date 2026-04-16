using System.Text.RegularExpressions;

namespace LocalAutomationOrchestrator.Services;

public sealed class TemplateResolver : ITemplateResolver
{
    private static readonly Regex TokenRegex = new("{{\\s*(?<token>[^{}\\s]+)\\s*}}", RegexOptions.Compiled);

    public string Resolve(string template, IReadOnlyDictionary<string, object?> globalVariables, IReadOnlyDictionary<string, object?> runtimeVariables, IReadOnlyDictionary<string, object?> stepOutputs)
    {
        if (string.IsNullOrWhiteSpace(template))
        {
            return template;
        }

        return TokenRegex.Replace(template, match =>
        {
            var token = match.Groups["token"].Value;
            var value = ResolveToken(token, globalVariables, runtimeVariables, stepOutputs);
            return value?.ToString() ?? string.Empty;
        });
    }

    private static object? ResolveToken(string token, IReadOnlyDictionary<string, object?> globalVariables, IReadOnlyDictionary<string, object?> runtimeVariables, IReadOnlyDictionary<string, object?> stepOutputs)
    {
        if (runtimeVariables.TryGetValue(token, out var runtimeValue))
        {
            return runtimeValue;
        }

        if (globalVariables.TryGetValue(token, out var globalValue))
        {
            return globalValue;
        }

        if (token.StartsWith("runtime.", StringComparison.OrdinalIgnoreCase) && runtimeVariables.TryGetValue(token["runtime.".Length..], out runtimeValue))
        {
            return runtimeValue;
        }

        if (token.StartsWith("steps.", StringComparison.OrdinalIgnoreCase))
        {
            return ResolveNestedValue(stepOutputs, token["steps.".Length..].Split('.'));
        }

        return ResolveNestedValue(globalVariables, token.Split('.'));
    }

    private static object? ResolveNestedValue(IReadOnlyDictionary<string, object?> root, IReadOnlyList<string> path)
    {
        if (path.Count == 0)
        {
            return null;
        }

        if (!root.TryGetValue(path[0], out var current))
        {
            return null;
        }

        for (var index = 1; index < path.Count; index++)
        {
            if (current is IReadOnlyDictionary<string, object?> readOnlyDictionary)
            {
                current = readOnlyDictionary.TryGetValue(path[index], out var next) ? next : null;
            }
            else if (current is Dictionary<string, object?> dictionary)
            {
                current = dictionary.TryGetValue(path[index], out var next) ? next : null;
            }
            else
            {
                return null;
            }
        }

        return current;
    }
}
