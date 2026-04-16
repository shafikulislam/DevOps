using LocalAutomationOrchestrator.Models;

namespace LocalAutomationOrchestrator.Handlers;

public sealed class HttpCheckHandler : IStepHandler
{
    private readonly IHttpClientFactory _httpClientFactory;

    public HttpCheckHandler(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    public string Type => "httpCheck";

    public async Task<StepExecutionResult> ExecuteAsync(WorkflowStep step, WorkflowExecutionContext context, CancellationToken cancellationToken)
    {
        var startedAt = DateTimeOffset.UtcNow;
        var url = context.ResolveInput<string>(step, "url");
        var method = context.ResolveInput<string>(step, "method") ?? "GET";
        var expectedStatusCodes = context.ResolveInput<List<int>>(step, "expectedStatusCodes") ?? new List<int> { 200 };
        var headers = context.ResolveInput<Dictionary<string, string>>(step, "headers") ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        if (string.IsNullOrWhiteSpace(url))
        {
            return StepExecutionResult.CreateFailure(step.Id, Type, context.CurrentAttempt, startedAt, DateTimeOffset.UtcNow, "url is required.", "failure");
        }

        var client = _httpClientFactory.CreateClient(Type);
        using var request = new HttpRequestMessage(new HttpMethod(method), url);
        foreach (var header in headers)
        {
            request.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }

        using var response = await client.SendAsync(request, cancellationToken);
        var content = await response.Content.ReadAsStringAsync(cancellationToken);
        var isSuccess = expectedStatusCodes.Contains((int)response.StatusCode);
        var output = new
        {
            url,
            method,
            statusCode = (int)response.StatusCode,
            reasonPhrase = response.ReasonPhrase ?? response.StatusCode.ToString(),
            isExpected = isSuccess,
            body = content.Length > 2000 ? content[..2000] : content
        };

        return isSuccess
            ? StepExecutionResult.CreateSuccess(step.Id, Type, context.CurrentAttempt, startedAt, DateTimeOffset.UtcNow, "HTTP check succeeded.", output)
            : StepExecutionResult.CreateFailure(step.Id, Type, context.CurrentAttempt, startedAt, DateTimeOffset.UtcNow, $"HTTP check returned {(int)response.StatusCode} ({response.StatusCode}).", "failure", output);
    }
}
