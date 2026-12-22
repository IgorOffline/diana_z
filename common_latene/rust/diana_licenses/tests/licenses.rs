//! diana may only depend on permissively licensed crates

use diana_dependency_spi::{Dependency, DependencyReader};
use diana_json::{JsonDependencyReader, cargo_metadata};
use diana_licenses::is_allowed;

#[test]
fn every_dependency_has_an_allowed_license() {
    let dependencies: Vec<Dependency> = cargo_metadata()
        .and_then(|metadata| JsonDependencyReader.read(&metadata))
        .unwrap_or_else(|error| panic!("{error}"))
        .dependencies;
    assert!(!dependencies.is_empty(), "found no dependencies to check");

    let mut refused: Vec<String> = dependencies
        .iter()
        .filter_map(|dependency| {
            let problem: String = match &dependency.license {
                None => "no SPDX license, only a license file".to_string(),
                Some(license) => match is_allowed(license) {
                    Ok(true) => return None,
                    Ok(false) => license.clone(),
                    Err(error) => format!("unreadable license '{license}': {error}"),
                },
            };
            Some(format!(
                "{} {}: {problem}",
                dependency.name, dependency.version
            ))
        })
        .collect();
    refused.sort();
    refused.dedup();

    assert!(
        refused.is_empty(),
        "{} crates have a license diana does not allow:\n  {}",
        refused.len(),
        refused.join("\n  ")
    );
}

#[test]
fn permissive_licenses_are_allowed() {
    for license in [
        "MIT",
        "Apache-2.0",
        "Unlicense",
        "MIT OR Apache-2.0",
        "MIT/Apache-2.0",
        "Apache-2.0 / MIT",
        "(MIT OR Apache-2.0) AND Unicode-3.0",
        "Apache-2.0 WITH LLVM-exception OR Apache-2.0 OR MIT",
        "MIT OR Apache-2.0 OR LGPL-2.1-or-later",
        "MPL-2.0",
        "Apache-2.0 AND MPL-2.0",
    ] {
        assert_eq!(is_allowed(license), Ok(true), "{license}");
    }
}

#[test]
fn copyleft_licenses_are_refused() {
    for license in [
        "LGPL-2.1-or-later",
        "LGPL-3.0-only",
        "GPL-3.0-or-later",
        "AGPL-3.0-only",
        "EPL-2.0",
        "MIT AND LGPL-2.1",
        "MPL-2.0 AND GPL-3.0-only",
        "GPL-2.0 WITH Classpath-exception-2.0",
    ] {
        assert_eq!(is_allowed(license), Ok(false), "{license}");
    }
}

#[test]
fn unreadable_expressions_are_errors() {
    for license in [
        "",
        "MIT OR",
        "(MIT",
        "MIT)",
        "AND MIT",
        "MIT WITH Some-unknown-exception",
    ] {
        assert!(is_allowed(license).is_err(), "'{license}' should not parse");
    }
}
