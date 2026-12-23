//! The calculations of Diana: math_add, less, as_i32, ara_get, str_add and so on;
//! each takes the first value, and then the others
//!
//! One that has no right answer in its type stops the program,
//! instead of carrying on with a wrong number;
//! an assert does the same when a val is not what it should be

mod ara;
mod assert;
mod cast;
mod condition;
mod number;
mod operation;
mod text;

pub use ara::{ara_get, ara_get_so, ara_len};
pub use assert::{Written, assert_is, expect_fail};
pub use cast::cast;
pub use condition::{and, eq, greater, greater_eq, less, less_eq, not_eq, or};
pub use number::{Decimal, Number};
pub use operation::{
    abs, add, ceil, clamp, cos, div, floor, hypot, max, min, modulo, mul, round, sin, sub, wrap,
};
pub use text::{str_add, str_len};
