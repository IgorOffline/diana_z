using System;
using System.Collections.Generic;
using System.Text;

/// <summary>Runs Diana programs, all built together as one Rust program in target/test</summary>
public static class DianaPrograms
{
    /// <summary>Writes a line for each program, a colon and the message it stopped with; thanks to
    /// the colon, a program that stopped with no message still has a line</summary>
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

    /// <summary>For each program the message it stopped with, or nothing when it ran to its end;
    /// a mistake the translator finds counts as the message too</summary>
    public static string[] Run(string name, string[] sources)
    {
        string[] results = Translator.Translate("diana", sources);

        // Which of them became Rust; program 3 becomes the Rust module p3
        List<int> running = new List<int>();
        List<string> mains = new List<string>();
        StringBuilder modules = new StringBuilder();
        for (int i = 0; i < results.Length; i++)
        {
            if (!results[i].Contains("fn ")) continue;
            running.Add(i);
            mains.Add("p" + i + "::main");
            modules.Append("mod p" + i + " {\n" + Runnable(results[i]) + "}\n");
        }

        string programs = "const PROGRAMS: &[fn()] = &[" + string.Join(", ", mains) + "];\n";
        string[] crates = { "diana/diana_math" };
        string[] messages = RustProgram.Run(name, crates, Main + programs + modules);
        if (messages.Length != running.Count)
        {
            throw new Exception(running.Count + " programs left " + messages.Length + " messages");
        }
        // Drops the : that every line starts with
        for (int i = 0; i < messages.Length; i++) results[running[i]] = messages[i].Substring(1);
        return results;
    }

    /// <summary>An expect_fail runs only in tests, so a file that starts with one gets a main that
    /// runs it</summary>
    static string Runnable(string rust)
    {
        if (!rust.StartsWith("#[cfg(test)]")) return rust;
        return rust.Replace("#[cfg(test)]", "").Replace("#[test]", "")
            + "pub fn main() { expect_fail_on_line_1::expect_fail(); }\n";
    }
}
