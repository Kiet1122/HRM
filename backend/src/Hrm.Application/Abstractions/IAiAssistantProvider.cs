namespace Hrm.Application.Abstractions;

public sealed record AiAssistantCompletion(string Provider, string Model, string Content);

public interface IAiAssistantProvider
{
    Task<AiAssistantCompletion> CompleteAsync(
        string systemPrompt,
        string userPrompt,
        CancellationToken cancellationToken);
}
