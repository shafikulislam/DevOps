using LocalAutomationOrchestrator.Engine;
using LocalAutomationOrchestrator.Handlers;
using LocalAutomationOrchestrator.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace LocalAutomationOrchestrator;

public static class Program
{
    public static async Task<int> Main(string[] args)
    {
        if (args.Length != 2 || !string.Equals(args[0], "run", StringComparison.OrdinalIgnoreCase))
        {
            Console.Error.WriteLine("Usage: LocalAutomationOrchestrator run <workflow.json>");
            return 1;
        }

        using IHost host = Host.CreateDefaultBuilder(args)
            .ConfigureLogging(logging =>
            {
                logging.ClearProviders();
                logging.AddSimpleConsole(options =>
                {
                    options.SingleLine = true;
                    options.TimestampFormat = "yyyy-MM-dd HH:mm:ss ";
                });
            })
            .ConfigureServices(services =>
            {
                services.AddHttpClient();
                services.AddSingleton<IWorkflowSchemaValidator, WorkflowSchemaValidator>();
                services.AddSingleton<IWorkflowLoader, WorkflowLoader>();
                services.AddSingleton<IWorkflowValidator, WorkflowValidator>();
                services.AddSingleton<ITemplateResolver, TemplateResolver>();
                services.AddSingleton<IStepHandlerResolver, StepHandlerResolver>();
                services.AddSingleton<IExecutionHistoryStore, ExecutionHistoryStore>();
                services.AddSingleton<WorkflowRunner>();

                services.AddSingleton<IStepHandler, CommandHandler>();
                services.AddSingleton<IStepHandler, FileZipHandler>();
                services.AddSingleton<IStepHandler, FileUnzipHandler>();
                services.AddSingleton<IStepHandler, ServiceHandler>();
                services.AddSingleton<IStepHandler, HttpCheckHandler>();
            })
            .Build();

        var logger = host.Services.GetRequiredService<ILoggerFactory>().CreateLogger("Cli");
        var loader = host.Services.GetRequiredService<IWorkflowLoader>();
        var runner = host.Services.GetRequiredService<WorkflowRunner>();

        try
        {
            var workflow = await loader.LoadAsync(args[1], CancellationToken.None);
            var result = await runner.RunAsync(workflow, args[1], CancellationToken.None);

            if (result.ValidationErrors.Count > 0)
            {
                foreach (var error in result.ValidationErrors)
                {
                    logger.LogError("Validation error: {Error}", error);
                }
            }

            logger.LogInformation(
                "Workflow finished. Success={Success} StepsExecuted={StepsExecuted} FailedSteps={FailedSteps}",
                result.Succeeded,
                result.StepResults.Count,
                result.StepResults.Count(step => !step.Succeeded));

            return result.Succeeded ? 0 : 1;
        }
        catch (WorkflowLoadException exception)
        {
            foreach (var error in exception.Errors)
            {
                logger.LogError("Workflow load error: {Error}", error);
            }

            return 1;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Workflow execution failed before start.");
            return 1;
        }
    }
}
