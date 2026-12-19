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

        let mut member_directories: Vec<String> = Vec::new();
        let mut internal: BTreeMap<String, Option<String>> = BTreeMap::new();
        let mut in_members: bool = false;
        for (section, line) in sections(&text) {
            if section == "workspace" {
                if key(line) == "members" {
                    in_members = true;
                } else if in_members && line.starts_with(']') {
                    in_members = false;
                } else if in_members {
                    member_directories.extend(quoted(line));
                }
            } else if section == "workspace.dependencies" {
                internal.insert(key(line).to_string(), path_of(line));
            }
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

fn path_of(line: &str) -> Option<String> {
    let after: &str = line.split("path").nth(1)?;
    quoted(after)
}

fn is_workspace_root(directory: &Path) -> bool {
    std::fs::read_to_string(directory.join("Cargo.toml"))
        .is_ok_and(|text| text.lines().any(|line| line.trim() == "[workspace]"))
}
