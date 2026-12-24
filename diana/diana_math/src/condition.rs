//! The questions of Diana: the first value is compared with each of the others,
//! so less 1_i32 2_i32 3_i32 asks if 1 is less than 2 and less than 3

use std::cmp::Ordering;

use crate::Number;
use crate::operation::compare;

pub fn eq(first: &dyn Number, others: &[&dyn Number]) -> bool {
    others
        .iter()
        .all(|other| compare(first, *other) == Ordering::Equal)
}

pub fn not_eq(first: &dyn Number, others: &[&dyn Number]) -> bool {
    others
        .iter()
        .all(|other| compare(first, *other) != Ordering::Equal)
}

pub fn less(first: &dyn Number, others: &[&dyn Number]) -> bool {
    others
        .iter()
        .all(|other| compare(first, *other) == Ordering::Less)
}

pub fn less_eq(first: &dyn Number, others: &[&dyn Number]) -> bool {
    others
        .iter()
        .all(|other| compare(first, *other) != Ordering::Greater)
}

pub fn greater(first: &dyn Number, others: &[&dyn Number]) -> bool {
    others
        .iter()
        .all(|other| compare(first, *other) == Ordering::Greater)
}

pub fn greater_eq(first: &dyn Number, others: &[&dyn Number]) -> bool {
    others
        .iter()
        .all(|other| compare(first, *other) != Ordering::Less)
}

pub fn eq_bool(first: bool, others: &[bool]) -> bool {
    others.iter().all(|other| first == *other)
}

pub fn not_eq_bool(first: bool, others: &[bool]) -> bool {
    others.iter().all(|other| first != *other)
}

pub fn and(first: bool, others: &[bool]) -> bool {
    first && others.iter().all(|other| *other)
}

pub fn or(first: bool, others: &[bool]) -> bool {
    first || others.contains(&true)
}
