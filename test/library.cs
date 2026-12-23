#:include common/Check.cs
#:include common/Cargo.cs

// Each outside library may be used by exactly one of Diana's crates

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

var shared = new Dictionary<string, string>
{
    ["log"] = "it is only an interface itself, which diana_env_logger installs a logger for",
};
var withoutInterface = new Dictionary<string, string>
{
    ["env_logger"] = "the interface it implements is log",
    ["num-traits"] = "it is arithmetic, with nothing to swap it for",
};

var users = Cargo.Members
    .SelectMany(member => member.Libraries.Select(library => (library, member)))
    .ToLookup(use => use.library, use => use.member);
Check.Equal("cargo knows Diana's crates", true, Cargo.Members.Any(m => m.Name == "diana_app"));

None("[workspace.dependencies] has only Diana's crates, others are declared in their adapter",
    WorkspaceDependencies()
        .Where(line => !line.Value.Contains("path =") && !shared.ContainsKey(line.Name))
        .Select(line => line.Name));

None("a library is used by one adapter only",
    from library in users
    where !shared.ContainsKey(library.Key) && library.Count() > 1
    select $"{library.Key} is used by {string.Join(", ", library.Select(user => user.Name))}");

None("an interface uses no outside library",
    from library in users
    where !shared.ContainsKey(library.Key)
    from user in library
    where user.IsInterface
    select $"{user.Name} uses {library.Key}");

None("an adapter depends on an interface in the folder it is in itself",
    from library in users
    where !shared.ContainsKey(library.Key) && !withoutInterface.ContainsKey(library.Key)
    from user in library
    where !Cargo.Members.Any(member => member.IsInterface
        && Path.GetDirectoryName(member.Folder) == Path.GetDirectoryName(user.Folder)
        && user.Members.Contains(member.Name))
    select $"{user.Name}, which uses {library.Key}");

None("every exception is still in use",
    shared.Keys.Concat(withoutInterface.Keys).Where(library => !users.Contains(library)));

None("Diana needs neither music nor Luna",
    Needs("diana_generated").Intersect(new[] { "diana_music", "luna_generated" }));

None("Luna needs nothing of Diana",
    Needs("luna_generated").Intersect(
        new[] { "diana_math", "diana_program_spi", "diana_generated" }));

return Check.Result();

HashSet<string> Needs(string crate)
{
    var found = new HashSet<string>();
    var next = new Stack<string>(new[] { crate });
    while (next.TryPop(out var name))
        foreach (var need in Cargo.Members.Single(member => member.Name == name).Members)
            if (found.Add(need)) next.Push(need);
    return found;
}

void None(string rule, IEnumerable<string> problems) =>
    Check.Equal(rule, "", string.Join("; ", problems));

IEnumerable<(string Name, string Value)> WorkspaceDependencies()
{
    var lines = File.ReadAllLines(Path.Combine(Project.Root, "Cargo.toml"));
    if (lines.Any(line => line.StartsWith("[workspace.dependencies.")))
        throw new Exception("write [workspace.dependencies] as one list, so this can read it");
    var start = Array.IndexOf(lines, "[workspace.dependencies]");
    if (start < 0) throw new Exception("the root Cargo.toml has no [workspace.dependencies]");
    return lines.Skip(start + 1).TakeWhile(line => !line.StartsWith('['))
        .Select(line => line.Split('=', 2)).Where(parts => parts.Length == 2)
        .Select(parts => (parts[0].Trim(), parts[1]));
}
