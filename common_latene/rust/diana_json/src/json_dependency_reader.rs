use std::collections::BTreeSet;
use std::path::Path;

use diana_dependency_spi::{Dependency, DependencyReader, Member, Workspace};
use serde_json::Value;

pub struct JsonDependencyReader;

impl DependencyReader for JsonDependencyReader {
    fn read(&self, cargo_metadata: &str) -> Result<Workspace, String> {
        let metadata: Value =
            serde_json::from_str(cargo_metadata).map_err(|error| error.to_string())?;
        let packages: &Vec<Value> = metadata["packages"]
            .as_array()
            .ok_or("cargo metadata has no packages")?;

        let (outside, own): (Vec<&Value>, Vec<&Value>) =
            packages.iter().partition(|package| is_outside(package));
        Ok(Workspace {
            members: own.into_iter().map(member).collect::<Result<_, _>>()?,
            dependencies: outside
                .into_iter()
                .map(dependency)
                .collect::<Result<_, _>>()?,
        })
    }
}

/// Diana's own crates have no source: they are not from a registry or a git repository
fn is_outside(package: &Value) -> bool {
    package["source"].is_string()
}

fn dependency(package: &Value) -> Result<Dependency, String> {
    Ok(Dependency {
        name: text(package, "name")?,
        version: text(package, "version")?,
        license: text(package, "license").ok(),
    })
}

fn member(package: &Value) -> Result<Member, String> {
    let manifest: String = text(package, "manifest_path")?;
    let (libraries, members): (Vec<&Value>, Vec<&Value>) = package["dependencies"]
        .as_array()
        .ok_or("a package has no dependencies")?
        .iter()
        .partition(|dependency| is_outside(dependency));
    let names = |dependencies: Vec<&Value>| -> Result<BTreeSet<String>, String> {
        dependencies
            .into_iter()
            .map(|dependency| text(dependency, "name"))
            .collect()
    };
    Ok(Member {
        name: text(package, "name")?,
        directory: Path::new(&manifest)
            .parent()
            .ok_or_else(|| format!("{manifest} is in no folder"))?
            .to_path_buf(),
        members: names(members)?,
        libraries: names(libraries)?,
    })
}

fn text(package: &Value, key: &str) -> Result<String, String> {
    package[key]
        .as_str()
        .map(str::to_string)
        .ok_or_else(|| format!("a package has no {key}"))
}
