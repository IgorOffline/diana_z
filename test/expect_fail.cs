#:include common/Check.cs
#:include common/Project.cs

// Every expect_fail in Diana's modules becomes a test in Rust;
// each one has to stop with the message it expects

using System;
using System.Text.RegularExpressions;

CommandResult cargo = Project.Try(
    "cargo", "test", "--quiet", "--package", "diana_generated", "--lib", "--", "--format=pretty");
Regex line = new Regex(
    @"^test ((\w+)::expect_fail_on_line_(\d+)::\w+) \.\.\. (\w+)", RegexOptions.Multiline);
MatchCollection tests = line.Matches(cargo.Output);
if (tests.Count == 0)
{
    throw new Exception("cargo ran no tests, and ended with " + cargo.ExitCode);
}
foreach (Match test in tests)
{
    string place = test.Groups[2].Value + ".diana, line " + test.Groups[3].Value;
    string result = test.Groups[4].Value;
    if (result != "ok") result = Message(cargo.Output, test.Groups[1].Value);
    Check.Equal(place, "ok", result);
}

return Check.Result();

// The last message a failed test stopped with, taken from its own part of the output
static string Message(string output, string test)
{
    string fromTest = output.Split("---- " + test + " stdout ----")[1];
    string ofTest = fromTest.Split("\n---- ")[0];
    MatchCollection messages = Regex.Matches(ofTest, @"panicked at .*:\n(.*)");
    return messages[messages.Count - 1].Groups[1].Value;
}
