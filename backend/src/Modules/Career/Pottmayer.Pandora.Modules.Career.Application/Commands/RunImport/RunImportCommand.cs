using Pottmayer.Tars.Core.Cqrs.Commands;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.RunImport;

public sealed record RunImportInput;

/// <summary>
/// The import job's tick: fails the imports a restart left reading, then reads the oldest queued one. True when it
/// read one, so the job can come back at once.
/// </summary>
public sealed class RunImportCommand() : CommandBase<RunImportInput, bool>(new RunImportInput());
