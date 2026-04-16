using LocalAutomationOrchestrator.Engine;
using LocalAutomationOrchestrator.Handlers;
using LocalAutomationOrchestrator.Models;
using LocalAutomationOrchestrator.Services;
using Microsoft.Extensions.Logging.Abstractions;

namespace LocalAutomationOrchestrator.Tests;

public sealed class WorkflowRunnerTests
{
    [Fact]
    public async Task RunAsync_Uses_Rollback_When_Step_Fails()
    {
        var workflow = new WorkflowDefinition
        {
            Name = "rollback-test",
            EntryStepId = "main",
            Steps = new Dictionary<string, WorkflowStep>
            {
                ["main"] = new()
                {
                    Id = "main",
                    Type = "fakeFail",
                    RollbackStepId = "rollback"
                },
                ["rollback"] = new()
                {
                    Id = "rollback",
                    Type = "fakeSuccess"
                }
            }
        };

        var resolver = new StepHandlerResolver(new IStepHandler[]
        {
            new FakeFailHandler(),
            new FakeSuccessHandler()
        });

        var runner = new WorkflowRunner(resolver, new WorkflowValidator(), new InMemoryExecutionHistoryStore(), NullLogger<WorkflowRunner>.Instance);
        var result = await runner.RunAsync(workflow, "workflow.json", CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(2, result.StepResults.Count);
        Assert.Equal("main", result.StepResults[0].StepId);
        Assert.Equal("rollback", result.StepResults[1].StepId);
    }

    [Fact]
    public async Task RunAsync_Returns_Controlled_Failure_For_Unknown_Handler()
    {
        var workflow = new WorkflowDefinition
        {
            Name = "unknown-handler",
            EntryStepId = "main",
            Steps = new Dictionary<string, WorkflowStep>
            {
                ["main"] = new()
                {
                    Id = "main",
                    Type = "doesNotExist"
                }
            }
        };

        var runner = new WorkflowRunner(new StepHandlerResolver(Array.Empty<IStepHandler>()), new WorkflowValidator(), new InMemoryExecutionHistoryStore(), NullLogger<WorkflowRunner>.Instance);
        var result = await runner.RunAsync(workflow, "workflow.json", CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Single(result.StepResults);
        Assert.Contains("No handler is registered", result.StepResults[0].Message);
    }

    private sealed class FakeFailHandler : IStepHandler
    {
        public string Type => "fakeFail";

        public Task<StepExecutionResult> ExecuteAsync(WorkflowStep step, WorkflowExecutionContext context, CancellationToken cancellationToken)
        {
            return Task.FromResult(StepExecutionResult.CreateFailure(step.Id, Type, context.CurrentAttempt, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "forced failure", "failure"));
        }
    }

    private sealed class FakeSuccessHandler : IStepHandler
    {
        public string Type => "fakeSuccess";

        public Task<StepExecutionResult> ExecuteAsync(WorkflowStep step, WorkflowExecutionContext context, CancellationToken cancellationToken)
        {
            return Task.FromResult(StepExecutionResult.CreateSuccess(step.Id, Type, context.CurrentAttempt, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "rollback ok"));
        }
    }

    private sealed class InMemoryExecutionHistoryStore : IExecutionHistoryStore
    {
        public Task AppendAsync(ExecutionHistoryRecord record, CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
