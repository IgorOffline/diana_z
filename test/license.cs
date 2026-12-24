#:include common/Check.cs
#:include common/Cargo.cs

// Diana may only depend on permissively licensed crates

using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

// MPL-2.0: copyleft covers only the MPL files themselves, and Diana does not alter any of them
// (zgui needs them, through stylo); changing an MPL file would mean sharing that change under
// the MPL
HashSet<string> allowed = new HashSet<string>
{
    "0BSD", "Apache-2.0", "BSD-2-Clause", "BSD-3-Clause", "BSL-1.0", "CC0-1.0", "ISC", "MIT",
    "MIT-0", "MPL-2.0", "Unicode-3.0", "Unicode-DFS-2016", "Unlicense", "Zlib",
};
// Exceptions, written after WITH, that only add permissions
HashSet<string> allowedExceptions = new HashSet<string> { "LLVM-exception" };

Check.Equal("cargo knows the outside crates", true, Cargo.Dependencies.Count > 0);
List<string> problems = new List<string>();
foreach (Dependency crate in Cargo.Dependencies)
{
    string answer = "only a license file";
    if (crate.License != null) answer = Judge(crate.License);
    if (answer != "allowed")
    {
        problems.Add(crate.Name + " " + crate.Version + ": " + answer + ", " + crate.License);
    }
}
problems.Sort(StringComparer.Ordinal);
Check.Equal("every outside crate has an allowed license", "", string.Join("; ", problems));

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
    foreach (string license in licenses)
    {
        Check.Equal("license '" + license + "'", answer, Judge(license));
    }
}

// Whether a license, written as an SPDX expression, lets Diana use the crate: allowed, refused or
// unreadable
string Judge(string license)
{
    try
    {
        LicenseReader reader = new LicenseReader(license, allowed, allowedExceptions);
        return reader.IsAllowed() ? "allowed" : "refused";
    }
    catch (FormatException)
    {
        return "unreadable";
    }
}

/// <summary>Reads a license from left to right, one word at a time;
/// A OR B needs one side allowed, A AND B needs both, A WITH E needs both A and E;
/// the old A/B counts as A OR B;
/// a license that cannot be read is a FormatException</summary>
class LicenseReader
{
    readonly HashSet<string> allowed;
    readonly HashSet<string> allowedExceptions;

    /// <summary>The words that are not read yet</summary>
    readonly Queue<string> words = new Queue<string>();

    public LicenseReader(
        string license, HashSet<string> allowed, HashSet<string> allowedExceptions)
    {
        this.allowed = allowed;
        this.allowedExceptions = allowedExceptions;
        // ( ) and / are words of their own, even without spaces around them
        foreach (Match match in Regex.Matches(license, @"[()/]|[^\s()/]+"))
        {
            words.Enqueue(match.Value);
        }
    }

    public bool IsAllowed()
    {
        bool answer = Or();
        if (words.Count > 0) throw new FormatException();
        return answer;
    }

    // Both sides are always read, even when the first one already decides the answer, so no
    // words are left over; the same goes for And
    bool Or()
    {
        bool answer = And();
        while (Next("OR") || Next("/"))
        {
            bool other = And();
            answer = answer || other;
        }
        return answer;
    }

    bool And()
    {
        bool answer = One();
        while (Next("AND"))
        {
            bool other = One();
            answer = answer && other;
        }
        return answer;
    }

    bool One()
    {
        if (Next("("))
        {
            bool answer = Or();
            if (!Next(")")) throw new FormatException();
            return answer;
        }
        // MIT+ is MIT or a later version of it
        bool license = allowed.Contains(Name().TrimEnd('+'));
        if (!Next("WITH")) return license;
        bool exception = allowedExceptions.Contains(Name());
        return license && exception;
    }

    /// <summary>Takes the next word, which has to be a name</summary>
    string Name()
    {
        if (words.Count == 0) throw new FormatException();
        string word = words.Dequeue();
        switch (word)
        {
            case "(":
            case ")":
            case "/":
            case "AND":
            case "OR":
            case "WITH":
                throw new FormatException();
            default:
                return word;
        }
    }

    /// <summary>Takes the next word when it is this one</summary>
    bool Next(string word)
    {
        if (words.Count == 0 || words.Peek() != word) return false;
        words.Dequeue();
        return true;
    }
}
