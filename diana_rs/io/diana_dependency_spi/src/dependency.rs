#[derive(Clone, PartialEq, Debug)]
pub struct Dependency {
    pub name: String,
    pub version: String,
    /// The SPDX expression, or None when the crate only points to a license file
    pub license: Option<String>,
}
