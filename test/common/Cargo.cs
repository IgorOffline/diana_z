using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

/// <summary>One of Diana's own crates</summary>
public class Member
{
    public readonly string Name;
    public readonly string Folder;

    /// <summary>Which of Diana's other crates it depends on</summary>
    public readonly HashSet<string> Members = new HashSet<string>();

    /// <summary>The outside libraries it asks for in its own Cargo.toml</summary>
    public readonly HashSet<string> Libraries = new HashSet<string>();

    public Member(string name, string folder)
    {
        Name = name;
        Folder = folder;
    }

    public bool IsInterface()
    {
        return Name.EndsWith("_spi", StringComparison.Ordinal);
    }
}

/// <summary>An outside crate Diana needs, directly or not</summary>
public class Dependency
{
    public readonly string Name;
    public readonly string Version;

    /// <summary>Null when the crate only points to a license file</summary>
    public readonly string? License;

    public Dependency(string name, string version, string? license)
    {
        Name = name;
        Version = version;
        License = license;
    }
}

/// <summary>What cargo knows about the workspace: every crate in its dependency graph, on every
/// platform and with every feature</summary>
public static class Cargo
{
    public static readonly List<Member> Members = new List<Member>();
    public static readonly List<Dependency> Dependencies = new List<Dependency>();

    // Runs once, before the first use of the lists
    static Cargo()
    {
        string json =
            Project.Run("cargo", "metadata", "--format-version", "1", "--all-features");
        using (JsonDocument metadata = JsonDocument.Parse(json))
        {
            JsonElement packages = metadata.RootElement.GetProperty("packages");
            foreach (JsonElement package in packages.EnumerateArray())
            {
                if (IsOutside(package)) Dependencies.Add(ReadDependency(package));
                else Members.Add(ReadMember(package));
            }
        }
    }

    static Dependency ReadDependency(JsonElement package)
    {
        return new Dependency(
            Text(package, "name")!, Text(package, "version")!, Text(package, "license"));
    }

    static Member ReadMember(JsonElement package)
    {
        string folder = Path.GetDirectoryName(Text(package, "manifest_path"))!;
        Member member = new Member(Text(package, "name")!, folder);
        foreach (JsonElement need in package.GetProperty("dependencies").EnumerateArray())
        {
            string name = Text(need, "name")!;
            if (IsOutside(need)) member.Libraries.Add(name);
            else member.Members.Add(name);
        }
        return member;
    }

    /// <summary>An outside crate has a source, a registry or a git repository; Diana's own crates
    /// have none</summary>
    static bool IsOutside(JsonElement package)
    {
        return Text(package, "source") != null;
    }

    static string? Text(JsonElement package, string key)
    {
        return package.GetProperty(key).GetString();
    }
}
