use std::path::{Path, PathBuf};

/// The parts of a Cargo.toml the isolation rules look at
///
/// Reads only the simple TOML layout this workspace uses
pub struct Manifest {
    pub directory: PathBuf,
    pub name: String,
    pub dependencies: Vec<String>,
}

impl Manifest {
    pub fn read(root: &Path, directory: &str) -> Result<Manifest, String> {
        let path: PathBuf = root.join(directory).join("Cargo.toml");
        let text: String = std::fs::read_to_string(&path)
            .map_err(|error| format!("{}: {error}", path.display()))?;

        let mut name: Option<String> = None;
        let mut dependencies: Vec<String> = Vec::new();
        for (section, line) in sections(&text) {
            if section == "package" && key(line) == "name" {
                name = Some(quoted(line).ok_or(format!("{}: unreadable name", path.display()))?);
            } else if is_dependency_section(section) {
                dependencies.push(key(line).to_string());
            }
        }

        Ok(Manifest {
            directory: PathBuf::from(directory),
            name: name.ok_or(format!("{}: [package] has no name", path.display()))?,
            dependencies,
        })
    }

    pub fn is_interface(&self) -> bool {
        self.name.ends_with("_spi")
    }
}

/// Yields every meaningful line together with the [section] it is in
pub(crate) fn sections(text: &str) -> impl Iterator<Item = (&str, &str)> {
    let mut section: &str = "";
    text.lines().filter_map(move |line| {
        let line: &str = line.trim();
        if line.is_empty() || line.starts_with('#') {
            return None;
        }
        if let Some(header) = line.strip_prefix('[') {
            section = header.trim_matches(|c| c == '[' || c == ']');
            return None;
        }
        Some((section, line))
    })
}

/// `serde.workspace = true` and `serde = "1"` both give `serde`
pub(crate) fn key(line: &str) -> &str {
    line.split(['=', '.']).next().unwrap_or("").trim()
}

pub(crate) fn quoted(line: &str) -> Option<String> {
    Some(line.split('"').nth(1)?.to_string())
}

fn is_dependency_section(section: &str) -> bool {
    section.ends_with("dependencies") && !section.starts_with("workspace")
}
