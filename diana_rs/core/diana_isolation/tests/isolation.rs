//! Each outside library may be used by exactly one diana adapter crate,
//! which sits in the same folder as the interface (*_spi) it implements

use diana_isolation::{Manifest, Workspace};

fn workspace() -> Workspace {
    Workspace::of_this_crate().unwrap_or_else(|error| panic!("{error}"))
}

#[test]
fn the_check_can_see_the_workspace() {
    let workspace = workspace();
    assert!(workspace.members.len() > 1, "found no members");
    assert!(
        workspace
            .members
            .iter()
            .any(|member| member.name == "diana_isolation"),
        "diana_isolation is not a member of the workspace it checks"
    );
}

#[test]
fn workspace_dependencies_are_only_diana_crates() {
    for (name, path) in &workspace().internal {
        assert!(
            path.is_some(),
            "[workspace.dependencies] {name} is not a path dependency: declare outside libraries in their adapter only"
        );
    }
}

#[test]
fn every_outside_library_has_exactly_one_adapter() {
    let workspace = workspace();
    for (library, users) in workspace.outside_dependencies() {
        let names: Vec<&str> = users.iter().map(|user| user.name.as_str()).collect();
        assert_eq!(
            names.len(),
            1,
            "{library} is used by {names:?}, it may only be used by one adapter"
        );

        let adapter: &Manifest = users[0];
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
    for (library, users) in workspace.outside_dependencies() {
        for adapter in users {
            let concern = adapter.directory.parent();
            let has_interface = workspace.members.iter().any(|member| {
                member.is_interface()
                    && member.directory.parent() == concern
                    && adapter.dependencies.contains(&member.name)
            });
            assert!(
                has_interface,
                "{} uses {library} but depends on no *_spi in its own folder",
                adapter.name
            );
        }
    }
}
