//! The calculations of Diana: math_add, less, as_i32 and so on;
//! each takes the first value, and then the others
//!
//! One that has no right answer in its type stops the program,
//! instead of carrying on with a wrong number

mod cast;
mod condition;
mod number;
mod operation;

pub use cast::cast;
pub use condition::{and, eq, greater, greater_eq, less, less_eq, not_eq, or};
pub use number::{Decimal, Number};
pub use operation::{
    abs, add, ceil, clamp, cos, div, floor, hypot, max, min, modulo, mul, round, sin, sub, wrap,
};
