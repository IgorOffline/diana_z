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

/// math_mod, as mod is a word of Rust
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

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn the_others_follow_one_by_one() {
        assert_eq!(add(0, &[1, 2, 3]), 6);
        assert_eq!(sub(2u32, &[1, 1]), 0);
        assert_eq!(mul(1.5f32, &[2.0]), 3.0);
        assert_eq!(div(1_000u32, &[10, 4]), 25);
        assert_eq!(div(-17, &[5]), -3);
        assert_eq!(modulo(7.5f64, &[2.0]), 1.5);
        assert_eq!(modulo(-17, &[5]), -2);
        assert_eq!(min(7, &[3, 9]), 3);
        assert_eq!(max(-2i64, &[-7]), -2);
        assert_eq!(hypot(3.0f64, &[4.0]), 5.0);
        assert_eq!(add(u128::MAX - 1, &[1]), u128::MAX);
        assert_eq!(add(5, &[]), 5);
    }

    #[test]
    fn one_value() {
        assert_eq!(abs(-5), 5);
        assert_eq!(abs(5u8), 5);
        assert_eq!(abs(-0.25f64), 0.25);
        assert_eq!(floor(-2.1f32), -3.0);
        assert_eq!(ceil(2.1f32), 3.0);
        assert_eq!(round(-2.5f64), -3.0);
        assert_eq!(sin(0.0f64), 0.0);
        assert_eq!(cos(0.0f32), 1.0);
    }

    #[test]
    fn clamp_keeps_a_value_in_a_range() {
        assert_eq!(clamp(15, 0, 10), 10);
        assert_eq!(clamp(-1, 0, 10), 0);
        assert_eq!(clamp(0.5f32, 0.0, 1.0), 0.5);
        assert_eq!(clamp(3, 7, 7), 7);
    }

    #[test]
    fn wrap_goes_around() {
        assert_eq!(wrap(12, 0, 10), 2);
        assert_eq!(wrap(-1, 0, 10), 9);
        assert_eq!(wrap(-10, 0, 10), 0);
        assert_eq!(wrap(10u8, 3, 10), 3);
        assert_eq!(wrap(1u8, 3, 10), 8);
        assert_eq!(wrap(370.0f64, 0.0, 360.0), 10.0);
        assert_eq!(wrap(360.0f32, 0.0, 360.0), 0.0);
        assert_eq!(wrap(-1e-20f64, 0.0, 360.0), 0.0);
    }

    /// Every i8 and every range of them, against the same in numbers with room to spare
    #[test]
    fn wrap_is_right_in_every_range() {
        for low in i8::MIN..i8::MAX {
            for high in low + 1..=i8::MAX {
                for value in [i8::MIN, -100, -1, 0, 1, 77, i8::MAX, low, high] {
                    let (v, l, h) = (i32::from(value), i32::from(low), i32::from(high));
                    let expected = (v - l).rem_euclid(h - l) + l;
                    assert_eq!(i32::from(wrap(value, low, high)), expected);
                }
            }
        }
    }

    #[test]
    fn the_lowest_number_and_minus_one_leave_nothing() {
        assert_eq!(modulo(i32::MIN, &[-1]), 0);
    }

    #[test]
    #[should_panic(expected = "0 math_sub 1 does not fit in u32")]
    fn an_unsigned_type_has_nothing_below_zero() {
        sub(0u32, &[1]);
    }

    #[test]
    #[should_panic(expected = "math_abs -128 does not fit in i8")]
    fn the_lowest_number_has_no_positive_one() {
        abs(i8::MIN);
    }

    #[test]
    #[should_panic(expected = "math_mul 10 does not fit in f32")]
    fn a_decimal_number_does_not_become_infinity() {
        mul(f32::MAX, &[10.0]);
    }

    #[test]
    #[should_panic(expected = "7 math_div 0 has no answer")]
    fn nothing_is_divided_by_zero() {
        div(7, &[0]);
    }

    #[test]
    #[should_panic(expected = "1.5 math_mod 0 has no answer")]
    fn decimal_numbers_are_not_divided_by_zero_either() {
        modulo(1.5f64, &[0.0]);
    }

    #[test]
    #[should_panic(expected = "math_clamp needs its low end first, got 5 and 2")]
    fn a_range_starts_with_its_low_end() {
        clamp(3, 5, 2);
    }

    #[test]
    #[should_panic(expected = "math_wrap needs its low end first, got 1 and 1")]
    fn there_is_no_way_around_nothing() {
        wrap(3, 1, 1);
    }
}
