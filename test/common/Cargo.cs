#:include Project.cs

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

/// <summary>One of Diana's own crates: its folder, which of Diana's other crates it depends on, and
/// the outside libraries it asks for in its own Cargo.toml</summary>
record Member(string Name, string Folder, HashSet<string> Members, HashSet<string> Libraries)
{
    public bool IsInterface => Name.EndsWith("_spi", StringComparison.Ordinal);
}

/// <summary>An outside crate Diana needs, directly or not; its license is null when the crate only
/// points to a license file</summary>
record Dependency(string Name, string Version, string? License);

/// <summary>What cargo knows about the workspace: every crate in its dependency graph, on every
/// platform and with every feature</summary>
static class Cargo
{
    public static readonly List<Member> Members = new();
    public static readonly List<Dependency> Dependencies = new();

    static Cargo()
    {
        using var metadata = JsonDocument.Parse(
            Project.Run("cargo", "metadata", "--format-version", "1", "--all-features"));
        foreach (var package in metadata.RootElement.GetProperty("packages").EnumerateArray())
        {
            if (IsOutside(package))
            {
                Dependencies.Add(new(Text(package, "name")!, Text(package, "version")!,
                    Text(package, "license")));
                continue;
            }
            var needs = package.GetProperty("dependencies").EnumerateArray()
                .ToLookup(IsOutside, need => Text(need, "name")!);
            Members.Add(new(Text(package, "name")!,
                Path.GetDirectoryName(Text(package, "manifest_path"))!,
                needs[false].ToHashSet(), needs[true].ToHashSet()));
        }
    }

    /// <summary>Diana's own crates have no source: they are not from a registry or a git
    /// repository</summary>
    static bool IsOutside(JsonElement package) => Text(package, "source") != null;

    static string? Text(JsonElement package, string key) => package.GetProperty(key).GetString();
}
