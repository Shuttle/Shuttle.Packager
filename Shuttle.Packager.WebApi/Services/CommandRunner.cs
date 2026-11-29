using System.Diagnostics;
using System.Text;

namespace Shuttle.Packager.WebApi.Services;

public class CommandRunner : ICommandRunner
{
    public async Task<CommandResult> ExecuteAsync(string arguments, CancellationToken cancellationToken = default)
    {
        using var process = new Process
        {
            StartInfo = new()
            {
                Arguments = arguments,
                FileName = "dotnet",
                CreateNoWindow = true,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false
            },
            EnableRaisingEvents = true
        };

        var log = new StringBuilder();

        void Append(string? data)
        {
            if (data == null)
            {
                return;
            }

            lock (log)
            {
                log.AppendLine(data);
            }
        }

        process.OutputDataReceived += (_, args) => Append(args.Data);
        process.ErrorDataReceived += (_, args) => Append(args.Data);

        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        await process.WaitForExitAsync(cancellationToken);

        return new(log.ToString(), process.ExitCode != 0);
    }
}
