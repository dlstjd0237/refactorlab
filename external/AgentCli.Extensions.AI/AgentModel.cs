namespace AgentCli.Extensions.AI;

/// <param name="Id">Pass this as <c>ChatOptions.ModelId</c>.</param>
/// <param name="DisplayName">Name to show to people, for example "Opus 5.5".</param>
/// <param name="SupportedEfforts">Values accepted as the effort, for example "low" or "max". Empty when the model has no effort setting.</param>
/// <param name="DefaultEffort">Null when the CLI does not report it for this model.</param>
/// <param name="IsDefault">The model the CLI uses when <c>ModelId</c> is not set.</param>
public sealed record AgentModel(string Id, string DisplayName, IReadOnlyList<string> SupportedEfforts, string? DefaultEffort, bool IsDefault);
