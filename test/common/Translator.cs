#:include Check.cs
#:include Project.cs

using System;
using System.IO;
using System.Linq;

/// <summary>Tests the translators in Java from the outside, once the demo has built them</summary>
static class Translator
{
    /// <summary>Checks a list: a source, what it should become, the next source, ...
    /// What is around every source is added by <paramref name="wrap"/>, and <paramref name="read"/>
    /// picks what to compare from its Rust, or from the mistake in it</summary>
    public static void Each(
        string language, Func<string, string> wrap, Func<string, string> read,
        params string[] sourcesAndExpected)
    {
        var cases = sourcesAndExpected.Chunk(2).ToArray();
        if (cases.Any(pair => pair.Length != 2))
            throw new ArgumentException("the last source has nothing it should become");
        var results = Translate(language, cases.Select(pair => wrap(pair[0])).ToArray());
        foreach (var (pair, result) in cases.Zip(results))
            Check.Equal(pair[0], pair[1], read(result));
    }

    /// <summary>The Rust each source becomes, or the mistake in it, starting Java only once
    /// </summary>
    public static string[] Translate(string language, string[] sources)
    {
        var folder = Directory.CreateTempSubdirectory("diana_test_").FullName;
        try
        {
            var files = sources.Select((_, i) => Path.Combine(folder, $"{i}.{language}")).ToArray();
            foreach (var (file, source) in files.Zip(sources)) File.WriteAllText(file, source);
            RunJava($"{language}.Main", "--each", folder);
            return files.Select(file => File.ReadAllText(file + ".out")).ToArray();
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    static void RunJava(params string[] arguments)
    {
        var classpath = string.Join(Path.PathSeparator,
            Path.Combine(Project.Root, "target", "java", "classes"),
            Directory.GetFiles(Project.Tool, "antlr-*.jar").Single());
        Project.Run(Project.JdkTool("java"), arguments.Prepend(classpath).Prepend("-cp").ToArray());
    }
}
