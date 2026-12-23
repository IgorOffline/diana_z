#:include common/Check.cs
#:include common/Project.cs

using System;
using System.Linq;
using System.Text.RegularExpressions;

var (exitCode, output) = Project.Try(
    "cargo", "test", "--quiet", "--package", "diana_generated", "--lib", "--", "--format=pretty");
var tests = Regex.Matches(output, @"^test ((\w+)::expect_fail_on_line_(\d+)::\w+) \.\.\. (\w+)",
    RegexOptions.Multiline);
if (tests.Count == 0) throw new Exception($"cargo ran no tests, and ended with {exitCode}");
foreach (Match test in tests)
{
    var name = test.Groups[1].Value;
    var result = test.Groups[4].Value;
    Check.Equal($"{test.Groups[2]}.diana, line {test.Groups[3]}", "ok",
        result == "ok" ? result : Message(name));
}

return Check.Result();

string Message(string test) =>
    Regex.Matches(output.Split($"---- {test} stdout ----")[1].Split("\n---- ")[0],
        @"panicked at .*:\n(.*)").Last().Groups[1].Value;
