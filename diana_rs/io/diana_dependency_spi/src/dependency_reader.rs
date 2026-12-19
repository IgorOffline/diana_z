use crate::Dependency;

pub trait DependencyReader {
    /// Reads the output of `cargo metadata --format-version 1`
    /// and returns the outside crates, leaving out diana's own
    fn read(&self, cargo_metadata: &str) -> Result<Vec<Dependency>, String>;
}
