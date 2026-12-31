using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;

/// <summary>Our own code never uses a raw null: Java uses Optional, and C# uses its nullable types,
/// which the compiler checks</summary>
[TestFixture]
public class NullTest
{
    // Folders that hold no code of our own: tools, build output and git itself
    private static readonly HashSet<string> skipped =
        new HashSet<string> { "tool", "target", "bin", "obj", ".git" };

    // The null-forgiving operator, as in name! or Start()!, but not !=
    private static readonly Regex forgiving = new Regex(@"(?<=[\w\)\]])!(?!=)");
    private static readonly Regex nullWord = new Regex(@"\bnull\b");

    [Test]
    public void TheJavaAndCSharpSourcesAreFound()
    {
        Assert.That(Sources(".java").Count, Is.GreaterThan(80));
        Assert.That(Sources(".cs").Count, Is.GreaterThan(80));
        Assert.That(Sources(".csproj").Count, Is.EqualTo(8));
    }

    // Java has no nullable types, so any null is a raw one: a missing value is an empty Optional,
    // and a null from a library is wrapped where it comes in (Optional.ofNullable, containsKey,
    // compiler.Tree.has)
    [Test]
    public void JavaHasNoNull()
    {
        List<string> problems = new List<string>();
        foreach (string file in Sources(".java"))
        {
            AddLines(problems, file, nullWord);
        }
        Assert.That(problems, Is.Empty, "use Optional in place of null");
    }

    // Without this, a C# nullable mistake would only be a warning
    [Test]
    public void EveryCSharpProjectTurnsNullableWarningsIntoErrors()
    {
        List<string> problems = new List<string>();
        foreach (string file in Sources(".csproj"))
        {
            string text = File.ReadAllText(file);
            if (!text.Contains("<Nullable>enable</Nullable>"))
            {
                problems.Add(Name(file) + ": no <Nullable>enable</Nullable>");
            }
            if (!text.Contains("<WarningsAsErrors>$(WarningsAsErrors);nullable</WarningsAsErrors>"))
            {
                problems.Add(Name(file) + ": nullable warnings are not errors");
            }
        }
        // A file run on its own, such as demo.cs, sets its project up in its #:property lines
        foreach (string file in Sources(".cs"))
        {
            string text = File.ReadAllText(file);
            if (!text.StartsWith("#:")) continue;
            if (!text.Contains("#:property Nullable=enable\n"))
            {
                problems.Add(Name(file) + ": no #:property Nullable=enable");
            }
            if (!text.Contains("#:property WarningsAsErrors=$(WarningsAsErrors);nullable\n"))
            {
                problems.Add(Name(file) + ": nullable warnings are not errors");
            }
        }
        Assert.That(problems, Is.Empty);
    }

    // The checks stay on everywhere: no #nullable switches, no silenced nullable warnings, and no
    // null-forgiving ! that tells the compiler to trust a value it cannot prove is there
    [Test]
    public void CSharpNeverTurnsTheNullableChecksOff()
    {
        List<string> problems = new List<string>();
        Regex silenced = new Regex(@"#nullable|#pragma\s+warning\s+disable\s+.*CS8[2-9]\d\d");
        Regex noWarn = new Regex(@"NoWarn.*(nullable|CS8[2-9]\d\d)");
        foreach (string file in Sources(".cs"))
        {
            AddLines(problems, file, forgiving);
            string text = CodeOnly(File.ReadAllText(file));
            if (silenced.IsMatch(text)) problems.Add(Name(file) + ": turns nullable checks off");
            if (noWarn.IsMatch(text)) problems.Add(Name(file) + ": hides nullable warnings");
        }
        foreach (string file in Sources(".csproj"))
        {
            if (noWarn.IsMatch(File.ReadAllText(file)))
            {
                problems.Add(Name(file) + ": hides nullable warnings");
            }
        }
        Assert.That(problems, Is.Empty, "use a T? and check it, or ?? throw, in place of !");
    }

    // Adds each line of the file whose code, outside comments and text, matches the pattern
    private static void AddLines(List<string> problems, string file, Regex pattern)
    {
        string[] lines = CodeOnly(File.ReadAllText(file)).Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            if (pattern.IsMatch(lines[i]))
            {
                problems.Add(Name(file) + ":" + (i + 1) + ": " + lines[i].Trim());
            }
        }
    }

    /// <summary>The files of our own with this extension, in every folder but the skipped ones
    /// </summary>
    public static List<string> Sources(string extension)
    {
        List<string> files = new List<string>();
        AddSources(Project.Root, extension, files);
        return files;
    }

    private static void AddSources(string folder, string extension, List<string> files)
    {
        foreach (string file in Directory.GetFiles(folder))
        {
            if (Path.GetExtension(file) == extension) files.Add(file);
        }
        foreach (string inner in Directory.GetDirectories(folder))
        {
            if (!skipped.Contains(Path.GetFileName(inner))) AddSources(inner, extension, files);
        }
    }

    private static string Name(string file)
    {
        return Path.GetRelativePath(Project.Root, file);
    }

    /// <summary>The source with its comments, strings and chars blanked out, so that a null or
    /// a ! in plain words is not counted; line breaks stay, so the line numbers do too</summary>
    public static string CodeOnly(string source)
    {
        StringBuilder code = new StringBuilder();
        int i = 0;
        while (i < source.Length)
        {
            int end = i + 1;
            if (Starts(source, i, "//"))
            {
                end = source.IndexOf('\n', i);
                if (end < 0) end = source.Length;
            }
            else if (Starts(source, i, "/*"))
            {
                end = source.IndexOf("*/", i + 2) + 2;
                if (end < 2) end = source.Length;
            }
            else if (Starts(source, i, "\"\"\""))
            {
                end = source.IndexOf("\"\"\"", i + 3) + 3;
                if (end < 3) end = source.Length;
            }
            else if (Starts(source, i, "@\"") || Starts(source, i, "$@\"")
                || Starts(source, i, "@$\""))
            {
                end = VerbatimEnd(source, source.IndexOf('"', i) + 1);
            }
            else if (source[i] == '"' || source[i] == '\'')
            {
                end = QuotedEnd(source, i + 1, source[i]);
            }
            else
            {
                code.Append(source[i]);
                i++;
                continue;
            }
            for (int j = i; j < end; j++) code.Append(source[j] == '\n' ? '\n' : ' ');
            i = end;
        }
        return code.ToString();
    }

    private static bool Starts(string source, int at, string start)
    {
        return string.CompareOrdinal(source, at, start, 0, start.Length) == 0;
    }

    // Just past the closing quote of a "..." or '...', where a backslash escapes the next char
    private static int QuotedEnd(string source, int at, char quote)
    {
        while (at < source.Length && source[at] != quote && source[at] != '\n')
        {
            at += source[at] == '\\' ? 2 : 1;
        }
        return Math.Min(at + 1, source.Length);
    }

    // Just past the closing quote of a C# @"...", where "" stands for one quote
    private static int VerbatimEnd(string source, int at)
    {
        while (at < source.Length)
        {
            if (source[at] != '"') at++;
            else if (at + 1 < source.Length && source[at + 1] == '"') at += 2;
            else return at + 1;
        }
        return source.Length;
    }
}
