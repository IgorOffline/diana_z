using System;
using System.Collections.Generic;
using NUnit.Framework;

/// <summary>Each switch in our Java is a function of its own: compiler/check/SwitchCheck.java, a
/// javac plugin, turns a switch with anything before or after it, and a case that ends with break
/// or continue or falls into the next one, into errors</summary>
[TestFixture]
public class SwitchTest
{
    private JavacPlugin? plugin;

    [OneTimeSetUp]
    public void CompileThePlugin()
    {
        plugin = new JavacPlugin("SwitchCheck");
    }

    [OneTimeTearDown]
    public void RemoveIt()
    {
        if (plugin is not null) plugin.Remove();
    }

    [Test]
    public void EachSwitchInOurJavaIsAFunctionOfItsOwn()
    {
        List<string> sources = NullTest.Sources(".java");
        Assert.That(sources, Has.Member(JavacPlugin.Source("SwitchCheck")));
        CommandResult result = Plugin().Check(sources.ToArray());
        Assert.That(result.ExitCode, Is.EqualTo(0), result.Output);
    }

    // A file with each kind of mistake, so that a change to the plugin cannot quietly turn
    // one of its checks off
    [Test]
    public void TheCheckFindsEachMistake()
    {
        string output = Plugin().CheckLines("Probe.java", new string[]
        {
            "class Probe {",
            "  int before(int x) {",
            "    int y = x + 1;",
            "    switch (y) {",
            "      case 1:",
            "        return 1;",
            "      default:",
            "        return 0;",
            "    }",
            "  }",
            "  int after(int x) {",
            "    switch (x) {",
            "      case 1:",
            "        return 1;",
            "      default:",
            "        break;",
            "    }",
            "    return 0;",
            "  }",
            "  void fallsThrough(int x) {",
            "    switch (x) {",
            "      case 1:",
            "        System.out.println(1);",
            "      default:",
            "        return;",
            "    }",
            "  }",
            "  void inLoop(int[] all) {",
            "    for (int x : all) {",
            "      switch (x) {",
            "        case 1:",
            "          continue;",
            "        default:",
            "          return;",
            "      }",
            "    }",
            "  }",
            "  int arrow(int x) {",
            "    switch (x) {",
            "      case 1 -> { return 1; }",
            "      default -> { return 0; }",
            "    }",
            "  }",
            "  int expression(int x) {",
            "    return switch (x) { case 1: yield 1; default: yield 0; };",
            "  }",
            "  int fine(int x) {",
            "    switch (x) {",
            "      case 1:",
            "      case 2:",
            "        for (int i = 0; i < x; i++) { if (i == 1) break; }",
            "        return 1;",
            "      default:",
            "        throw new IllegalStateException();",
            "    }",
            "  }",
            "}",
        }).Output;
        string[] expected =
        {
            "Probe.java:4: error: a switch is the whole of its function",
            "Probe.java:12: error: a switch is the whole of its function",
            "Probe.java:16: error: a case ends with return or throw, not break",
            "Probe.java:22: error: a case ends with return or throw",
            "Probe.java:30: error: a switch is the whole of its function",
            "Probe.java:32: error: a case ends with return or throw, not continue",
            "Probe.java:40: error: a case is written case X: with a return",
            "Probe.java:41: error: a case is written case X: with a return",
            "Probe.java:45: error: a switch is a statement",
        };
        foreach (string mistake in expected) Assert.That(output, Does.Contain(mistake));
        // Each mistake once, and nothing from the fine function
        Assert.That(output, Does.Contain(expected.Length + " errors"));
    }

    private JavacPlugin Plugin()
    {
        return plugin ?? throw new InvalidOperationException("the plugin was not compiled");
    }
}
