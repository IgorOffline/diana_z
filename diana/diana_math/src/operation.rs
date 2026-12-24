use std::cmp::Ordering;

use crate::Number;
use crate::amount::Amount;
use crate::number::does_not_fit;

pub fn add(first: &dyn Number, others: &[&dyn Number]) -> Box<dyn Number> {
    one_by_one("math_add", first, others, |left, right| {
        left.amount().plus(right.amount())
    })
}

pub fn sub(first: &dyn Number, others: &[&dyn Number]) -> Box<dyn Number> {
    one_by_one("math_sub", first, others, |left, right| {
        left.amount().minus(right.amount())
    })
}

pub fn mul(first: &dyn Number, others: &[&dyn Number]) -> Box<dyn Number> {
    one_by_one("math_mul", first, others, |left, right| {
        left.amount().times(right.amount())
    })
}

pub fn div(first: &dyn Number, others: &[&dyn Number]) -> Box<dyn Number> {
    one_by_one("math_div", first, others, |left, right| {
        assert!(!right.amount().is_zero(), "{left} math_div 0 has no answer");
        Some(left.amount().over(right.amount()))
    })
}

pub fn modulo(first: &dyn Number, others: &[&dyn Number]) -> Box<dyn Number> {
    one_by_one("math_mod", first, others, |left, right| {
        assert!(!right.amount().is_zero(), "{left} math_mod 0 has no answer");
        Some(left.amount().left_over(right.amount()))
    })
}

pub fn min(first: &dyn Number, others: &[&dyn Number]) -> Box<dyn Number> {
    one_by_one("math_min", first, others, |left, right| {
        let is_less = compare(right, left) == Ordering::Less;
        Some(if is_less { right } else { left }.amount())
    })
}

pub fn max(first: &dyn Number, others: &[&dyn Number]) -> Box<dyn Number> {
    one_by_one("math_max", first, others, |left, right| {
        let is_greater = compare(right, left) == Ordering::Greater;
        Some(if is_greater { right } else { left }.amount())
    })
}

pub fn hypot(first: &dyn Number, others: &[&dyn Number]) -> Box<dyn Number> {
    one_by_one("math_hypot", first, others, |left, right| {
        let (side, down) = (left.amount().decimal(), right.amount().decimal());
        Some(Amount::Decimal(side.hypot(down)))
    })
}

pub fn abs(value: &dyn Number) -> Box<dyn Number> {
    like(value, Some(value.amount().abs()), &|| {
        format!("math_abs {value}")
    })
}

pub fn floor(value: &dyn Number) -> Box<dyn Number> {
    decimal("math_floor", value, f64::floor)
}

pub fn ceil(value: &dyn Number) -> Box<dyn Number> {
    decimal("math_ceil", value, f64::ceil)
}

/// A half goes away from zero: 2d5 becomes 3, and -2d5 becomes -3
pub fn round(value: &dyn Number) -> Box<dyn Number> {
    decimal("math_round", value, f64::round)
}

pub fn sin(value: &dyn Number) -> Box<dyn Number> {
    decimal("math_sin", value, f64::sin)
}

pub fn cos(value: &dyn Number) -> Box<dyn Number> {
    decimal("math_cos", value, f64::cos)
}

/// The nearest number from low to high, both included
pub fn clamp(value: &dyn Number, low: &dyn Number, high: &dyn Number) -> Box<dyn Number> {
    assert!(
        compare(low, high) != Ordering::Greater,
        "math_clamp needs its low end first, got {low} and {high}"
    );
    min(&*max(value, &[low]), &[high])
}

/// Goes around from low up to high, like the degrees of a circle from 0 to 360:
/// high itself is low again
pub fn wrap(value: &dyn Number, low: &dyn Number, high: &dyn Number) -> Box<dyn Number> {
    assert!(
        compare(low, high) == Ordering::Less,
        "math_wrap needs its low end first, got {low} and {high}"
    );
    check_one_type(value, low);
    let around = value.amount().around(low.amount(), high.amount());
    let turned = like(value, around, &|| format!("{value} math_wrap {low} {high}"));
    // Rounding can land on high, which is where low starts again
    if compare(&*turned, high) == Ordering::Less {
        turned
    } else {
        copy(low)
    }
}

pub(crate) fn compare(left: &dyn Number, right: &dyn Number) -> Ordering {
    check_one_type(left, right);
    left.amount().compare(right.amount())
}

/// The translator only lets numbers of one type together
fn check_one_type(left: &dyn Number, right: &dyn Number) {
    assert_eq!(
        left.factory().type_name(),
        right.factory().type_name(),
        "{left} and {right} are not of one type"
    );
}

fn one_by_one(
    name: &str,
    first: &dyn Number,
    others: &[&dyn Number],
    step: fn(&dyn Number, &dyn Number) -> Option<Amount>,
) -> Box<dyn Number> {
    let mut left = copy(first);
    for &right in others {
        check_one_type(&*left, right);
        left = like(&*left, step(&*left, right), &|| {
            format!("{left} {name} {right}")
        });
    }
    left
}

fn decimal(name: &str, value: &dyn Number, step: fn(f64) -> f64) -> Box<dyn Number> {
    let answer = Amount::Decimal(step(value.amount().decimal()));
    like(value, Some(answer), &|| format!("{name} {value}"))
}

fn copy(number: &dyn Number) -> Box<dyn Number> {
    like(number, Some(number.amount()), &|| number.to_string())
}

/// The answer as a number of the same type as this one
fn like(
    number: &dyn Number,
    answer: Option<Amount>,
    calculation: &dyn Fn() -> String,
) -> Box<dyn Number> {
    let factory = number.factory();
    answer
        .and_then(|amount| factory.create(amount))
        .unwrap_or_else(|| does_not_fit(&calculation(), factory.type_name()))
}
