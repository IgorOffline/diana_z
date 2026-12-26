using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;

/// <summary>Every expect_fail in Diana's modules becomes a test in Rust; each one has to stop with
/// the message it expects</summary>
[TestFixture]
public class ExpectFailTests
{
    [Test]
    public void EveryExpectFailStopsWithItsMessage()
    {
        CommandResult cargo = Project.Try(
            "cargo", "test", "--quiet", "--package", "diana_generated", "--lib", "--",
            "--format=pretty");
        Regex line = new Regex(
            @"^test ((\w+)::expect_fail_on_line_(\d+)::\w+) \.\.\. (\w+)", RegexOptions.Multiline);
        MatchCollection tests = line.Matches(cargo.Output);

        List<string> problems = new List<string>();
        foreach (Match test in tests)
        {
            if (test.Groups[4].Value == "ok") continue;
            string place = test.Groups[2].Value + ".diana, line " + test.Groups[3].Value;
            problems.Add(place + ": " + Message(cargo.Output, test.Groups[1].Value));
        }

        Assert.That(tests, Is.Not.Empty, "cargo ran no tests, and ended with " + cargo.ExitCode);
        Assert.That(problems, Is.Empty);
    }

    // The last message a failed test stopped with, taken from its own part of the output
    private static string Message(string output, string test)
    {
        string fromTest = output.Split("---- " + test + " stdout ----")[1];
        string ofTest = fromTest.Split("\n---- ")[0];
        MatchCollection messages = Regex.Matches(ofTest, @"panicked at .*:\n(.*)");
        return messages[messages.Count - 1].Groups[1].Value;
    }
}
