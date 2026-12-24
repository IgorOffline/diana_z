#:include Check.cs
#:include Project.cs

using System;
using System.IO;
using System.Text;

/// <summary>Builds long texts for the tests</summary>
static class Text
{
    /// <summary>The same text a number of times in a row</summary>
    public static string Repeat(string text, int times)
    {
        StringBuilder all = new StringBuilder();
        for (int i = 0; i < times; i++) all.Append(text);
        return all.ToString();
    }
}

/// <summary>How a test writes its sources, and what it compares</summary>
interface ISourceKind
{
    /// <summary>The whole file for a source: the source and what goes around it</summary>
    string Wrap(string source);

    /// <summary>What to compare, from the Rust of a file or from the mistake in it</summary>
    string Read(string rust);
}

/// <summary>Every source is a whole file, and all of its Rust is compared</summary>
class WholeFileKind : ISourceKind
{
    public string Wrap(string source)
    {
        return source;
    }

    public string Read(string rust)
    {
        return rust;
    }
}

/// <summary>Tests the translators in Java from the outside, once the demo has built them</summary>
static class Translator
{
    /// <summary>Checks a list: a source, what it should become, the next source, ...</summary>
    public static void Each(string language, ISourceKind kind, params string[] sourcesAndExpected)
    {
        if (sourcesAndExpected.Length % 2 != 0)
        {
            throw new ArgumentException("the last source has nothing it should become");
        }
        string[] files = new string[sourcesAndExpected.Length / 2];
        for (int i = 0; i < files.Length; i++) files[i] = kind.Wrap(sourcesAndExpected[2 * i]);

        string[] results = Translate(language, files);
        for (int i = 0; i < results.Length; i++)
        {
            string source = sourcesAndExpected[2 * i];
            string expected = sourcesAndExpected[2 * i + 1];
            Check.Equal(source, expected, kind.Read(results[i]));
        }
    }

    /// <summary>The Rust each source becomes, or the mistake in it, starting Java only once
    /// </summary>
    public static string[] Translate(string language, string[] sources)
    {
        string folder = Directory.CreateTempSubdirectory("diana_test_").FullName;
        try
        {
            string[] files = new string[sources.Length];
            for (int i = 0; i < sources.Length; i++)
            {
                files[i] = Path.Combine(folder, i + "." + language);
                File.WriteAllText(files[i], sources[i]);
            }
            RunJava(language + ".Main", folder);
            string[] results = new string[sources.Length];
            for (int i = 0; i < files.Length; i++) results[i] = File.ReadAllText(files[i] + ".out");
            return results;
        }
        finally
        {
            // true: with everything in it
            Directory.Delete(folder, true);
        }
    }

    static void RunJava(string main, string folder)
    {
        string[] antlr = Directory.GetFiles(Project.Tool, "antlr-*.jar");
        if (antlr.Length != 1)
        {
            throw new Exception("expected one antlr-*.jar in " + Project.Tool);
        }
        string classes = Path.Combine(Project.Root, "target", "java", "classes");
        string classpath = classes + Path.PathSeparator + antlr[0];
        Project.Run(Project.JdkTool("java"), "-cp", classpath, main, "--each", folder);
    }
}
