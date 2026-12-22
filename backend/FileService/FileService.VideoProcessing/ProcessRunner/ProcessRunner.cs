using System.Diagnostics;
using System.Text;
using CSharpFunctionalExtensions;
using Microsoft.Extensions.Logging;
using Shared.SharedKernel;

namespace DirectoryService.ProcessRunner;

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

        var outputBuilder = new StringBuilder();
        var errorBuilder = new StringBuilder();

        process.OutputDataReceived += (_, args) =>
        {
            if (args.Data is null)
                return;
            
            outputBuilder.AppendLine(args.Data);
            onOutput?.Invoke(args.Data);
        };
        
        process.ErrorDataReceived += (_, args) =>
        {
            if (args.Data is null)
                return;
            
            errorBuilder.AppendLine(args.Data);
            onOutput?.Invoke(args.Data);
        };

        _logger.LogInformation("Starting process: {FileName} {Arguments}", command.ExecutableFile, command.Arguments);
        
        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        try
        {
            await process.WaitForExitAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("Process failed: {FileName} {Arguments}",
                command.ExecutableFile,  command.Arguments);
            return Error.Failure("operation.canceled","Operation cancelled");
        }
        
        var result = new ProcessResult(process.ExitCode, outputBuilder.ToString(), errorBuilder.ToString());

        if (result.ExitCode != 0)
        {
            _logger.LogWarning("Process failed: {FileName} {Arguments} ExitCode: {ExitCode} Error: {Error}",
                command.ExecutableFile,  command.Arguments, result.ExitCode, result.StandardError);

            return FileErrors.ProcessFailed();
        }
            
        return result;
    }
}