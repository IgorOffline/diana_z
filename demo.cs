#:property LangVersion=11
#:property PublishAot=false
#:property Nullable=enable
#:property WarningsAsErrors=$(WarningsAsErrors);nullable
#:property NoWarn=$(NoWarn);CA2266
#:include test/test_common/Project.cs

// Checks the tools against tool/tool.sha256, then runs demo/main_demo/core.cs,
// which builds Diana from scratch and shows it:
// tool/dotnet-sdk-11.0.101/dotnet run demo.cs
// With --no-window after it, it stops before the part that opens windows and presses the mouse

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;

static class Demo
{
    static int Main(string[] args)
    {
        foreach (string arg in args)
        {
            if (arg != "--no-window")
            {
                Console.Error.WriteLine("demo.cs: the only option is --no-window");
                return 2;
            }
        }
        List<string> problems = ToolProblems();
        foreach (string problem in problems) Console.Error.WriteLine("demo.cs: " + problem);
        if (problems.Count > 0) return 1;
        return RunCore(args);
    }

    // Runs demo/main_demo/core.cs with the same options, and returns its exit code
    static int RunCore(string[] args)
    {
        ProcessStartInfo core = new ProcessStartInfo(Project.Dotnet);
        core.ArgumentList.Add("run");
        core.ArgumentList.Add(Path.Combine(Project.Root, "demo", "main_demo", "core.cs"));
        foreach (string arg in args) core.ArgumentList.Add(arg);
        // Turns off .NET's reports to Microsoft, its welcome text and its web server certificate
        core.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
        core.Environment["DOTNET_NOLOGO"] = "1";
        core.Environment["DOTNET_GENERATE_ASPNET_CERTIFICATE"] = "false";
        using (Process process = Process.Start(core)
            ?? throw new InvalidOperationException("could not start the core"))
        {
            process.WaitForExit();
            return process.ExitCode;
        }
    }

    // What is wrong with the tools, compared with tool.sha256;
    // the JDK and .NET are not in there, so their folders only have to exist
    static List<string> ToolProblems()
    {
        List<string> problems = new List<string>();
        string[] folders = { Project.Jdk, Project.DotnetSdk };
        foreach (string folder in folders)
        {
            if (!Directory.Exists(folder))
            {
                problems.Add("missing the folder " + folder + " (it is git-ignored)");
            }
        }

        SortedDictionary<string, string> expected = ReadHashes();
        foreach (string file in expected.Keys)
        {
            // tool.sha256 lists the taplo of every system, but only this system's is here,
            // so only a missing .jar or .nupkg is a problem
            if (!File.Exists(file))
            {
                if (file.EndsWith(".jar") || file.EndsWith(".nupkg"))
                {
                    problems.Add("missing " + file + " (it is git-ignored; download it first)");
                }
            }
            else if (Project.Sha256(file) != expected[file])
            {
                problems.Add(file + " is not the file that tool.sha256 expects");
            }
        }

        List<string> found = new List<string>();
        foreach (string folder in Directory.GetDirectories(Project.Tool, "taplo*"))
        {
            found.AddRange(Directory.GetFiles(folder, "taplo*"));
        }
        string packages = Path.Combine(Project.Tool, "nuget");
        if (Directory.Exists(packages)) found.AddRange(Directory.GetFiles(packages, "*.nupkg"));
        foreach (string file in found)
        {
            if (!expected.ContainsKey(file)) problems.Add(file + " is not listed in tool.sha256");
        }
        return problems;
    }

    // tool.sha256 has the lines of sha256sum: "<hash>  <file>"
    static SortedDictionary<string, string> ReadHashes()
    {
        SortedDictionary<string, string> hashes =
            new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (string line in File.ReadAllLines(Path.Combine(Project.Tool, "tool.sha256")))
        {
            int space = line.IndexOf(' ');
            string hash = line.Substring(0, space);
            string file = line.Substring(space).Trim();
            hashes.Add(Path.GetFullPath(file, Project.Tool), hash);
        }
        return hashes;
    }
}
