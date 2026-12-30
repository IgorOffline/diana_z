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

    private Member(string name, string folder)
    {
        Name = name;
        Folder = folder;
    }

    /// <summary>Names each value as it is given, so that two of one type cannot trade
    /// places</summary>
    public class Builder
    {
        string? name;
        string? folder;

        public Builder Name(string name)
        {
            this.name = name;
            return this;
        }

        public Builder Folder(string folder)
        {
            this.folder = folder;
            return this;
        }

        public Member Build()
        {
            if (name is null || folder is null)
            {
                throw new InvalidOperationException("a Member needs its name and folder");
            }
            return new Member(name, folder);
        }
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

    /// <summary>Empty when the crate only points to a license file</summary>
    public readonly string? License;

    private Dependency(string name, string version, string? license)
    {
        Name = name;
        Version = version;
        License = license;
    }

    /// <summary>Names each value as it is given, so that two of one type cannot trade
    /// places</summary>
    public class Builder
    {
        string? name;
        string? version;
        string? license;

        public Builder Name(string name)
        {
            this.name = name;
            return this;
        }

        public Builder Version(string version)
        {
            this.version = version;
            return this;
        }

        public Builder License(string? license)
        {
            this.license = license;
            return this;
        }

        public Dependency Build()
        {
            if (name is null || version is null)
            {
                throw new InvalidOperationException("a Dependency needs its name and version");
            }
            return new Dependency(name, version, license);
        }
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
        return new Dependency.Builder()
            .Name(Text(package, "name"))
            .Version(Text(package, "version"))
            .License(TextIfAny(package, "license"))
            .Build();
    }

    static Member ReadMember(JsonElement package)
    {
        string folder =
            Path.GetDirectoryName(Text(package, "manifest_path"))
            ?? throw new InvalidOperationException("a manifest path has no folder");
        Member member = new Member.Builder()
            .Name(Text(package, "name"))
            .Folder(folder)
            .Build();
        foreach (JsonElement need in package.GetProperty("dependencies").EnumerateArray())
        {
            string name = Text(need, "name");
            if (IsOutside(need)) member.Libraries.Add(name);
            else member.Members.Add(name);
        }
        return member;
    }

    /// <summary>An outside crate has a source, a registry or a git repository; Diana's own crates
    /// have none</summary>
    static bool IsOutside(JsonElement package)
    {
        return TextIfAny(package, "source") is not null;
    }

    // The text under the key, which the package must have
    static string Text(JsonElement package, string key)
    {
        return TextIfAny(package, key)
            ?? throw new InvalidOperationException("a package has no " + key);
    }

    // The text under the key, if the package has one
    static string? TextIfAny(JsonElement package, string key)
    {
        return package.GetProperty(key).GetString();
    }
}
