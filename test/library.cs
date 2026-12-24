#:include common/Check.cs
#:include common/Cargo.cs

// Each outside library may be used by exactly one of Diana's crates

using System;
using System.Collections.Generic;
using System.IO;

// The exceptions, and why they are allowed
Dictionary<string, string> shared = new Dictionary<string, string>();
shared.Add("log",
    "it is only an interface itself, which diana_env_logger installs a logger for");
Dictionary<string, string> withoutInterface = new Dictionary<string, string>();
withoutInterface.Add("env_logger", "the interface it implements is log");

Check.Equal("cargo knows Diana's crates", true, Find("diana_app") != null);

List<string> problems = new List<string>();
foreach (string line in WorkspaceDependencies())
{
    string name = line.Split('=')[0].Trim();
    if (!line.Contains("path =") && !shared.ContainsKey(name)) problems.Add(name);
}
None("[workspace.dependencies] has only Diana's crates, others are declared in their adapter",
    problems);

// Each outside library, and the crates that use it
Dictionary<string, List<Member>> users = new Dictionary<string, List<Member>>();
foreach (Member member in Cargo.Members)
{
    foreach (string library in member.Libraries)
    {
        if (!users.ContainsKey(library)) users.Add(library, new List<Member>());
        users[library].Add(member);
    }
}

List<string> usedTwice = new List<string>();
List<string> usedByInterface = new List<string>();
List<string> usedWithoutInterface = new List<string>();
foreach (string library in users.Keys)
{
    if (shared.ContainsKey(library)) continue;
    List<string> names = new List<string>();
    foreach (Member user in users[library])
    {
        names.Add(user.Name);
        if (user.IsInterface()) usedByInterface.Add(user.Name + " uses " + library);
        if (!withoutInterface.ContainsKey(library) && !HasInterface(user))
        {
            usedWithoutInterface.Add(user.Name + ", which uses " + library);
        }
    }
    if (names.Count > 1) usedTwice.Add(library + " is used by " + string.Join(", ", names));
}
None("a library is used by one adapter only", usedTwice);
None("an interface uses no outside library", usedByInterface);
None("an adapter depends on an interface in the folder it is in itself", usedWithoutInterface);

List<string> unused = new List<string>();
foreach (string library in shared.Keys)
{
    if (!users.ContainsKey(library)) unused.Add(library);
}
foreach (string library in withoutInterface.Keys)
{
    if (!users.ContainsKey(library)) unused.Add(library);
}
None("every exception is still in use", unused);

None("Diana needs neither music nor Luna",
    NeededOf("diana_generated", "diana_music", "luna_generated"));

None("Luna needs nothing of Diana",
    NeededOf("luna_generated", "diana_math", "diana_program_spi", "diana_generated"));

return Check.Result();

static void None(string rule, List<string> problems)
{
    Check.Equal(rule, "", string.Join("; ", problems));
}

// One of Diana's crates by its name, or null
static Member? Find(string name)
{
    foreach (Member member in Cargo.Members)
    {
        if (member.Name == name) return member;
    }
    return null;
}

// Whether the crate depends on an interface in the same folder
static bool HasInterface(Member user)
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
static List<string> NeededOf(string crate, params string[] others)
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
static void AddNeeds(string crate, HashSet<string> needs)
{
    Member? member = Find(crate);
    if (member == null) throw new Exception("Diana has no crate " + crate);
    foreach (string need in member.Members)
    {
        // Add returns false when the crate is already in the set, so each crate is looked at once
        if (needs.Add(need)) AddNeeds(need, needs);
    }
}

// The lines of [workspace.dependencies] in the root Cargo.toml, such as log = "0.4"
static List<string> WorkspaceDependencies()
{
    List<string> dependencies = new List<string>();
    bool found = false;
    bool inside = false;
    foreach (string line in File.ReadAllLines(Path.Combine(Project.Root, "Cargo.toml")))
    {
        if (line.StartsWith("[workspace.dependencies."))
        {
            throw new Exception("write [workspace.dependencies] as one list, so this can read it");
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
