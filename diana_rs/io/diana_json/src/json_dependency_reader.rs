use diana_dependency_spi::{Dependency, DependencyReader};
use serde_json::Value;

pub struct JsonDependencyReader;

impl DependencyReader for JsonDependencyReader {
    fn read(&self, cargo_metadata: &str) -> Result<Vec<Dependency>, String> {
        let metadata: Value =
            serde_json::from_str(cargo_metadata).map_err(|error| error.to_string())?;
        let packages: &Vec<Value> = metadata["packages"]
            .as_array()
            .ok_or("cargo metadata has no packages")?;

        packages
            .iter()
            // Workspace members have no source: they are diana itself
            .filter(|package| package["source"].is_string())
            .map(|package| {
                let text = |key: &str| package[key].as_str().map(str::to_string);
                Ok(Dependency {
                    name: text("name").ok_or("a package has no name")?,
                    version: text("version").unwrap_or_default(),
                    license: text("license"),
                })
            })
            .collect()
    }
}
