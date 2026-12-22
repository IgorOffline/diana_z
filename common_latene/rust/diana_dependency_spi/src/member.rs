use std::collections::BTreeSet;
use std::path::PathBuf;

/// One of diana's own crates
#[derive(Clone, PartialEq, Debug)]
pub struct Member {
    pub name: String,
    pub directory: PathBuf,
    /// The other members it depends on
    pub members: BTreeSet<String>,
    /// The outside libraries it asks for in its own Cargo.toml
    pub libraries: BTreeSet<String>,
}

impl Member {
    pub fn is_interface(&self) -> bool {
        self.name.ends_with("_spi")
    }
}
