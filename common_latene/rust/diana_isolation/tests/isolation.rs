//! Each outside library may be used by exactly one diana adapter crate,
//! which sits in the same folder as the interface (*_spi) it implements;
//! the exceptions are in src/lib.rs

use diana_dependency_spi::{DependencyReader, Member, Workspace};
use diana_isolation::{SHARED, WITHOUT_INTERFACE, is_listed};
use diana_json::{JsonDependencyReader, cargo_metadata};

const ROOT_MANIFEST: &str = include_str!("../../../../Cargo.toml");

fn workspace() -> Workspace {
    cargo_metadata()
        .and_then(|metadata| JsonDependencyReader.read(&metadata))
        .unwrap_or_else(|error| panic!("{error}"))
}

#[test]
fn the_check_can_see_the_workspace() {
    let workspace = workspace();
    assert!(
        workspace
            .members
            .iter()
            .any(|member| member.name == "diana_isolation"),
        "diana_isolation is not a member of the workspace it checks"
    );
    assert!(
        workspace.library_users().contains_key("serde_json"),
        "the library that reads the workspace is not among those it uses"
    );
}

#[test]
fn workspace_dependencies_are_only_diana_crates() {
    assert!(
        !ROOT_MANIFEST.contains("[workspace.dependencies."),
        "write [workspace.dependencies] as one list, so this check can read it"
    );
    let (_, list) = ROOT_MANIFEST
        .split_once("[workspace.dependencies]")
        .expect("the root Cargo.toml has no [workspace.dependencies]");
    for line in list.lines().take_while(|line| !line.starts_with('[')) {
        let Some((name, value)) = line.split_once('=') else {
            continue;
        };
        assert!(
            value.contains("path =") || is_listed(name.trim(), SHARED),
            "[workspace.dependencies] {name}is not a path dependency: declare outside libraries in their adapter only"
        );
    }
}

#[test]
fn every_outside_library_has_exactly_one_adapter() {
    let workspace = workspace();
    for (library, users) in workspace.library_users() {
        if is_listed(library, SHARED) {
            continue;
        }
        let names: Vec<&str> = users.iter().map(|user| user.name.as_str()).collect();
        assert_eq!(
            names.len(),
            1,
            "{library} is used by {names:?}, it may only be used by one adapter"
        );

        let adapter: &Member = users[0];
        assert!(
            !adapter.is_interface(),
            "{library} is used by the interface {}, interfaces may not use outside libraries",
            adapter.name
        );
    }
}

#[test]
fn every_adapter_implements_an_interface_next_to_it() {
    let workspace = workspace();
    for (library, users) in workspace.library_users() {
        if is_listed(library, SHARED) || is_listed(library, WITHOUT_INTERFACE) {
            continue;
        }
        for adapter in users {
            let concern = adapter.directory.parent();
            let has_interface = workspace.members.iter().any(|member| {
                member.is_interface()
                    && member.directory.parent() == concern
                    && adapter.members.contains(&member.name)
            });
            assert!(
                has_interface,
                "{} uses {library} but depends on no *_spi in its own folder",
                adapter.name
            );
        }
    }
}

#[test]
fn every_exception_is_still_in_use() {
    let workspace = workspace();
    let users = workspace.library_users();
    for (library, _) in SHARED.iter().chain(WITHOUT_INTERFACE) {
        assert!(
            users.contains_key(library),
            "no crate uses {library} any more, take it off the list"
        );
    }
}
