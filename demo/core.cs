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
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;

const int MusicAfterMs = 1800;
const int CloseAfterMs = 4750;
// Each one compiles, so more at once would only slow them all down
const int TestsAtOnce = 4;

var showsWindows = !args.Contains("--no-window");

var languages = new[] { "diana", "luna" };
var antlr = Rooted("tool/antlr-4.13.2-complete.jar");
var javaFormatter = Rooted("tool/google-java-format-2.0.0-all-deps.jar");
var java = Project.JdkTool("java");
// C# has no mouse of its own, and Java's works on every system
var robot = Rooted("demo/Robot.java");

// The generated lexers and parsers, and all the compiled Java
var javaBuild = Rooted("target/java");
var classes = Path.Combine(javaBuild, "classes");
// The small Rust programs of the C# tests, and what cargo has compiled for them
var testBuild = Rooted("target/test");

// The Java of what the languages share and of each language, and the Rust written by hand
var javaSource = languages.Select(language => Path.Combine(Home(language), "java"))
    .Prepend(Rooted("compiler")).ToArray();
var rustSource = new[]
{
    Rooted("body"), Rooted("diana/diana_math"), Rooted("diana/diana_program_spi"),
};

// Diana's programs that this one has started; they are stopped when it ends
var started = new List<Process>();
AppDomain.CurrentDomain.ProcessExit += (_, _) => StopStarted();
Console.CancelKeyPress += (_, _) => StopStarted();

// What the demo needs is checked first, before anything is deleted
var taplo = Taplo();
if (showsWindows) Run(java, robot, "--check");

Say("formatting the Java, the Rust, the TOML and the C#");
FormatSources();

Say("cleaning up what is generated");
Clean();

Say("building the translators");
BuildTranslators();

Say("translating the modules");
foreach (var language in languages) TranslateModules(language);

// They test the translators and the crates, so those come first, and everything else after
Say("running the C# tests");
Test();

Say("compiling the programs");
Run("cargo", "build", "--quiet", "--bins");

if (!showsWindows)
{
    Say("done, without the windows");
    return;
}

Say("the gfx slides");
var slides = StartProgram("gfx");
slides.WaitForExit();
if (slides.ExitCode != 0) Fail("gfx failed");

Say("the four rectangles");
var picker = StartProgram("diana");
Run(java, robot, picker.Id.ToString());
Thread.Sleep(MusicAfterMs);
Say("the music of rhythm.luna");
picker.Kill();
PlayRhythm();
Thread.Sleep(CloseAfterMs);
Say("done");

static string Rooted(string path) => Path.Combine(Project.Root, path);

// A language's own folder, such as diana
static string Home(string language) => Rooted(language);

// The folder a language's modules are translated into
static string Crate(string language) => Path.Combine(Home(language), "generated", "src");

static void Say(string message) => Console.WriteLine("demo.cs: " + message);

static void Fail(string message)
{
    Console.Error.WriteLine("demo.cs: " + message);
    Environment.Exit(1);
}

// Every file with this ending in the folder and in the folders in it
static string[] Files(string folder, string ending)
{
    var found = Directory.GetFiles(folder, "*" + ending, SearchOption.AllDirectories);
    if (found.Length == 0) Fail($"no *{ending} files under {folder}");
    return Sorted(found);
}

static string[] Sorted(IEnumerable<string> paths) =>
    paths.OrderBy(path => path, StringComparer.Ordinal).ToArray();

// Its parts are texts, or lists of them
static ProcessStartInfo Command(string program, params object[] parts)
{
    var info = new ProcessStartInfo(program) { WorkingDirectory = Project.Root };
    foreach (var part in parts)
    {
        if (part is string text) info.ArgumentList.Add(text);
        else foreach (var each in (IEnumerable<string>)part) info.ArgumentList.Add(each);
    }
    return info;
}

static Process Start(ProcessStartInfo info)
{
    try
    {
        return Process.Start(info)!;
    }
    catch (System.ComponentModel.Win32Exception e)
    {
        Fail($"cannot run {info.FileName}: {e.Message}");
        throw;
    }
}

// Runs a command until it ends; on failure, exits with its exit code
static void Finish(ProcessStartInfo info)
{
    using var process = Start(info);
    process.WaitForExit();
    if (process.ExitCode != 0) Environment.Exit(process.ExitCode);
}

static void Run(string program, params object[] parts) => Finish(Command(program, parts));

static void Rustfmt(string[] sources) => Run("rustfmt", "--edition", "2024", sources);

// The TOML formatter for this system, such as tool/taplo-linux-x86_64/taplo-linux-x86_64
static string Taplo()
{
    var found = Sorted(Directory.GetDirectories(Project.Tool, "taplo*")
        .SelectMany(folder => Directory.GetFiles(folder, "taplo*")));
    if (found.Length == 0)
        Fail($"no taplo in {Project.Tool}, expected tool/taplo-<system>/taplo-<system>");
    // Unpacked from its .gz, it is not marked as a program yet
    if (!OperatingSystem.IsWindows())
        File.SetUnixFileMode(found[0], File.GetUnixFileMode(found[0]) | UnixFileMode.UserExecute);
    return found[0];
}

// This program is formatted too; what that changes takes effect on the next run
void FormatSources()
{
    Run(java, "-jar", javaFormatter, "--replace", robot,
        javaSource.SelectMany(folder => Files(folder, ".java")));
    Rustfmt(rustSource.SelectMany(folder => Files(folder, ".rs")).ToArray());
    var toml = Command(taplo, "fmt", "--option", "column_width=100",
        Sorted(Directory.GetFiles(Project.Root, "*.toml")),
        Sorted(Directory.GetFiles(Rooted(".cargo"), "*.toml")),
        languages.Select(Home).Prepend(Rooted("body"))
            .SelectMany(folder => Files(folder, ".toml")));
    // Otherwise it lists every file it looks at
    toml.Environment["RUST_LOG"] = "warn";
    Finish(toml);
    // Spaces, indentation and braces; it does not break up long lines
    Run(Project.Dotnet, "format", "whitespace", Project.Root, "--folder",
        "--include", "demo.cs", "demo/", "test/");
}

// Deletes the Java build, the Rust programs of the C# tests and every translated .rs file;
// anything else, such as the .gitignore next to those and Diana's compiled crates, is kept
void Clean()
{
    foreach (var folder in new[] { javaBuild, testBuild })
        if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
    foreach (var language in languages)
    {
        Directory.CreateDirectory(Crate(language));
        foreach (var file in Directory.GetFiles(Crate(language), "*.rs")) File.Delete(file);
    }
}

// Each language's lexer and parser, generated into its own Java package and compiled together
// with the Java in javaSource
void BuildTranslators()
{
    var generated = Path.Combine(javaBuild, "gen");
    foreach (var language in languages)
    {
        var folder = Path.Combine(generated, language);
        Directory.CreateDirectory(folder);
        // The lexer comes before its parser, which reads its tokens from <Name>Lexer.tokens
        var name = char.ToUpperInvariant(language[0]) + language[1..];
        Run(java, "-jar", antlr, "-visitor", "-no-listener", "-Xexact-output-dir",
            "-package", language, "-o", folder, "-lib", folder,
            Path.Combine(Home(language), "g4", name + "Lexer.g4"),
            Path.Combine(Home(language), "g4", name + "Parser.g4"));
    }
    Run(Project.JdkTool("javac"), "-cp", antlr, "-d", classes, Files(generated, ".java"),
        javaSource.SelectMany(folder => Files(folder, ".java")));
}

// Every module of the language becomes <name>.rs in its crate, plus a lib.rs listing them;
// a mistake in a module is reported by the translator, and stops the demo
//
// module.sha256 gets each file's fingerprint, so git shows when a translation has changed;
// those are taken before rustfmt, so a newer nightly rustfmt does not change them
void TranslateModules(string language)
{
    var modules = Files(Path.Combine(Home(language), "module"), "." + language);
    var classpath = classes + Path.PathSeparator + antlr;
    // Side by side, as each one starts its own Java; without -XX:-UsePerfData they could all want
    // the same file for their performance data
    var exitCodes = modules.AsParallel().Select(module =>
    {
        var name = Path.GetFileNameWithoutExtension(module);
        var target = Path.Combine(Crate(language), name + ".rs");
        using var process = Start(Command(java, "-XX:-UsePerfData", "-cp", classpath,
            language + ".Main", "--module", module, target));
        process.WaitForExit();
        return process.ExitCode;
    }).ToArray();
    if (exitCodes.Any(code => code != 0)) Environment.Exit(1);

    var names = Sorted(modules.Select(module => Path.GetFileNameWithoutExtension(module)));
    File.WriteAllText(Path.Combine(Crate(language), "lib.rs"),
        "// Generated by demo.cs, do not edit\n\n"
        + string.Concat(names.Select(name => $"pub mod {name};\n"))
        + Programs(language, names));

    var rust = Files(Crate(language), ".rs");
    var hashes = Path.Combine(Home(language), "module.sha256");
    var before = File.Exists(hashes) ? File.ReadAllText(hashes) : "";
    // sha256sum lines: "<hash>  <file>"
    var after = string.Concat(rust.Select(file =>
        $"{Project.Sha256(file)}  {Path.GetFileName(file)}\n"));
    if (before != after)
    {
        File.WriteAllText(hashes, after);
        Say($"the Rust from {language} has changed, see git diff {language}/module.sha256");
    }
    Rustfmt(rust);
}

// The modules with a main, by name, so one Rust program can run each of them
static string Programs(string language, string[] names)
{
    var programs = names.Where(name =>
        File.ReadLines(Path.Combine(Crate(language), name + ".rs")).Contains("pub fn main() {"));
    var list = string.Concat(programs.Select(name => $"(\"{name}\", {name}::main),"));
    return list == "" ? "" : $"\npub const PROGRAMS: &[(&str, fn())] = &[{list}];\n";
}

// Each .cs file directly in the test folder is a program of its own, and what they share is in
// test/common; all of them run, some at the same time, and then every one has to have passed
void Test()
{
    var tests = Sorted(Directory.GetFiles(Rooted("test"), "*.cs"));
    if (tests.Length == 0) Fail("no tests in " + Rooted("test"));
    var failed = new List<string>();
    var results = tests.AsParallel().AsOrdered().WithDegreeOfParallelism(TestsAtOnce)
        .WithMergeOptions(ParallelMergeOptions.NotBuffered)
        .Select(test => (Name: Path.GetFileName(test), Result: TestResult(test)));
    foreach (var (name, (passed, text)) in results)
    {
        Say($"test/{name} {text}");
        if (!passed) failed.Add(name);
    }
    if (failed.Count > 0)
        Fail("stopped, as these did not pass: " + string.Join(", ", failed));
}

// Runs one test; it passes only when it returns PASS, which is 0, and also says PASS, as a program
// that returns nothing ends with 0 as well. Its output is kept, so tests that run at the same time
// do not mix theirs
static (bool Passed, string Text) TestResult(string test)
{
    var info = Command(Project.Dotnet, "run", test);
    info.RedirectStandardOutput = true;
    info.RedirectStandardError = true;
    using var process = Start(info);
    var errors = process.StandardError.ReadToEndAsync();
    var output = process.StandardOutput.ReadToEnd().Trim();
    process.WaitForExit();
    if (process.ExitCode == 0 && output.StartsWith("PASS")) return (true, output);
    var result = output.StartsWith("FAIL") ? output : "FAIL: it returned no result\n" + output;
    return (false, $"{result}\n{errors.Result.TrimEnd()}");
}

// Starts one of Diana's programs
Process StartProgram(string name)
{
    var info = Command(Rooted("target/debug/" + name));
    // Whatever RUST_LOG the user has set, PlayRhythm needs this log
    info.Environment["RUST_LOG"] = "warn,diana=debug";
    info.RedirectStandardError = name == "rhythm";
    var process = Start(info);
    started.Add(process);
    return process;
}

void StopStarted()
{
    foreach (var process in started.Where(process => !process.HasExited)) process.Kill();
}

// Shows and plays rhythm.luna, and leaves its window open;
// returns when the last note has ended, which the program logs
void PlayRhythm()
{
    var log = StartProgram("rhythm").StandardError;
    while (log.ReadLine() is { } line)
    {
        Console.Error.WriteLine(line);
        if (line.Contains(": finished all ")) return;
    }
    Fail("rhythm was closed before its last note");
}
