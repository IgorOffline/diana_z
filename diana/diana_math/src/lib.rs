//! The calculations of Diana: math_add, less, as_i32, str_add and so on;
//! each takes the first value, and then the others
//!
//! One that has no right answer in its type stops the program,
//! instead of carrying on with a wrong number;
//! an assert does the same when a val is not what it should be

mod amount;
mod ara;
mod assert;
mod condition;
mod number;
mod operation;
mod text;

pub use amount::Amount;
pub use ara::{ara_len, ara_place};
pub use assert::{Written, assert_is, expect_fail};
pub use condition::{
    and, equal, equal_bool, greater, greater_or_equal, less, less_or_equal, not, not_equal,
    not_equal_bool, or,
};
pub use number::{Number, NumberType, number};
pub use operation::{
    abs, add, ceil, clamp, cos, div, floor, hypot, max, min, modulo, mul, round, sin, sub, wrap,
};
pub use text::{str_add, str_len};
