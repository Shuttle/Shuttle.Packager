namespace Shuttle.Packager.WebApi.Services;

public record CommandResult(string Log, bool Failed);

public interface ICommandRunner
{
    /// <summary>
    /// Runs <c>dotnet</c> with the given arguments, capturing both standard output and standard error.
    /// </summary>
    Task<CommandResult> ExecuteAsync(string arguments, CancellationToken cancellationToken = default);
}
