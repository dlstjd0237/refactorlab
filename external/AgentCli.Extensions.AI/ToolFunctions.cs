using Microsoft.Extensions.AI;

namespace AgentCli.Extensions.AI;

internal static class ToolFunctions
{
    public static List<AIFunction> From(ChatOptions? chatOptions)
    {
        var functions = new List<AIFunction>();
        if (chatOptions?.Tools == null)
        {
            return functions;
        }
        foreach (var tool in chatOptions.Tools)
        {
            if (tool is ApprovalRequiredAIFunction)
            {
                throw new NotSupportedException($"Tool '{tool.Name}' requires approval, but the CLI runs tools without asking. Pass it without ApprovalRequiredAIFunction or leave it out.");
            }
            if (tool is AIFunction function)
            {
                functions.Add(function);
            }
        }
        return functions;
    }
}
