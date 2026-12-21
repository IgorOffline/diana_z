use std::collections::BTreeMap;
use std::path::{Path, PathBuf};

use crate::Manifest;
use crate::manifest::{key, quoted, sections};

pub struct Workspace {
    pub root: PathBuf,
    /// Name to path, from [workspace.dependencies]: diana's own crates
    pub internal: BTreeMap<String, Option<String>>,
    pub members: Vec<Manifest>,
}

impl Workspace {
    pub fn load(root: &Path) -> Result<Workspace, String> {
        let path: PathBuf = root.join("Cargo.toml");
        let text: String = std::fs::read_to_string(&path)
            .map_err(|error| format!("{}: {error}", path.display()))?;

        let mut member_patterns: Vec<String> = Vec::new();
        let mut internal: BTreeMap<String, Option<String>> = BTreeMap::new();
        let mut in_members: bool = false;
        for (section, line) in sections(&text) {
            if section == "workspace" && key(line) == "members" {
                in_members = true;
            }
            if section == "workspace" && in_members {
                member_patterns.extend(all_quoted(line));
                in_members = !line.contains(']');
            } else if section == "workspace.dependencies" {
                internal.insert(key(line).to_string(), path_of(line));
            }
        }

        let mut member_directories: Vec<String> = Vec::new();
        for pattern in &member_patterns {
            member_directories.extend(expand(root, pattern)?);
        }
        let members = member_directories
            .iter()
            .map(|directory| Manifest::read(root, directory))
            .collect::<Result<Vec<_>, _>>()?;
        Ok(Workspace {
            root: root.to_path_buf(),
            internal,
            members,
        })
    }

    pub fn of_this_crate() -> Result<Workspace, String> {
        let here: &Path = Path::new(env!("CARGO_MANIFEST_DIR"));
        let root: &Path = here
            .ancestors()
            .skip(1)
            .find(|directory| is_workspace_root(directory))
            .ok_or("no Cargo.toml with [workspace] above diana_isolation")?;
        Workspace::load(root)
    }

    pub fn outside_dependencies(&self) -> BTreeMap<&str, Vec<&Manifest>> {
        let mut users: BTreeMap<&str, Vec<&Manifest>> = BTreeMap::new();
        for member in &self.members {
            for dependency in &member.dependencies {
                if !self.internal.contains_key(dependency) {
                    users.entry(dependency.as_str()).or_default().push(member);
                }
            }
        }
        users
    }
}

/// Every "quoted" text on the line: `["a", "b"]` gives a and b
fn all_quoted(line: &str) -> Vec<String> {
    line.split('"')
        .skip(1)
        .step_by(2)
        .map(str::to_string)
        .collect()
}

/// Expands a member like `common_latene/diana_rs/*/*` into the crate folders it matches
///
/// A `*` stands for one whole folder name, as in the root Cargo.toml
fn expand(root: &Path, pattern: &str) -> Result<Vec<String>, String> {
    let mut matches: Vec<PathBuf> = vec![PathBuf::new()];
    for part in pattern.split('/') {
        if part != "*" {
            matches
                .iter_mut()
                .for_each(|directory| directory.push(part));
            continue;
        }
        let mut deeper: Vec<PathBuf> = Vec::new();
        for directory in &matches {
            let entries = std::fs::read_dir(root.join(directory))
                .map_err(|error| format!("{}: {error}", root.join(directory).display()))?;
            for entry in entries {
                let entry = entry.map_err(|error| error.to_string())?;
                if entry.path().is_dir() {
                    deeper.push(directory.join(entry.file_name()));
                }
            }
        }
        matches = deeper;
    }
    if pattern.contains('*') {
        matches.retain(|directory| root.join(directory).join("Cargo.toml").is_file());
    }
    matches.sort();
    Ok(matches
        .iter()
        .map(|directory| directory.to_string_lossy().replace('\\', "/"))
        .collect())
}

fn path_of(line: &str) -> Option<String> {
    let after: &str = line.split("path").nth(1)?;
    quoted(after)
}

fn is_workspace_root(directory: &Path) -> bool {
    std::fs::read_to_string(directory.join("Cargo.toml"))
        .is_ok_and(|text| text.lines().any(|line| line.trim() == "[workspace]"))
}
