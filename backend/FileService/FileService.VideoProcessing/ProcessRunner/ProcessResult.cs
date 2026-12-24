namespace DirectoryService
{
    public record ProcessResult(int ExitCode, string StandardOutput, string StandardError);
}