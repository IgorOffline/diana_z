using System;
using System.Collections.Generic;
using System.IO;

/// <summary>Tests the translators in Java from the outside, once the demo has built them</summary>
public static class Translator
{
    /// <summary>The Rust each source becomes, or the mistake in it, starting Java only once
    /// </summary>
    public static string[] Translate(string language, string[] sources)
    {
        return Translate(language, language, sources);
    }

    /// <summary>The same for files with another ending, such as dini; the options go before the
    /// others that the translator gets</summary>
    public static string[] Translate(string language, string ending, string[] sources,
        params string[] options)
    {
        string folder = Directory.CreateTempSubdirectory("diana_test_").FullName;
        try
        {
            string[] files = new string[sources.Length];
            for (int i = 0; i < sources.Length; i++)
            {
                files[i] = Path.Combine(folder, i + "." + ending);
                File.WriteAllText(files[i], sources[i]);
            }
            RunJava(language + ".Main", folder, options);
            string[] results = new string[sources.Length];
            for (int i = 0; i < files.Length; i++) results[i] = File.ReadAllText(files[i] + ".out");
            return results;
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    static void RunJava(string main, string folder, string[] options)
    {
        string[] antlr = Directory.GetFiles(Project.Tool, "antlr-*.jar");
        if (antlr.Length != 1)
        {
            throw new Exception("expected one antlr-*.jar in " + Project.Tool);
        }
        string classes = Path.Combine(Project.Root, "target", "java", "classes");
        string classpath = classes + Path.PathSeparator + antlr[0];
        List<string> arguments = new List<string> { "-cp", classpath, main };
        arguments.AddRange(options);
        arguments.Add("--each");
        arguments.Add(folder);
        Project.Run(Project.JdkTool("java"), arguments.ToArray());
    }
}
