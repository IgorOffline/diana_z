#:include common/Check.cs
#:include common/Cargo.cs

// Diana may only depend on permissively licensed crates

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

// MPL-2.0: copyleft covers only the MPL files themselves, and Diana does not alter any of them
// (zgui needs them, through stylo); changing an MPL file would mean sharing that change under
// the MPL
var allowed = new HashSet<string>
{
    "0BSD", "Apache-2.0", "BSD-2-Clause", "BSD-3-Clause", "BSL-1.0", "CC0-1.0", "ISC", "MIT",
    "MIT-0", "MPL-2.0", "Unicode-3.0", "Unicode-DFS-2016", "Unlicense", "Zlib",
};
// Exceptions, written after WITH, that only add permissions
var allowedExceptions = new HashSet<string> { "LLVM-exception" };

Check.Equal("cargo knows the outside crates", true, Cargo.Dependencies.Count > 0);
Check.Equal("every outside crate has an allowed license", "", string.Join("; ",
    from crate in Cargo.Dependencies
    let answer = crate.License == null ? "only a license file" : Judge(crate.License)
    where answer != "allowed"
    orderby crate.Name
    select $"{crate.Name} {crate.Version}: {answer}, {crate.License}"));

Each("allowed",
    "MIT",
    "Apache-2.0",
    "Unlicense",
    "MIT OR Apache-2.0",
    "MIT/Apache-2.0",
    "Apache-2.0 / MIT",
    "(MIT OR Apache-2.0) AND Unicode-3.0",
    "Apache-2.0 WITH LLVM-exception OR Apache-2.0 OR MIT",
    "MIT OR Apache-2.0 OR LGPL-2.1-or-later",
    // AND goes before OR
    "MIT OR MIT AND LGPL-2.1-or-later",
    "MPL-2.0",
    "Apache-2.0 AND MPL-2.0");

Each("refused",
    "LGPL-2.1-or-later",
    "LGPL-3.0-only",
    "GPL-3.0-or-later",
    "AGPL-3.0-only",
    "EPL-2.0",
    "MIT AND LGPL-2.1",
    "MPL-2.0 AND GPL-3.0-only",
    "GPL-2.0 WITH Classpath-exception-2.0",
    "MIT WITH Some-unknown-exception");

Each("unreadable",
    "",
    "MIT OR",
    "(MIT",
    "MIT)",
    "AND MIT",
    "MIT Apache-2.0",
    "MIT WITH");

return Check.Result();

void Each(string answer, params string[] licenses)
{
    foreach (var license in licenses) Check.Equal($"license '{license}'", answer, Judge(license));
}

// Whether a license, written as an SPDX expression, lets Diana use the crate: allowed, refused or
// unreadable. A OR B needs one side allowed, A AND B needs both, A WITH E needs both A and E;
// the old A/B counts as A OR B
string Judge(string license)
{
    var words = new Queue<string>(
        Regex.Matches(license, @"[()/]|[^\s()/]+").Select(match => match.Value));
    try
    {
        var answer = Or(words);
        return words.Count > 0 ? "unreadable" : answer ? "allowed" : "refused";
    }
    catch (FormatException)
    {
        return "unreadable";
    }
}

bool Or(Queue<string> words)
{
    var answer = And(words);
    while (Next(words, "OR") || Next(words, "/")) answer |= And(words);
    return answer;
}

bool And(Queue<string> words)
{
    var answer = One(words);
    while (Next(words, "AND")) answer &= One(words);
    return answer;
}

bool One(Queue<string> words)
{
    if (Next(words, "("))
    {
        var answer = Or(words);
        return Next(words, ")") ? answer : throw new FormatException();
    }
    // MIT+ is MIT or a later version of it
    var license = allowed.Contains(Name(words).TrimEnd('+'));
    return Next(words, "WITH") ? license & allowedExceptions.Contains(Name(words)) : license;
}

string Name(Queue<string> words) =>
    words.TryDequeue(out var word) && word is not ("(" or ")" or "/" or "AND" or "OR" or "WITH")
        ? word : throw new FormatException();

// Takes the next word when it is this one
bool Next(Queue<string> words, string word) =>
    words.TryPeek(out var next) && next == word && words.TryDequeue(out _);
