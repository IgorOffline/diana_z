#:include RustProgram.cs

using System;
using System.Linq;

/// <summary>Runs Diana programs, all built together as one Rust program in target/test</summary>
static class DianaPrograms
{
    /// <summary>For each program the message it stopped with, or nothing when it ran to its end;
    /// a mistake the translator finds counts as the message too</summary>
    public static string[] Run(string name, string[] sources)
    {
        var results = Translator.Translate("diana", sources);
        var running = results.Select((rust, i) => (rust, i))
            .Where(program => program.rust.Contains("fn ")).ToArray();

        var messages = RustProgram.Run(name, new[] { "diana/diana_math" },
            Main + $"const PROGRAMS: &[fn()] = &[{Join(", ", i => $"p{i}::main")}];\n"
            + Join("", i => $"mod p{i} {{\n{Runnable(results[i])}}}\n"));
        if (messages.Length != running.Length)
            throw new Exception($"{running.Length} programs left {messages.Length} messages");
        foreach (var ((_, i), message) in running.Zip(messages)) results[i] = message[1..];
        return results;

        string Join(string between, Func<int, string> write) =>
            string.Join(between, running.Select(program => write(program.i)));
    }

    /// <summary>An expect_fail runs only in tests, so a file that starts with one gets a main that
    /// runs it</summary>
    static string Runnable(string rust) => !rust.StartsWith("#[cfg(test)]") ? rust
        : rust.Replace("#[cfg(test)]", "").Replace("#[test]", "")
            + "pub fn main() { expect_fail_on_line_1::expect_fail(); }\n";

    /// <summary>Writes a line for each program: : and the message it stopped with</summary>
    const string Main = """
        #![allow(warnings)]

        fn main() {
            std::panic::set_hook(Box::new(|_| {}));
            for program in PROGRAMS {
                let message = match std::panic::catch_unwind(program) {
                    Ok(()) => String::new(),
                    Err(stopped) => match stopped.downcast::<String>() {
                        Ok(message) => *message,
                        Err(stopped) => stopped.downcast::<&str>().unwrap().to_string(),
                    },
                };
                println!(":{message}");
            }
        }

        """;
}
