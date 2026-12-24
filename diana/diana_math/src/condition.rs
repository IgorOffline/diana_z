//! The questions of Diana: less 1_i32 2_i32 asks if 1 is less than 2;
//! `and` and `or` can take more than two values

use std::cmp::Ordering;

use crate::Number;
use crate::operation::compare;

pub fn equal(first: &dyn Number, second: &dyn Number) -> bool {
    compare(first, second) == Ordering::Equal
}

pub fn not_equal(first: &dyn Number, second: &dyn Number) -> bool {
    compare(first, second) != Ordering::Equal
}

pub fn less(first: &dyn Number, second: &dyn Number) -> bool {
    compare(first, second) == Ordering::Less
}

pub fn less_or_equal(first: &dyn Number, second: &dyn Number) -> bool {
    compare(first, second) != Ordering::Greater
}

pub fn greater(first: &dyn Number, second: &dyn Number) -> bool {
    compare(first, second) == Ordering::Greater
}

pub fn greater_or_equal(first: &dyn Number, second: &dyn Number) -> bool {
    compare(first, second) != Ordering::Less
}

pub fn equal_bool(first: bool, second: bool) -> bool {
    first == second
}

pub fn not_equal_bool(first: bool, second: bool) -> bool {
    first != second
}

pub fn not(value: bool) -> bool {
    !value
}

pub fn and(first: bool, others: &[bool]) -> bool {
    first && !others.contains(&false)
}

pub fn or(first: bool, others: &[bool]) -> bool {
    first || others.contains(&true)
}
