#:property LangVersion=11
#:property PublishAot=false
#:property NoWarn=$(NoWarn);CA2266
#:include ../test/common/Project.cs

// Builds Diana from scratch and shows it, run by demo.cs once the tools are checked:
// 1. Formats the Java, the Rust, the TOML and the C#
// 2. Cleans up what is generated
// 3. Builds the translators and translates the modules
// 4. Runs the C# tests; unless every test returns PASS, it stops here
// 5. Compiles the programs
// 6. Shows the demo: the gfx slideshow, four presses on the note's rectangles, the rhythm music;
//    not with --no-window
//
// It presses with the real mouse pointer, so leave the mouse alone while the four rectangles show

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

static class Core
{
    const int MusicAfterMs = 1800;
    const int CloseAfterMs = 4750;

    static readonly string[] languages = { "diana", "luna" };

    static readonly string antlr = Rooted("tool/antlr-4.13.2-complete.jar");
    static readonly string javaFormatter = Rooted("tool/google-java-format-2.0.0-all-deps.jar");
    static readonly string java = Project.JdkTool("java");

    // C# has no mouse of its own, and Java's works on every system
    static readonly string robot = Rooted("demo/Robot.java");

    // The generated lexers and parsers, and all the compiled Java
    static readonly string javaBuild = Rooted("target/java");
    static readonly string classes = Path.Combine(javaBuild, "classes");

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
    };
    static readonly string[] tomlSource = { Rooted("body"), Rooted("diana"), Rooted("luna") };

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

        // They test the translators and the crates, so those come first, and everything else after
        Say("running the C# tests");
        Test();

        Say("compiling the programs");
        Run("cargo", "build", "--quiet", "--bins");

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
        Run(java, robot, picker.Id.ToString());
        Thread.Sleep(MusicAfterMs);
        Say("the music of rhythm.luna");
        picker.Kill();
        PlayRhythm();
        Thread.Sleep(CloseAfterMs);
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
            return Process.Start(info)!;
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
        Run(Project.Dotnet, "format", "whitespace", Project.Root, "--folder",
            "--include", "demo.cs", "demo/", "test/");
    }

    // Deletes the Java build, the Rust programs of the C# tests and every translated .rs file;
    // anything else, such as the .gitignore next to those and Diana's compiled crates, is kept
    static void Clean()
    {
        // true: with everything in them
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
        names.Sort(StringComparer.Ordinal);

        Translate(language, names);
        WriteLib(language, names);
        List<string> rust = Files(Crate(language), ".rs");
        WriteHashes(language, rust);
        Rustfmt(rust);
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
            translators.Add(Start(Command(java, "-XX:-UsePerfData",
                "-cp", classes + Path.PathSeparator + antlr,
                language + ".Main", "--module", module, target)));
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

    // module.sha256 gets each file's fingerprint, so git shows when a translation has changed;
    // those are taken before rustfmt, so a newer nightly rustfmt does not change them
    static void WriteHashes(string language, List<string> rust)
    {
        string hashes = Path.Combine(Home(language), "module.sha256");
        string before = File.Exists(hashes) ? File.ReadAllText(hashes) : "";
        // The lines of sha256sum: "<hash>  <file>"
        StringBuilder lines = new StringBuilder();
        foreach (string file in rust)
        {
            lines.Append(Project.Sha256(file) + "  " + Path.GetFileName(file) + "\n");
        }
        string after = lines.ToString();
        if (before == after) return;
        File.WriteAllText(hashes, after);
        Say("the Rust from " + language + " has changed, see git diff "
            + language + "/module.sha256");
    }

    // Each .cs file directly in the test folder is a program of its own, and what they share is in
    // test/common; all of them run, some at the same time, and then every one has to have passed
    static void Test()
    {
        List<TestRun> runs = new List<TestRun>();
        foreach (string test in Sorted(Directory.GetFiles(Rooted("test"), "*.cs")))
        {
            ProcessStartInfo info = Command(Project.Dotnet, "run", test);
            runs.Add(new TestRun(Path.GetFileName(test), info));
        }
        if (runs.Count == 0) Fail("no tests in " + Rooted("test"));

        foreach (TestRun run in runs) run.Start();
        List<string> failed = new List<string>();
        foreach (TestRun run in runs)
        {
            run.WaitForEnd();
            Say("test/" + run.Name + " " + run.Text);
            if (!run.Passed) failed.Add(run.Name);
        }
        if (failed.Count > 0)
        {
            Fail("stopped, as these did not pass: " + string.Join(", ", failed));
        }
    }

    // Starts one of Diana's programs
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
        string? line = log.ReadLine();
        while (line != null)
        {
            Console.Error.WriteLine(line);
            if (line.Contains(": finished all ")) return;
            line = log.ReadLine();
        }
        Fail("rhythm was closed before its last note");
    }
}

/// <summary>Runs one test in a thread of its own, so more of them can run at once</summary>
class TestRun
{
    // Each one compiles, so more at once would only slow them all down
    const int TestsAtOnce = 4;
    static readonly SemaphoreSlim places = new SemaphoreSlim(TestsAtOnce);

    readonly ProcessStartInfo info;
    readonly Thread thread;

    public readonly string Name;

    // The result, once the test has ended
    public bool Passed = false;
    public string Text = "";

    public TestRun(string name, ProcessStartInfo info)
    {
        Name = name;
        this.info = info;
        thread = new Thread(RunInPlace);
    }

    public void Start()
    {
        thread.Start();
    }

    public void WaitForEnd()
    {
        thread.Join();
    }

    // Waits for a free place, as at most TestsAtOnce tests run at once, and frees it at the end
    void RunInPlace()
    {
        places.Wait();
        try
        {
            RunTest();
        }
        finally
        {
            places.Release();
        }
    }

    // It passes only when it returns PASS, which is 0, and also says PASS, as a program that
    // returns nothing ends with 0 as well. Its output is kept, so tests that run at the same time
    // do not mix theirs
    void RunTest()
    {
        info.RedirectStandardOutput = true;
        info.RedirectStandardError = true;
        using (Process process = Process.Start(info)!)
        {
            // Both are read at the same time, as a program waits when nobody reads what it writes
            Task<string> errors = process.StandardError.ReadToEndAsync();
            string output = process.StandardOutput.ReadToEnd().Trim();
            process.WaitForExit();
            Passed = process.ExitCode == 0 && output.StartsWith("PASS");
            if (Passed)
            {
                Text = output;
                return;
            }
            if (!output.StartsWith("FAIL")) output = "FAIL: it returned no result\n" + output;
            Text = output + "\n" + errors.Result.TrimEnd();
        }
    }
}
