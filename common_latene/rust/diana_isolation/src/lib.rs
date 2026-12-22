//! The outside libraries that are let off one of the rules in tests/isolation.rs, and why

/// Libraries any crate may use, so they are declared in the root Cargo.toml
pub const SHARED: &[(&str, &str)] = &[(
    "log",
    "it is only an interface itself, which diana_env_logger installs a logger for",
)];

/// Libraries whose adapter implements no *_spi
pub const WITHOUT_INTERFACE: &[(&str, &str)] = &[
    ("env_logger", "the interface it implements is log"),
    (
        "num-traits",
        "it is arithmetic, with nothing to swap it for",
    ),
    (
        "spdx",
        "only the license check uses it, not diana's programs",
    ),
];

pub fn is_listed(library: &str, list: &[(&str, &str)]) -> bool {
    list.iter().any(|(name, _)| *name == library)
}
