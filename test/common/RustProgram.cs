#:include Translator.cs

using System;
using System.IO;
using System.Linq;

/// <summary>A small Rust program of a test, which asks Diana's crates and writes the answers
/// </summary>
static class RustProgram
{
    /// <summary>The lines it writes, once it is built in target/test; <paramref name="crates"/> are
    /// the folders of the crates it asks</summary>
    public static string[] Run(string name, string[] crates, string source)
    {
        var folder = Path.Combine(Project.Root, "target", "test", name);
        Directory.CreateDirectory(Path.Combine(folder, "src"));
        var manifest = Path.Combine(folder, "Cargo.toml");
        var dependencies = crates.Select(crate =>
            $"{Path.GetFileName(crate)}.path = \"../../../{crate}\"\n");
        File.WriteAllText(manifest, $"""
            [package]
            name = "{name}"
            edition = "2024"

            # It is not one of Diana's own crates
            [workspace]

            [dependencies]
            {string.Concat(dependencies)}
            """);
        File.WriteAllText(Path.Combine(folder, "src", "main.rs"), source);
        return Project.Run("cargo", "run", "--quiet", "--manifest-path", manifest)
            .Split('\n', StringSplitOptions.RemoveEmptyEntries);
    }
}
