use std::cmp::Ordering;

use crate::amount::Amount;
use crate::number::does_not_fit;
use crate::{Number, NumberType};

/// One step of a calculation such as math_add 1_i32 2_i32 3_i32: what the answer so far and the
/// next number give; None when that is too large for any type
type Step = fn(&dyn Number, &dyn Number) -> Option<Amount>;

pub fn add(first: &dyn Number, others: &[&dyn Number]) -> Box<dyn Number> {
    one_by_one("math_add", first, others, add_step)
}

fn add_step(left: &dyn Number, right: &dyn Number) -> Option<Amount> {
    left.amount().plus(right.amount())
}

pub fn sub(first: &dyn Number, others: &[&dyn Number]) -> Box<dyn Number> {
    one_by_one("math_sub", first, others, sub_step)
}

fn sub_step(left: &dyn Number, right: &dyn Number) -> Option<Amount> {
    left.amount().minus(right.amount())
}

pub fn mul(first: &dyn Number, others: &[&dyn Number]) -> Box<dyn Number> {
    one_by_one("math_mul", first, others, mul_step)
}

fn mul_step(left: &dyn Number, right: &dyn Number) -> Option<Amount> {
    left.amount().times(right.amount())
}

pub fn div(first: &dyn Number, others: &[&dyn Number]) -> Box<dyn Number> {
    one_by_one("math_div", first, others, div_step)
}

fn div_step(left: &dyn Number, right: &dyn Number) -> Option<Amount> {
    if right.amount().is_zero() {
        panic!("{left} math_div 0 has no answer");
    }
    Some(left.amount().over(right.amount()))
}

pub fn modulo(first: &dyn Number, others: &[&dyn Number]) -> Box<dyn Number> {
    one_by_one("math_mod", first, others, modulo_step)
}

fn modulo_step(left: &dyn Number, right: &dyn Number) -> Option<Amount> {
    if right.amount().is_zero() {
        panic!("{left} math_mod 0 has no answer");
    }
    Some(left.amount().left_over(right.amount()))
}

pub fn min(first: &dyn Number, others: &[&dyn Number]) -> Box<dyn Number> {
    one_by_one("math_min", first, others, min_step)
}

fn min_step(left: &dyn Number, right: &dyn Number) -> Option<Amount> {
    if compare(right, left) == Ordering::Less {
        Some(right.amount())
    } else {
        Some(left.amount())
    }
}

pub fn max(first: &dyn Number, others: &[&dyn Number]) -> Box<dyn Number> {
    one_by_one("math_max", first, others, max_step)
}

fn max_step(left: &dyn Number, right: &dyn Number) -> Option<Amount> {
    if compare(right, left) == Ordering::Greater {
        Some(right.amount())
    } else {
        Some(left.amount())
    }
}

pub fn hypot(first: &dyn Number, others: &[&dyn Number]) -> Box<dyn Number> {
    one_by_one("math_hypot", first, others, hypot_step)
}

fn hypot_step(left: &dyn Number, right: &dyn Number) -> Option<Amount> {
    let side = left.amount().decimal();
    let down = right.amount().decimal();
    Some(Amount::Decimal(side.hypot(down)))
}

pub fn abs(value: &dyn Number) -> Box<dyn Number> {
    one_value("math_abs", value, value.amount().abs())
}

pub fn floor(value: &dyn Number) -> Box<dyn Number> {
    let answer = value.amount().decimal().floor();
    one_value("math_floor", value, Amount::Decimal(answer))
}

pub fn ceil(value: &dyn Number) -> Box<dyn Number> {
    let answer = value.amount().decimal().ceil();
    one_value("math_ceil", value, Amount::Decimal(answer))
}

/// A half goes away from zero: 2d5 becomes 3, and -2d5 becomes -3
pub fn round(value: &dyn Number) -> Box<dyn Number> {
    let answer = value.amount().decimal().round();
    one_value("math_round", value, Amount::Decimal(answer))
}

pub fn sin(value: &dyn Number) -> Box<dyn Number> {
    let answer = value.amount().decimal().sin();
    one_value("math_sin", value, Amount::Decimal(answer))
}

pub fn cos(value: &dyn Number) -> Box<dyn Number> {
    let answer = value.amount().decimal().cos();
    one_value("math_cos", value, Amount::Decimal(answer))
}

/// The nearest number from low to high, both included
pub fn clamp(value: &dyn Number, low: &dyn Number, high: &dyn Number) -> Box<dyn Number> {
    if compare(low, high) == Ordering::Greater {
        panic!("math_clamp needs its low end first, got {low} and {high}");
    }
    let at_least_low = max(value, &[low]);
    min(&*at_least_low, &[high])
}

/// Goes around from low up to high, like the degrees of a circle from 0 to 360:
/// high itself is low again
pub fn wrap(value: &dyn Number, low: &dyn Number, high: &dyn Number) -> Box<dyn Number> {
    if compare(low, high) != Ordering::Less {
        panic!("math_wrap needs its low end first, got {low} and {high}");
    }
    check_one_type(value, low);
    let around = value.amount().around(low.amount(), high.amount());
    let turned = match create(value.number_type(), around) {
        Some(turned) => turned,
        None => does_not_fit(
            &format!("{value} math_wrap {low} {high}"),
            value.number_type(),
        ),
    };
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
    if left.number_type() != right.number_type() {
        panic!("{left} and {right} are not of one type");
    }
}

fn one_by_one(
    name: &str,
    first: &dyn Number,
    others: &[&dyn Number],
    step: Step,
) -> Box<dyn Number> {
    let number_type = first.number_type();
    let mut left = copy(first);
    for &right in others {
        check_one_type(&*left, right);
        left = match create(number_type, step(&*left, right)) {
            Some(answer) => answer,
            None => does_not_fit(&format!("{left} {name} {right}"), number_type),
        };
    }
    left
}

/// The answer of a calculation with one value, as a number of the same type
fn one_value(name: &str, value: &dyn Number, answer: Amount) -> Box<dyn Number> {
    match value.number_type().create(answer) {
        Some(answer) => answer,
        None => does_not_fit(&format!("{name} {value}"), value.number_type()),
    }
}

fn copy(number: &dyn Number) -> Box<dyn Number> {
    match number.number_type().create(number.amount()) {
        Some(copy) => copy,
        None => does_not_fit(&number.to_string(), number.number_type()),
    }
}

/// None when there is no answer, or when it does not fit in the type
fn create(number_type: NumberType, answer: Option<Amount>) -> Option<Box<dyn Number>> {
    number_type.create(answer?)
}
