using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;

/// <summary>One of the javac plugins in compiler/check, such as OptionalCheck, compiled into a
/// folder of its own, and javac run with it</summary>
public class JavacPlugin
{
    /// <summary>Where the plugin is, and where the Java it checks goes, which nobody needs
    /// </summary>
    public readonly string Folder;
    readonly string name;
    readonly string classes;

    public JavacPlugin(string name)
    {
        this.name = name;
        Folder = Directory.CreateTempSubdirectory("diana_" + name + "_").FullName;
        classes = Path.Combine(Folder, "plugin");
        CommandResult result = Javac("-d", classes, Source(name));
        if (result.ExitCode != 0)
        {
            throw new Exception(name + " does not compile:\n" + result.Output);
        }
        // javac finds a plugin by this file on its -processorpath
        string services = Path.Combine(classes, "META-INF", "services");
        Directory.CreateDirectory(services);
        File.WriteAllText(Path.Combine(services, "com.sun.source.util.Plugin"),
            "compiler.check." + name + "\n");
    }

    /// <summary>The plugin's own Java file</summary>
    public static string Source(string name)
    {
        return Path.Combine(Project.Root, "compiler", "check", name + ".java");
    }

    public void Remove()
    {
        Directory.Delete(Folder, true);
    }

    /// <summary>javac with the plugin, which writes each mistake as an error; the lexers and
    /// parsers are those that the demo has built</summary>
    public CommandResult Check(params string[] sources)
    {
        string[] antlr = Directory.GetFiles(Project.Tool, "antlr-*.jar");
        string built = Path.Combine(Project.Root, "target", "java", "classes");
        List<string> arguments = new List<string>
        {
            "-processorpath", classes, "-Xplugin:" + name, "-Xmaxerrs", "1000",
            "-implicit:none", "-cp", built + Path.PathSeparator + antlr[0],
            "-d", Path.Combine(Folder, "checked"),
        };
        arguments.AddRange(sources);
        return Javac(arguments.ToArray());
    }

    /// <summary>The same for a file written just for the test</summary>
    public CommandResult CheckLines(string fileName, string[] lines)
    {
        string file = Path.Combine(Folder, fileName);
        File.WriteAllLines(file, lines);
        return Check(file);
    }

    // What javac says, which it writes to standard error
    static CommandResult Javac(params string[] arguments)
    {
        ProcessStartInfo info = new ProcessStartInfo(Project.JdkTool("javac"));
        info.WorkingDirectory = Project.Root;
        info.RedirectStandardError = true;
        foreach (string argument in arguments) info.ArgumentList.Add(argument);
        using (Process process = Process.Start(info)
            ?? throw new InvalidOperationException("could not start javac"))
        {
            string output = process.StandardError.ReadToEnd();
            process.WaitForExit();
            return new CommandResult(process.ExitCode, output);
        }
    }
}
