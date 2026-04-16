# Local Automation Orchestrator

Local Automation Orchestrator is a production-oriented .NET 8 workflow engine for executing local automation steps through a JSON-defined state machine.

## Features

- JSON workflow definitions with entry step, transitions, rollback, and variables
- Runtime template resolution using `{{var}}`, `{{runtime.executionId}}`, and `{{steps.stepId.field}}`
- Dependency-injected plugin model via `IStepHandler`
- Built-in handlers for command execution, zip, unzip, Windows service control, and HTTP checks
- Per-step retry and timeout policies
- Controlled failure behavior with step outputs and execution history persistence
- Lightweight schema validation before deserialization and semantic validation before execution

## Project Layout

- `Engine`: workflow execution engine
- `Models`: workflow and execution models
- `Handlers`: built-in step handlers
- `Services`: loading, validation, template resolution, history, handler resolution
- `Utils`: helper utilities

## Run a Workflow

```powershell
cd C:\Users\Singularity\OneDrive\Documents\DevOps\LocalAutomationOrchestrator

dotnet run -- run workflow.sample.json
```

Exit code `0` means success. Exit code `1` means validation failure or workflow failure.

## Workflow Shape

```json
{
  "name": "My Workflow",
  "entry": "start",
  "variables": {
    "serviceName": "Spooler"
  },
  "steps": {
    "start": {
      "type": "httpCheck",
      "timeoutSeconds": 30,
      "retry": {
        "maxAttempts": 2,
        "delaySeconds": 5
      },
      "inputs": {
        "url": "https://example.com",
        "expectedStatusCodes": [200]
      },
      "transitions": {
        "success": "nextStep",
        "failure": "rollbackStep"
      }
    }
  }
}
```

## Built-in Handler Types

- `command`: Runs PowerShell or CMD commands.
- `zip`: Creates a zip archive from a directory.
- `unzip`: Extracts a zip archive.
- `service`: Runs `sc.exe` actions against Windows services.
- `httpCheck`: Executes HTTP requests and validates status codes.

## Notes

- Execution history is written to `build/bin/net8.0/history/execution-history.jsonl`.
- The included `workflow.schema.json` documents the expected JSON shape.
- The build uses local `build/obj` and `build/bin` folders to avoid issues with default intermediates in this workspace.

## Tests

```powershell
cd C:\Users\Singularity\OneDrive\Documents\DevOps\LocalAutomationOrchestrator.Tests

dotnet test
```
