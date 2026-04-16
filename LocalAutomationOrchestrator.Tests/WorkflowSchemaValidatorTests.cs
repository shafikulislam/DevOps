using System.Text.Json;
using LocalAutomationOrchestrator.Services;

namespace LocalAutomationOrchestrator.Tests;

public sealed class WorkflowSchemaValidatorTests
{
    [Fact]
    public void Validate_Returns_Error_For_Missing_Entry()
    {
        using var document = JsonDocument.Parse("""
        {
          "steps": {
            "step1": { "type": "command" }
          }
        }
        """);

        var validator = new WorkflowSchemaValidator();
        var errors = validator.Validate(document.RootElement);

        Assert.Contains(errors, error => error.Contains("entry", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Validate_Accepts_Minimal_Valid_Document()
    {
        using var document = JsonDocument.Parse("""
        {
          "entry": "step1",
          "steps": {
            "step1": { "type": "command" }
          }
        }
        """);

        var validator = new WorkflowSchemaValidator();
        var errors = validator.Validate(document.RootElement);

        Assert.Empty(errors);
    }
}
