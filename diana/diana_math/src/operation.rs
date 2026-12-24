//! The math_* operations of Diana; the messages use their Diana names

use std::any::type_name;
use std::fmt::Display;

use crate::{Decimal, Number};

pub fn add<T: Number>(first: T, others: &[T]) -> T {
    one_by_one("math_add", first, others, T::plus)
}

pub fn sub<T: Number>(first: T, others: &[T]) -> T {
    one_by_one("math_sub", first, others, T::minus)
}

pub fn mul<T: Number>(first: T, others: &[T]) -> T {
    one_by_one("math_mul", first, others, T::times)
}

pub fn div<T: Number>(first: T, others: &[T]) -> T {
    one_by_one("math_div", first, others, |left, right| {
        assert!(!right.is_zero(), "{left} math_div 0 has no answer");
        left.over(right)
    })
}

/// math_mod, as mod is a Rust keyword
pub fn modulo<T: Number>(first: T, others: &[T]) -> T {
    one_by_one("math_mod", first, others, |left, right| {
        assert!(!right.is_zero(), "{left} math_mod 0 has no answer");
        left.left_over(right)
    })
}

pub fn min<T: Number>(first: T, others: &[T]) -> T {
    one_by_one("math_min", first, others, |left, right| {
        Some(if right < left { right } else { left })
    })
}

pub fn max<T: Number>(first: T, others: &[T]) -> T {
    one_by_one("math_max", first, others, |left, right| {
        Some(if right > left { right } else { left })
    })
}

/// How long a line is that goes this far to the side, and this far down
pub fn hypot<T: Decimal>(first: T, others: &[T]) -> T {
    one_by_one("math_hypot", first, others, |left, right| {
        T::fitting(left.into().hypot(right.into()))
    })
}

pub fn abs<T: Number>(value: T) -> T {
    fitting(value.size(), || format!("math_abs {value}"))
}

pub fn floor<T: Decimal>(value: T) -> T {
    decimal("math_floor", value, f64::floor)
}

pub fn ceil<T: Decimal>(value: T) -> T {
    decimal("math_ceil", value, f64::ceil)
}

/// A half goes away from zero: 2d5 becomes 3, and -2d5 becomes -3
pub fn round<T: Decimal>(value: T) -> T {
    decimal("math_round", value, f64::round)
}

pub fn sin<T: Decimal>(value: T) -> T {
    decimal("math_sin", value, f64::sin)
}

pub fn cos<T: Decimal>(value: T) -> T {
    decimal("math_cos", value, f64::cos)
}

/// The nearest number from low to high, both included
pub fn clamp<T: Number>(value: T, low: T, high: T) -> T {
    assert!(
        low <= high,
        "math_clamp needs its low end first, got {low} and {high}"
    );
    min(max(value, &[low]), &[high])
}

/// Goes around from low up to high, like the degrees of a circle from 0 to 360:
/// high itself is low again
pub fn wrap<T: Number>(value: T, low: T, high: T) -> T {
    assert!(
        low < high,
        "math_wrap needs its low end first, got {low} and {high}"
    );
    fitting(value.around(low, high), || {
        format!("{value} math_wrap {low} {high}")
    })
}

fn one_by_one<T: Number>(
    name: &str,
    first: T,
    others: &[T],
    step: impl Fn(T, T) -> Option<T>,
) -> T {
    others.iter().fold(first, |left, &right| {
        fitting(step(left, right), || format!("{left} {name} {right}"))
    })
}

fn decimal<T: Decimal>(name: &str, value: T, step: impl Fn(f64) -> f64) -> T {
    fitting(T::fitting(step(value.into())), || format!("{name} {value}"))
}

fn fitting<T, D: Display>(answer: Option<T>, calculation: impl Fn() -> D) -> T {
    answer.unwrap_or_else(|| panic!("{} does not fit in {}", calculation(), type_name::<T>()))
}
