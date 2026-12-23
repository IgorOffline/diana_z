#:property LangVersion=11
#:property PublishAot=false
#:property NoWarn=$(NoWarn);CA2266
#:include test/common/Project.cs

// Checks the tools against tool/tool.sha256, then runs demo/core.cs,
// which builds Diana from scratch and shows it:
// tool/dotnet-sdk-11.0.101/dotnet run demo.cs
// With --no-window after it, it stops before the part that opens windows and presses the mouse

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

if (args.Any(arg => arg != "--no-window"))
{
    Console.Error.WriteLine("demo.cs: the only option is --no-window");
    return 2;
}
var problems = ToolProblems().ToArray();
foreach (var problem in problems) Console.Error.WriteLine("demo.cs: " + problem);
if (problems.Length > 0) return 1;

var core = new ProcessStartInfo(Project.Dotnet)
{
    ArgumentList = { "run", Path.Combine(Project.Root, "demo", "core.cs") },
};
foreach (var arg in args) core.ArgumentList.Add(arg);
// .NET without its reports to Microsoft, its welcome text and its certificate for web servers
core.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
core.Environment["DOTNET_NOLOGO"] = "1";
core.Environment["DOTNET_GENERATE_ASPNET_CERTIFICATE"] = "false";
using var process = Process.Start(core)!;
process.WaitForExit();
return process.ExitCode;

// What is wrong with the tools, compared with tool.sha256;
// the JDK and .NET are not in there, so their folders only have to exist
static IEnumerable<string> ToolProblems()
{
    foreach (var folder in new[] { Project.Jdk, Project.DotnetSdk })
        if (!Directory.Exists(folder))
            yield return $"missing the folder {folder} (it is git-ignored)";

    // sha256sum lines: "<hash>  <file>"
    var expected = File.ReadLines(Path.Combine(Project.Tool, "tool.sha256"))
        .Select(line => line.Split(' ', 2, StringSplitOptions.TrimEntries))
        .ToDictionary(parts => Path.GetFullPath(parts[1], Project.Tool), parts => parts[0]);
    // Each system has its own taplo, so only the one that is here counts
    var taplos = Directory.GetDirectories(Project.Tool, "taplo*")
        .SelectMany(folder => Directory.GetFiles(folder, "taplo*"));
    foreach (var file in expected.Keys.Union(taplos).OrderBy(file => file, StringComparer.Ordinal))
    {
        if (!expected.TryGetValue(file, out var hash))
            yield return $"{file} is not listed in tool.sha256";
        else if (File.Exists(file))
        {
            if (Project.Sha256(file) != hash)
                yield return $"{file} is not the file that tool.sha256 expects";
        }
        else if (file.EndsWith(".jar"))
            yield return $"missing {file} (it is git-ignored; download it first)";
    }
}
