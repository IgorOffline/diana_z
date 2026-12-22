use crate::Workspace;

pub trait DependencyReader {
    /// Reads the output of `cargo metadata --format-version 1`
    fn read(&self, cargo_metadata: &str) -> Result<Workspace, String>;
}
