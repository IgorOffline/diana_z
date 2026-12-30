using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using NUnit.Framework;

/// <summary>Our Java uses Optional rightly: compiler/check/OptionalCheck.java, a javac plugin,
/// turns the uses that compile but are almost surely wrong into errors</summary>
[TestFixture]
public class OptionalTest
{
    private static readonly string plugin =
        Path.Combine(Project.Root, "compiler", "check", "OptionalCheck.java");

    // Where the plugin is compiled to, and where the checked Java goes, which nobody needs
    private string folder = "";
    private string pluginClasses = "";

    [OneTimeSetUp]
    public void CompileThePlugin()
    {
        folder = Directory.CreateTempSubdirectory("diana_optional_").FullName;
        pluginClasses = Path.Combine(folder, "plugin");
        CommandResult result = Javac("-d", pluginClasses, plugin);
        Assert.That(result.ExitCode, Is.EqualTo(0), result.Output);
        // javac finds a plugin by this file on its -processorpath
        string services = Path.Combine(pluginClasses, "META-INF", "services");
        Directory.CreateDirectory(services);
        File.WriteAllText(Path.Combine(services, "com.sun.source.util.Plugin"),
            "compiler.check.OptionalCheck\n");
    }

    [OneTimeTearDown]
    public void RemoveTheFolder()
    {
        if (folder != "") Directory.Delete(folder, true);
    }

    // All our Java, checked against the lexers and parsers that the demo has built
    [Test]
    public void OurJavaUsesOptionalRightly()
    {
        List<string> sources = NullTest.Sources(".java");
        Assert.That(sources, Has.Member(plugin));
        CommandResult result = Check(sources.ToArray());
        Assert.That(result.ExitCode, Is.EqualTo(0), result.Output);
    }

    // A file with each kind of mistake, so that a change to the plugin cannot quietly turn
    // one of its checks off
    [Test]
    public void TheCheckFindsEachMistake()
    {
        string probe = Path.Combine(folder, "Probe.java");
        File.WriteAllLines(probe, new string[]
        {
            "import java.util.*;",
            "class ProbeParser { static class Part { Object field; Object part() { return 1; } } }",
            "class Probe {",
            "  Map<String, String> map = new HashMap<String, String>();",
            "  void all(Optional<String> name, ProbeParser.Part part, List<String> list) {",
            "    String text = \"name: \" + name;",
            "    text += name;",
            "    boolean same = name == Optional.of(\"a\");",
            "    boolean isText = name instanceof Object;",
            "    Object missing = null;",
            "    boolean found = list.contains(name);",
            "    boolean equal = Objects.equals(name, \"a\");",
            "    boolean isA = \"a\".equals(name);",
            "    Optional<Object> field = Optional.of(part.field);",
            "    Optional<Object> got = Optional.of(part.part());",
            "    Optional<String> value = Optional.of(map.get(\"a\"));",
            "  }",
            "  void fine(Optional<String> name, ProbeParser.Part part) {",
            "    String text = \"name: \" + name.orElse(\"\");",
            "    boolean isA = name.equals(Optional.of(\"a\"));",
            "    Optional<Object> field = Optional.ofNullable(part.field);",
            "    Optional<String> value = Optional.ofNullable(map.get(\"a\"));",
            "  }",
            "}",
        });
        string output = Check(probe).Output;
        string[] expected =
        {
            "Probe.java:6: error: an Optional is written into text",
            "Probe.java:7: error: an Optional is written into text",
            "Probe.java:8: error: == and != on an Optional",
            "Probe.java:9: error: instanceof on an Optional",
            "Probe.java:10: error: a raw null",
            "Probe.java:11: error: an Optional given to java.util.List.contains",
            "Probe.java:12: error: an Optional given to java.util.Objects.equals",
            "Probe.java:13: error: equals between an Optional and a value",
            "Probe.java:14: error: Optional.of on a part of the parse tree",
            "Probe.java:15: error: Optional.of on a part of the parse tree",
            "Probe.java:16: error: Optional.of on a map lookup",
        };
        foreach (string mistake in expected) Assert.That(output, Does.Contain(mistake));
        // Each mistake once, and nothing from the fine method
        Assert.That(output, Does.Contain(expected.Length + " errors"));
    }

    // javac with the plugin, which writes each mistake as an error
    private CommandResult Check(params string[] sources)
    {
        string[] antlr = Directory.GetFiles(Project.Tool, "antlr-*.jar");
        string classes = Path.Combine(Project.Root, "target", "java", "classes");
        List<string> arguments = new List<string>
        {
            "-processorpath", pluginClasses, "-Xplugin:OptionalCheck", "-Xmaxerrs", "1000",
            "-implicit:none", "-cp", classes + Path.PathSeparator + antlr[0],
            "-d", Path.Combine(folder, "checked"),
        };
        arguments.AddRange(sources);
        return Javac(arguments.ToArray());
    }

    // What javac says, which it writes to standard error
    private static CommandResult Javac(params string[] arguments)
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
