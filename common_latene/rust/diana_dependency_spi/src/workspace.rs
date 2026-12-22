use std::collections::BTreeMap;

use crate::{Dependency, Member};

/// Diana's own crates, and every outside crate they need, directly or not
#[derive(Clone, PartialEq, Debug)]
pub struct Workspace {
    pub members: Vec<Member>,
    pub dependencies: Vec<Dependency>,
}

impl Workspace {
    /// Each outside library a member asks for itself, and the members that do
    pub fn library_users(&self) -> BTreeMap<&str, Vec<&Member>> {
        let mut users: BTreeMap<&str, Vec<&Member>> = BTreeMap::new();
        for member in &self.members {
            for library in &member.libraries {
                users.entry(library).or_default().push(member);
            }
        }
        users
    }
}
