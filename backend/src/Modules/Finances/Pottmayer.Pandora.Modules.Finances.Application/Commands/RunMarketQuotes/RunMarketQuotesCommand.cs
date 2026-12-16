using Pottmayer.Tars.Core.Cqrs.Commands;

namespace Pottmayer.Pandora.Modules.Finances.Application.Commands.RunMarketQuotes;

public sealed record RunMarketQuotesInput;

/// <summary>
/// The daily quotes job: fetches every symbol and index the open positions use, once for all users, and writes
/// each position's generated value. Returns how many values were written.
/// </summary>
public sealed class RunMarketQuotesCommand(RunMarketQuotesInput input) : CommandBase<RunMarketQuotesInput, int>(input);
