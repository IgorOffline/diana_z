using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;

/// <summary>Each outside library may be used by exactly one of Diana's crates</summary>
[TestFixture]
public class LibraryTests
{
    // The exceptions, and why they are allowed
    private static readonly Dictionary<string, string> shared = new Dictionary<string, string>
    {
        ["log"] = "it is only an interface itself, which diana_env_logger installs a logger for",
    };
    private static readonly Dictionary<string, string> withoutInterface =
        new Dictionary<string, string>
        {
            ["env_logger"] = "the interface it implements is log",
        };

    [Test]
    public void CargoKnowsTheCrates()
    {
        Assert.That(Find("diana_app"), Is.Not.Null);
    }

    // The others are declared in their adapter
    [Test]
    public void WorkspaceDependenciesAreOnlyDianasCrates()
    {
        List<string> problems = new List<string>();
        foreach (string line in WorkspaceDependencies())
        {
            string name = line.Split('=')[0].Trim();
            if (!line.Contains("path =") && !shared.ContainsKey(name)) problems.Add(name);
        }

        Assert.That(problems, Is.Empty);
    }

    [Test]
    public void LibraryIsUsedByOneAdapterOnly()
    {
        List<string> problems = new List<string>();
        foreach (KeyValuePair<string, List<Member>> library in UsersOfLibraries())
        {
            if (shared.ContainsKey(library.Key) || library.Value.Count == 1) continue;
            foreach (Member user in library.Value) problems.Add(user.Name + " uses " + library.Key);
        }

        Assert.That(problems, Is.Empty);
    }

    [Test]
    public void InterfaceUsesNoOutsideLibrary()
    {
        List<string> problems = new List<string>();
        foreach (KeyValuePair<string, List<Member>> library in UsersOfLibraries())
        {
            if (shared.ContainsKey(library.Key)) continue;
            foreach (Member user in library.Value)
            {
                if (user.IsInterface()) problems.Add(user.Name + " uses " + library.Key);
            }
        }

        Assert.That(problems, Is.Empty);
    }

    [Test]
    public void AdapterDependsOnAnInterfaceInItsOwnFolder()
    {
        List<string> problems = new List<string>();
        foreach (KeyValuePair<string, List<Member>> library in UsersOfLibraries())
        {
            if (shared.ContainsKey(library.Key)) continue;
            if (withoutInterface.ContainsKey(library.Key)) continue;
            foreach (Member user in library.Value)
            {
                if (!HasInterface(user)) problems.Add(user.Name + " uses " + library.Key);
            }
        }

        Assert.That(problems, Is.Empty);
    }

    [Test]
    public void EveryExceptionIsStillInUse()
    {
        Dictionary<string, List<Member>> users = UsersOfLibraries();

        Assert.That(shared.Keys, Is.SubsetOf(users.Keys));
        Assert.That(withoutInterface.Keys, Is.SubsetOf(users.Keys));
    }

    [Test]
    public void DianaNeedsNeitherMusicNorLuna()
    {
        Assert.That(NeededOf("diana_generated", "diana_music", "luna_generated"), Is.Empty);
    }

    [Test]
    public void LunaNeedsNothingOfDiana()
    {
        Assert.That(
            NeededOf("luna_generated", "diana_math", "diana_program_spi", "diana_generated"),
            Is.Empty);
    }

    // Each outside library, and the crates that use it
    private static Dictionary<string, List<Member>> UsersOfLibraries()
    {
        Dictionary<string, List<Member>> users = new Dictionary<string, List<Member>>();
        foreach (Member member in Cargo.Members)
        {
            foreach (string library in member.Libraries)
            {
                if (!users.ContainsKey(library)) users.Add(library, new List<Member>());
                users[library].Add(member);
            }
        }
        return users;
    }

    // One of Diana's crates by its name, or null
    private static Member? Find(string name)
    {
        foreach (Member member in Cargo.Members)
        {
            if (member.Name == name) return member;
        }
        return null;
    }

    // Whether the crate depends on an interface in the same folder
    private static bool HasInterface(Member user)
    {
        foreach (string name in user.Members)
        {
            Member? other = Find(name);
            if (other != null && other.IsInterface()
                && Path.GetDirectoryName(other.Folder) == Path.GetDirectoryName(user.Folder))
            {
                return true;
            }
        }
        return false;
    }

    // Which of these others the crate needs, directly or not
    private static List<string> NeededOf(string crate, params string[] others)
    {
        HashSet<string> needs = new HashSet<string>();
        AddNeeds(crate, needs);
        List<string> needed = new List<string>();
        foreach (string other in others)
        {
            if (needs.Contains(other)) needed.Add(other);
        }
        return needed;
    }

    // Adds what the crate needs, and what those crates need in turn
    private static void AddNeeds(string crate, HashSet<string> needs)
    {
        Member? member = Find(crate);
        if (member == null) throw new Exception("Diana has no crate " + crate);
        foreach (string need in member.Members)
        {
            // Add returns false when the crate is already in the set, so each is looked at once
            if (needs.Add(need)) AddNeeds(need, needs);
        }
    }

    // The lines of [workspace.dependencies] in the root Cargo.toml, such as log = "0.4"
    private static List<string> WorkspaceDependencies()
    {
        List<string> dependencies = new List<string>();
        bool found = false;
        bool inside = false;
        foreach (string line in File.ReadAllLines(Path.Combine(Project.Root, "Cargo.toml")))
        {
            if (line.StartsWith("[workspace.dependencies."))
            {
                throw new Exception(
                    "write [workspace.dependencies] as one list, so this can read it");
            }
            if (line.StartsWith('['))
            {
                inside = line == "[workspace.dependencies]";
                if (inside) found = true;
            }
            else if (inside && line.Contains('=')) dependencies.Add(line);
        }
        if (!found) throw new Exception("the root Cargo.toml has no [workspace.dependencies]");
        return dependencies;
    }
}
