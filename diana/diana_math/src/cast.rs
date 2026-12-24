//! The casts of Diana, such as as_i32 of 2d9_f64

use std::any::type_name;
use std::fmt::Display;

use num_traits::NumCast;

/// The value as another type of number;
/// when that type holds only whole numbers, what is after the decimal point is dropped
///
/// # Panics
///
/// When it does not fit, such as 3_000_000_000_u32 in an i32,
/// instead of carrying on with another number
pub fn cast<T: NumCast>(value: impl NumCast + Copy + Display) -> T {
    num_traits::cast(value)
        // num_traits lets an f64 that is too large for an f32 become infinity
        .filter(|number: &T| number.to_f64().is_some_and(f64::is_finite))
        .unwrap_or_else(|| panic!("{value} does not fit in {}", type_name::<T>()))
}
