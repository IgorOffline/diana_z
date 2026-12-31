#:property LangVersion=11
#:property PublishAot=false
#:property Nullable=enable
#:property WarningsAsErrors=$(WarningsAsErrors);nullable
#:property NoWarn=$(NoWarn);CA2266
#:include ../../test/test_common/Project.cs

// Builds Diana from scratch and shows it, run by demo.cs once the tools are checked:
// 1. Formats the Java, the Rust, the TOML and the C#
// 2. Cleans up what is generated
// 3. Builds the translators, translates regina.dini and the modules, and checks that the scores
//    listed in regina.dini exist
// 4. Runs the C# tests; unless all of them pass, it stops here
// 5. Compiles the programs
// 6. Shows the demo: the gfx slideshow, four presses on the note's rectangles, the rhythm music;
//    not with --no-window
//
// It presses with the real mouse pointer, so leave the mouse alone while the four rectangles show

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

static class Core
{
    const int MusicAfterMs = 1800;
    // regina.dini, the settings that the demos share
    const string Setting = "regina";
    // The Luna visual demo: its module, its section in regina.dini, and the setting with its pages
    const string VisualDemo = "visual_demo";
    const string ScoreSetting = "score_ara";

    static readonly string[] languages = { "diana", "luna" };

    static readonly string antlr = Rooted("tool/antlr-4.13.2-complete.jar");
    static readonly string javaFormatter = Rooted("tool/google-java-format-2.0.0-all-deps.jar");
    static readonly string java = Project.JdkTool("java");

    // C# has no mouse of its own, and Java's works on every system
    static readonly string robot = Rooted("demo/main_demo/Robot.java");

    // The generated lexers and parsers, and all the compiled Java
    static readonly string javaBuild = Rooted("target/java");
    static readonly string classes = Path.Combine(javaBuild, "classes");

    // The C# tests in the test folder, all of them in test.slnx: silver needs no Rust programs
    // of its own, gold builds and runs some, and platinum looks at the finished picture. In silver
    // and platinum, beginner has notes, bars, clefs and keys, and in silver also Diana and the
    // checks of the code; intermediate has signs, slurs, words, lyrics, voices and whole scores;
    // advanced has special notation, such as tablature. What they share is in test/test_common
    static readonly string[] testProjects =
    {
        "test_silver_beginner", "test_silver_intermediate", "test_silver_advanced", "test_gold",
        "test_platinum_beginner", "test_platinum_intermediate", "test_platinum_advanced",
    };

    // The small Rust programs of the C# tests, and what cargo has compiled for them
    static readonly string testBuild = Rooted("target/test");

    // The Java of what the languages share and of each language, and the Rust written by hand
    static readonly string[] javaSource =
    {
        Rooted("compiler"), Rooted("diana/java"), Rooted("luna/java"),
    };
    static readonly string[] rustSource =
    {
        Rooted("body"), Rooted("diana/diana_math"), Rooted("diana/diana_program_spi"),
        Rooted("demo"),
    };
    static readonly string[] tomlSource =
    {
        Rooted("body"), Rooted("demo"), Rooted("diana"), Rooted("luna"),
    };

    // Diana's programs that this one has started; they are stopped when it ends
    static readonly List<Process> started = new List<Process>();

    static void Main(string[] args)
    {
        bool showsWindows = Array.IndexOf(args, "--no-window") < 0;
        AppDomain.CurrentDomain.ProcessExit += OnExit;
        Console.CancelKeyPress += OnCancel;

        // What the demo needs is checked first, before anything is deleted
        string taplo = Taplo();
        if (showsWindows) Run(java, robot, "--check");

        Say("formatting the Java, the Rust, the TOML and the C#");
        FormatSources(taplo);

        Say("cleaning up what is generated");
        Clean();

        Say("building the translators");
        BuildTranslators();

        Say("translating the modules");
        foreach (string language in languages) TranslateModules(language);
        CheckScoreList();

        // They test the translators and the crates, so those come first, and everything else after
        Say("running the C# tests");
        Test();

        Say("compiling the programs");
        // luna_visual_demo is only compiled here, and shown on its own: see README.md
        Run("cargo", "build", "--quiet", "--bins", "-p", "diana_app", "-p", "luna_visual_demo");

        if (showsWindows)
        {
            ShowWindows();
            Say("done");
        }
        else
        {
            Say("done, without the windows");
        }
    }

    static void ShowWindows()
    {
        Say("the gfx slides");
        Process slides = StartProgram("gfx");
        slides.WaitForExit();
        if (slides.ExitCode != 0) Fail("gfx failed");

        Say("the four rectangles");
        Process picker = StartProgram("diana");
        double scale = ReadSetting("window", "scale");
        Run(java, robot, picker.Id.ToString(),
            Pixels(ReadSetting("window", "width_px") * scale),
            Pixels(ReadSetting("window", "height_px") * scale),
            Pixels(ReadSetting("demo", "corner_width_px") * scale),
            Pixels(ReadSetting("demo", "corner_height_px") * scale),
            Pixels(ReadSetting("demo", "corner_margin_px") * scale));
        Thread.Sleep(MusicAfterMs);
        Say("the music of rhythm.luna");
        picker.Kill();
        PlayRhythm();
        Thread.Sleep((int)ReadSetting("demo", "gfx_close_after"));
    }

    static string Pixels(double value)
    {
        return value.ToString(CultureInfo.InvariantCulture);
    }

    static string Rooted(string path)
    {
        return Path.Combine(Project.Root, path);
    }

    // A language's own folder, such as diana
    static string Home(string language)
    {
        return Rooted(language);
    }

    // The folder a language's modules are translated into
    static string Crate(string language)
    {
        return Path.Combine(Home(language), "generated", "src");
    }

    static void Say(string message)
    {
        Console.WriteLine("demo.cs: " + message);
    }

    static void Fail(string message)
    {
        Console.Error.WriteLine("demo.cs: " + message);
        Environment.Exit(1);
    }

    // Every file with this ending in the folder and in the folders in it
    static List<string> Files(string folder, string ending)
    {
        string[] found = Directory.GetFiles(folder, "*" + ending, SearchOption.AllDirectories);
        if (found.Length == 0) Fail("no *" + ending + " files under " + folder);
        return Sorted(found);
    }

    // The same for more than one folder, one after the other
    static List<string> FilesOfAll(string[] folders, string ending)
    {
        List<string> files = new List<string>();
        foreach (string folder in folders) files.AddRange(Files(folder, ending));
        return files;
    }

    static List<string> Sorted(string[] paths)
    {
        List<string> sorted = new List<string>(paths);
        // The same order on every computer, whatever its language is
        sorted.Sort(StringComparer.Ordinal);
        return sorted;
    }

    // A command that runs in the root folder; more arguments can still be added to it
    static ProcessStartInfo Command(string program, params string[] arguments)
    {
        ProcessStartInfo info = new ProcessStartInfo(program);
        info.WorkingDirectory = Project.Root;
        AddArguments(info, arguments);
        return info;
    }

    static void AddArguments(ProcessStartInfo info, IEnumerable<string> arguments)
    {
        foreach (string argument in arguments) info.ArgumentList.Add(argument);
    }

    static Process Start(ProcessStartInfo info)
    {
        try
        {
            return Process.Start(info)
                ?? throw new InvalidOperationException("could not start " + info.FileName);
        }
        catch (Win32Exception e)
        {
            Fail("cannot run " + info.FileName + ": " + e.Message);
            throw;
        }
    }

    // Runs a command until it ends; on failure, exits with its exit code
    static void Finish(ProcessStartInfo info)
    {
        using (Process process = Start(info))
        {
            process.WaitForExit();
            if (process.ExitCode != 0) Environment.Exit(process.ExitCode);
        }
    }

    static void Run(string program, params string[] arguments)
    {
        Finish(Command(program, arguments));
    }

    static void Rustfmt(List<string> sources)
    {
        ProcessStartInfo rustfmt = Command("rustfmt", "--edition", "2024");
        AddArguments(rustfmt, sources);
        Finish(rustfmt);
    }

    // The TOML formatter for this system, such as tool/taplo-linux-x86_64/taplo-linux-x86_64
    static string Taplo()
    {
        List<string> found = new List<string>();
        foreach (string folder in Sorted(Directory.GetDirectories(Project.Tool, "taplo*")))
        {
            found.AddRange(Sorted(Directory.GetFiles(folder, "taplo*")));
        }
        if (found.Count == 0)
        {
            Fail("no taplo in " + Project.Tool + ", expected tool/taplo-<system>/taplo-<system>");
        }
        string taplo = found[0];
        // Unpacked from its .gz, it is not marked as a program yet
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(taplo, File.GetUnixFileMode(taplo) | UnixFileMode.UserExecute);
        }
        return taplo;
    }

    // This program is formatted too; what that changes takes effect on the next run
    static void FormatSources(string taplo)
    {
        ProcessStartInfo javaFormat = Command(java, "-jar", javaFormatter, "--replace", robot);
        AddArguments(javaFormat, FilesOfAll(javaSource, ".java"));
        Finish(javaFormat);

        Rustfmt(FilesOfAll(rustSource, ".rs"));

        ProcessStartInfo toml = Command(taplo, "fmt", "--option", "column_width=100");
        AddArguments(toml, Sorted(Directory.GetFiles(Project.Root, "*.toml")));
        AddArguments(toml, Sorted(Directory.GetFiles(Rooted(".cargo"), "*.toml")));
        AddArguments(toml, FilesOfAll(tomlSource, ".toml"));
        // Otherwise it lists every file it looks at
        toml.Environment["RUST_LOG"] = "warn";
        Finish(toml);

        // Spaces, indentation and braces; it does not break up long lines
        ProcessStartInfo csharp = Command(Project.Dotnet, "format", "whitespace", Project.Root,
            "--folder", "--include", "demo.cs", "demo/", "test/");
        Finish(csharp);
    }

    // Deletes the Java build, the Rust programs of the C# tests and every translated .rs file;
    // anything else, such as the .gitignore next to those and Diana's compiled crates, is kept
    static void Clean()
    {
        if (Directory.Exists(javaBuild)) Directory.Delete(javaBuild, true);
        if (Directory.Exists(testBuild)) Directory.Delete(testBuild, true);
        foreach (string language in languages)
        {
            Directory.CreateDirectory(Crate(language));
            foreach (string file in Directory.GetFiles(Crate(language), "*.rs")) File.Delete(file);
        }
    }

    // Each language's lexer and parser, generated into its own Java package and compiled together
    // with the Java in javaSource
    static void BuildTranslators()
    {
        string generated = Path.Combine(javaBuild, "gen");
        foreach (string language in languages)
        {
            string folder = Path.Combine(generated, language);
            Directory.CreateDirectory(folder);
            // diana -> Diana, as in DianaLexer.g4
            string name = char.ToUpperInvariant(language[0]) + language.Substring(1);
            string grammar = Path.Combine(Home(language), "g4", name);
            // The lexer comes before its parser, which reads its tokens from <Name>Lexer.tokens
            Run(java, "-jar", antlr, "-visitor", "-no-listener", "-Xexact-output-dir",
                "-package", language, "-o", folder, "-lib", folder,
                grammar + "Lexer.g4", grammar + "Parser.g4");
        }
        ProcessStartInfo javac = Command(Project.JdkTool("javac"), "-cp", antlr, "-d", classes);
        AddArguments(javac, Files(generated, ".java"));
        AddArguments(javac, FilesOfAll(javaSource, ".java"));
        Finish(javac);
    }

    // Every module of the language becomes <name>.rs in its crate, plus a lib.rs listing them
    static void TranslateModules(string language)
    {
        List<string> names = new List<string>();
        foreach (string module in Files(Path.Combine(Home(language), "module"), "." + language))
        {
            names.Add(Path.GetFileNameWithoutExtension(module));
        }
        // First, so that a mistake in it is reported once, and not by the translator of each module
        if (language == "diana") TranslateSetting();
        Translate(language, names);
        if (language == "diana") names.Add(Setting);
        names.Sort(StringComparer.Ordinal);

        WriteLib(language, names);
        List<string> rust = Files(Crate(language), ".rs");
        Rustfmt(rust);
    }

    // regina.dini becomes regina.rs in Diana's crate
    static void TranslateSetting()
    {
        Run(java, "-cp", classes + Path.PathSeparator + antlr, "diana.Main",
            "--module", SettingFile(), Path.Combine(Crate("diana"), Setting + ".rs"));
    }

    static string SettingFile()
    {
        return Rooted(Setting + ".dini");
    }

    // The number of a line such as gfx_close_after: 4_750_u32 or scale: 1d5_f32, below its
    // [section]; C# cannot use the Rust of the file, so it reads the line itself, once Diana's
    // translator has found no mistakes in it
    static double ReadSetting(string section, string name)
    {
        string current = "";
        foreach (string line in File.ReadAllLines(SettingFile()))
        {
            string text = line.Trim();
            if (text.StartsWith("[")) current = text;
            if (current != "[" + section + "]" || !text.StartsWith(name + ":")) continue;
            string value = text.Substring(name.Length + 1).Trim();
            string number = value.Substring(0, value.LastIndexOf('_')).Replace("_", "");
            return double.Parse(number.Replace('d', '.'), CultureInfo.InvariantCulture);
        }
        Fail("no " + name + " in the [" + section + "] of " + SettingFile());
        return 0;
    }

    // The visual demo finds its scores by their names in regina.dini, which no compiler checks.
    // A score that is not in the list may be left out on purpose, so that is only a message
    static void CheckScoreList()
    {
        List<string> scores = ScoresOfModule(VisualDemo);
        List<string> left = new List<string>(scores);
        string section = "";
        string setting = "";
        string[] lines = File.ReadAllLines(SettingFile());
        for (int i = 0; i < lines.Length; i++)
        {
            string text = lines[i].Trim();
            if (text.StartsWith("//")) continue;
            if (text.StartsWith("[")) section = text;
            Match title = Regex.Match(text, @"^(\w+):");
            if (title.Success) setting = title.Groups[1].Value;
            if (section != "[" + VisualDemo + "]" || setting != ScoreSetting) continue;
            foreach (Match match in Regex.Matches(text, @"""([^""]*)""_str"))
            {
                string score = match.Groups[1].Value;
                string place = SettingFile() + ":" + (i + 1) + ": ";
                if (!scores.Contains(score))
                {
                    Fail(place + "there is no score '" + score + "' in " + VisualDemo + ".luna");
                }
                if (!left.Remove(score)) Fail(place + "'" + score + "' is already in the list");
            }
        }
        if (left.Count > 0) Say("not in the visual demo: " + string.Join(", ", left));
    }

    // The names in the table SCORES that Luna's translator writes, such as ("clefs", clefs)
    static List<string> ScoresOfModule(string module)
    {
        string rust = File.ReadAllText(Path.Combine(Crate("luna"), module + ".rs"));
        int start = rust.IndexOf("pub const SCORES:");
        if (start < 0) Fail("no scores in " + module + ".luna");
        string table = rust.Substring(start, rust.IndexOf("];", start) - start);
        List<string> names = new List<string>();
        foreach (Match score in Regex.Matches(table, @"\(""(\w+)"", \w+\)"))
        {
            names.Add(score.Groups[1].Value);
        }
        return names;
    }

    // A mistake in a module is reported by the translator, and stops the demo
    static void Translate(string language, List<string> names)
    {
        // Side by side, as each one starts its own Java; without -XX:-UsePerfData they could all
        // want the same file for their performance data
        List<Process> translators = new List<Process>();
        foreach (string name in names)
        {
            string module = Path.Combine(Home(language), "module", name + "." + language);
            string target = Path.Combine(Crate(language), name + ".rs");
            ProcessStartInfo translator = Command(java, "-XX:-UsePerfData",
                "-cp", classes + Path.PathSeparator + antlr, language + ".Main");
            if (language == "diana") AddArguments(translator, new[] { "--setting", SettingFile() });
            AddArguments(translator, new[] { "--module", module, target });
            translators.Add(Start(translator));
        }
        bool failed = false;
        foreach (Process translator in translators)
        {
            translator.WaitForExit();
            if (translator.ExitCode != 0) failed = true;
            translator.Dispose();
        }
        if (failed) Environment.Exit(1);
    }

    // The modules with a main are also listed by name, so one Rust program can run each of them
    static void WriteLib(string language, List<string> names)
    {
        StringBuilder lib = new StringBuilder("// Generated by demo.cs, do not edit\n\n");
        StringBuilder programs = new StringBuilder();
        foreach (string name in names)
        {
            lib.Append("pub mod " + name + ";\n");
            string[] lines = File.ReadAllLines(Path.Combine(Crate(language), name + ".rs"));
            if (Array.IndexOf(lines, "pub fn main() {") >= 0)
            {
                programs.Append("(\"" + name + "\", " + name + "::main),");
            }
        }
        if (programs.Length > 0)
        {
            lib.Append("\npub const PROGRAMS: &[(&str, fn())] = &[" + programs + "];\n");
        }
        File.WriteAllText(Path.Combine(Crate(language), "lib.rs"), lib.ToString());
    }

    // Runs the test projects with NUnit; each of them has to say that its tests passed, as
    // dotnet test also succeeds when a project has no tests
    static void Test()
    {
        CommandResult tests = Project.Try(Project.Dotnet, "test", Rooted("test.slnx"));
        bool passed = tests.ExitCode == 0;
        foreach (string project in testProjects)
        {
            string result = ResultOf(project, tests.Output);
            Say(project + ": " + result);
            if (!result.StartsWith("Passed!")) passed = false;
        }
        if (passed) return;
        Console.Error.WriteLine(tests.Output);
        Fail("stopped, as not every test passed");
    }

    // The line that sums up a project
    static string ResultOf(string project, string output)
    {
        foreach (string line in output.Split('\n'))
        {
            if (line.Contains(" - " + project + ".dll")) return line.Trim();
        }
        return "no tests ran";
    }

    static Process StartProgram(string name)
    {
        ProcessStartInfo info = Command(Rooted("target/debug/" + name));
        // Whatever RUST_LOG the user has set, PlayRhythm needs this log
        info.Environment["RUST_LOG"] = "warn,diana=debug";
        info.RedirectStandardError = name == "rhythm";
        Process process = Start(info);
        started.Add(process);
        return process;
    }

    static void OnExit(object? sender, EventArgs e)
    {
        StopStarted();
    }

    static void OnCancel(object? sender, ConsoleCancelEventArgs e)
    {
        StopStarted();
    }

    static void StopStarted()
    {
        foreach (Process process in started)
        {
            if (!process.HasExited) process.Kill();
        }
    }

    // Shows and plays rhythm.luna, and leaves its window open;
    // returns when the last note has ended, which the program logs
    static void PlayRhythm()
    {
        StreamReader log = StartProgram("rhythm").StandardError;
        // ReadLine gives no line once the program has closed its log
        string? line = log.ReadLine();
        while (line is not null)
        {
            Console.Error.WriteLine(line);
            if (line.Contains(": finished all ")) return;
            line = log.ReadLine();
        }
        Fail("rhythm was closed before its last note");
    }
}
