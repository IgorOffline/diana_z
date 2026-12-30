using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;

/// <summary>What a command left behind: its exit code, and what it wrote to standard output
/// </summary>
public class CommandResult
{
    public readonly int ExitCode;
    public readonly string Output;

    public CommandResult(int exitCode, string output)
    {
        ExitCode = exitCode;
        Output = output;
    }
}

/// <summary>Where Diana is, and running its tools</summary>
public static class Project
{
    public static readonly string Root =
        Path.GetFullPath(Path.Combine(ThisFolder(), "..", ".."));

    public static readonly string Tool = Path.Combine(Root, "tool");
    public static readonly string Jdk = Path.Combine(Tool, "jdk-25.0.5.1+2");
    public static readonly string DotnetSdk = Path.Combine(Tool, "dotnet-sdk-11.0.101");
    public static readonly string Dotnet = Path.Combine(DotnetSdk, "dotnet");

    /// <summary>What a command writes to standard output when it is run in the root folder
    /// </summary>
    public static string Run(string program, params string[] arguments)
    {
        CommandResult result = Try(program, arguments);
        if (result.ExitCode != 0)
        {
            throw new Exception(program + " ended with " + result.ExitCode);
        }
        return result.Output;
    }

    /// <summary>The same for a command that may fail</summary>
    public static CommandResult Try(string program, params string[] arguments)
    {
        ProcessStartInfo info = new ProcessStartInfo(program);
        info.WorkingDirectory = Root;
        info.RedirectStandardOutput = true;
        foreach (string argument in arguments) info.ArgumentList.Add(argument);
        using (Process process = Process.Start(info)
            ?? throw new InvalidOperationException("could not start " + info.FileName))
        {
            string output = process.StandardOutput.ReadToEnd();
            process.WaitForExit();
            return new CommandResult(process.ExitCode, output);
        }
    }

    /// <summary>A program of the JDK in tool, such as java or javac</summary>
    public static string JdkTool(string name)
    {
        // macOS tarballs nest the JDK in Contents/Home
        string nested = Path.Combine(Jdk, "Contents", "Home");
        string home = Directory.Exists(nested) ? nested : Jdk;
        return Path.Combine(home, "bin", name);
    }

    /// <summary>The file's fingerprint, as sha256sum writes it</summary>
    public static string Sha256(string file)
    {
        byte[] hash = SHA256.HashData(File.ReadAllBytes(file));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    // The compiler fills in the path of this file
    static string ThisFolder([CallerFilePath] string file = "")
    {
        return Path.GetDirectoryName(file)
            ?? throw new InvalidOperationException(file + " has no folder");
    }
}
