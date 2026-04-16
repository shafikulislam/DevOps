using System.Text.Json;
using LocalAutomationOrchestrator.Services;

namespace LocalAutomationOrchestrator.Tests;

public sealed class TemplateResolverTests
{
    [Fact]
    public void Resolve_Replaces_Global_Runtime_And_Step_Tokens()
    {
        var resolver = new TemplateResolver();
        var globals = new Dictionary<string, object?> { ["env"] = "prod" };
        var runtime = new Dictionary<string, object?> { ["executionId"] = "abc123" };
        var steps = new Dictionary<string, object?>
        {
            ["check"] = new Dictionary<string, object?> { ["statusCode"] = 200 }
        };

        var result = resolver.Resolve("{{env}}-{{runtime.executionId}}-{{steps.check.statusCode}}", globals, runtime, steps);

        Assert.Equal("prod-abc123-200", result);
    }
}
