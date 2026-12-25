#:include Translator.cs

using System;
using System.IO;
using System.Text;

/// <summary>A small Rust program of a test, which asks Diana's crates and writes the answers
/// </summary>
static class RustProgram
{
    /// <summary>What comes before the crates in its Cargo.toml, below its name</summary>
    const string Settings = """
        edition = "2024"

        # It is not one of Diana's own crates
        [workspace]

        [dependencies]

        """;

    /// <summary>The lines it writes, once it is built in target/test; <paramref name="crates"/> are
    /// the folders of the crates it asks, or lines for its Cargo.toml such as skrifa = "0.12345"
    /// </summary>
    public static string[] Run(string name, string[] crates, string source)
    {
        string folder = Path.Combine(Project.Root, "target", "test", name);
        Directory.CreateDirectory(Path.Combine(folder, "src"));

        StringBuilder toml = new StringBuilder();
        toml.Append("[package]\n");
        toml.Append("name = \"" + name + "\"\n");
        toml.Append(Settings);
        foreach (string crate in crates)
        {
            string path = Path.GetFileName(crate) + ".path = \"../../../" + crate + "\"";
            toml.Append((crate.Contains('=') ? crate : path) + "\n");
        }
        string manifest = Path.Combine(folder, "Cargo.toml");
        File.WriteAllText(manifest, toml.ToString());
        File.WriteAllText(Path.Combine(folder, "src", "main.rs"), source);

        string output = Project.Run("cargo", "run", "--quiet", "--manifest-path", manifest);
        return output.Split('\n', StringSplitOptions.RemoveEmptyEntries);
    }
}
