using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;

/// <summary>Where Diana is, and running its tools</summary>
static class Project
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
        var (exitCode, output) = Try(program, arguments);
        return exitCode == 0 ? output : throw new Exception($"{program} ended with {exitCode}");
    }

    /// <summary>The same for a command that may fail</summary>
    public static (int ExitCode, string Output) Try(string program, params string[] arguments)
    {
        var info = new ProcessStartInfo(program)
        {
            WorkingDirectory = Root,
            RedirectStandardOutput = true,
        };
        foreach (var argument in arguments) info.ArgumentList.Add(argument);
        using var process = Process.Start(info)!;
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return (process.ExitCode, output);
    }

    /// <summary>A program of the JDK in tool, such as java or javac</summary>
    public static string JdkTool(string name)
    {
        // macOS tarballs nest the JDK in Contents/Home
        var nested = Path.Combine(Jdk, "Contents", "Home");
        return Path.Combine(Directory.Exists(nested) ? nested : Jdk, "bin", name);
    }

    /// <summary>The file's fingerprint, as sha256sum writes it</summary>
    public static string Sha256(string file) =>
        Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(file))).ToLowerInvariant();

    static string ThisFolder([CallerFilePath] string file = "") => Path.GetDirectoryName(file)!;
}
