using Microsoft.Extensions.AI;

namespace AgentCli.Extensions.AI;

internal static class EffortNames
{
    public const string AdditionalPropertyName = "effort";

    public static string? From(ChatOptions? options)
    {
        if (options?.AdditionalProperties?.TryGetValue(AdditionalPropertyName, out var effort) == true && effort is string effortName)
        {
            return effortName;
        }
        return options?.Reasoning?.Effort switch
        {
            ReasoningEffort.Low => "low",
            ReasoningEffort.Medium => "medium",
            ReasoningEffort.High => "high",
            ReasoningEffort.ExtraHigh => "xhigh",
            _ => null,
        };
    }
}
