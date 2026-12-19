/// Permissive licenses: MIT, Apache-2.0, the Unlicense and licenses like them
///
/// Copyleft licenses (GPL, LGPL, AGPL, EPL, ...) are left out on purpose
///
/// MPL-2.0 is the one exception: its copyleft covers only the MPL files themselves,
/// and diana does not alter any of them (zgui needs them, through stylo)
///
/// Changing an MPL file would mean sharing that change under the MPL
pub const ALLOWED_LICENSES: &[&str] = &[
    "0BSD",
    "Apache-2.0",
    "BSD-2-Clause",
    "BSD-3-Clause",
    "BSL-1.0",
    "CC0-1.0",
    "ISC",
    "MIT",
    "MIT-0",
    "MPL-2.0",
    "Unicode-3.0",
    "Unicode-DFS-2016",
    "Unlicense",
    "Zlib",
];

/// `WITH` exceptions that only add permissions
pub const ALLOWED_EXCEPTIONS: &[&str] = &["LLVM-exception"];
