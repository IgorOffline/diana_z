use std::path::Path;
use std::process::{Command, Output};

use diana_dependency_spi::{Dependency, DependencyReader};

/// Every outside crate in the workspace's dependency graph, on every platform and with every feature
pub fn dependencies_of_this_workspace(
    reader: &dyn DependencyReader,
) -> Result<Vec<Dependency>, String> {
    let cargo: String = std::env::var("CARGO").unwrap_or_else(|_| "cargo".to_string());
    let output: Output = Command::new(cargo)
        .args(["metadata", "--format-version", "1", "--all-features"])
        .current_dir(Path::new(env!("CARGO_MANIFEST_DIR")))
        .output()
        .map_err(|error| format!("cannot run cargo metadata: {error}"))?;
    if !output.status.success() {
        return Err(format!(
            "cargo metadata failed: {}",
            String::from_utf8_lossy(&output.stderr)
        ));
    }

    let cargo_metadata: String =
        String::from_utf8(output.stdout).map_err(|error| error.to_string())?;
    reader.read(&cargo_metadata)
}
