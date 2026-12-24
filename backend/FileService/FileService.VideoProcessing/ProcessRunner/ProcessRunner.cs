using System.Diagnostics;
using CSharpFunctionalExtensions;
using Microsoft.Extensions.Logging;
using Shared.SharedKernel;

namespace DirectoryService
{
    public class ProcessRunner : IProcessRunner
    {
        private readonly ILogger<ProcessRunner> _logger;

        public ProcessRunner(ILogger<ProcessRunner> logger)
        {
            _logger = logger;
        }
        public async Task<Result<ProcessResult, Error>> RunAsync(ProcessCommand command, Action<string>? onOutput = null,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(command.ExecutableFile))
            {
                return Error.Failure(
                    "process.executable.required",
                    "The process executable path is empty. Check VideoProcessing:FfmpegPath and VideoProcessing:FfprobePath configuration.");
            }

            using var process = new Process();
            process.StartInfo = new ProcessStartInfo
            {
                FileName = command.ExecutableFile,
                Arguments = command.NormalizedArguments,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };

            _logger.LogInformation("Starting process: {FileName} {Arguments}", command.ExecutableFile, command.Arguments);

            try
            {
                process.Start();
            }
            catch (OperationCanceledException)
            {
                if (!process.HasExited)
                    process.Kill(entireProcessTree: true);

                await process.WaitForExitAsync(CancellationToken.None);
                _logger.LogWarning("Process failed: {FileName} {Arguments}",
                    command.ExecutableFile,  command.Arguments);
                return Error.Failure("operation.canceled","Operation cancelled");
            }
            
            Task<string> standardOutputTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
            Task<string> standardErrorTask = process.StandardError.ReadToEndAsync(cancellationToken);

            try
            {
                await process.WaitForExitAsync(cancellationToken);
            }
            catch (OperationCanceledException)
            {
                if (!process.HasExited)
                    process.Kill(entireProcessTree: true);

                await process.WaitForExitAsync(CancellationToken.None);
                _logger.LogWarning("Process failed: {FileName} {Arguments}",
                    command.ExecutableFile,  command.Arguments);
                return Error.Failure("operation.canceled","Operation cancelled");
            }

            string standardOutput = await standardOutputTask;
            string standardError = await standardErrorTask;
            if (onOutput is not null)
            {
                foreach (string line in standardOutput.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries))
                    onOutput(line);
                foreach (string line in standardError.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries))
                    onOutput(line);
            }

            var result = new ProcessResult(process.ExitCode, standardOutput, standardError);

            if (result.ExitCode != 0)
            {
                _logger.LogWarning("Process failed: {FileName} {Arguments} ExitCode: {ExitCode} Error: {Error}",
                    command.ExecutableFile,  command.Arguments, result.ExitCode, result.StandardError);

                return FileErrors.ProcessFailed();
            }
            
            return result;
        }
    }
}
