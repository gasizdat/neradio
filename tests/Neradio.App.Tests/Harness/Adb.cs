using System.Diagnostics;

namespace Neradio.App.Tests.Harness;

internal static class Adb
{
    public static string Executable { get; } = Find();

    public static async Task<string> ShellAsync(string command)
    {
        var output = await RunBytesAsync(null, "shell", command);
        return System.Text.Encoding.UTF8.GetString(output);
    }

    // Through the phone's shell's standard input, so its quotes reach it as written.
    public static async Task<string> ScriptAsync(string script)
    {
        var input = System.Text.Encoding.UTF8.GetBytes(script);
        var output = await RunBytesAsync(input, "shell", "sh");
        return System.Text.Encoding.UTF8.GetString(output);
    }

    public static async Task<string> RunAsync(params string[] arguments)
    {
        var output = await RunBytesAsync(null, arguments);
        return System.Text.Encoding.UTF8.GetString(output);
    }

    // Standard output as it is, with the bytes to give the command on its standard input.
    public static async Task<byte[]> RunBytesAsync(byte[]? input, params string[] arguments)
    {
        using var process = Start(arguments, redirectInput: input is not null);
        if (input is not null)
        {
            await process.StandardInput.BaseStream.WriteAsync(input);
            process.StandardInput.Close();
        }
        using var output = new MemoryStream();
        var reading = process.StandardOutput.BaseStream.CopyToAsync(output);
        var errors = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        await reading;
        if (process.ExitCode != 0)
            throw new InvalidOperationException($"adb {string.Join(' ', arguments)} failed: {await errors}");
        return output.ToArray();
    }

    public static Process Start(string[] arguments, bool redirectInput = false)
    {
        var start = new ProcessStartInfo(Executable)
        {
            UseShellExecute = false,
            RedirectStandardInput = redirectInput,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var argument in arguments)
            start.ArgumentList.Add(argument);
        return Process.Start(start)!;
    }

    private static string Find()
    {
        var sdk = Environment.GetEnvironmentVariable("ANDROID_HOME") ?? @"C:\Program Files (x86)\Android\android-sdk";
        return Path.Combine(sdk, "platform-tools", "adb.exe");
    }
}
