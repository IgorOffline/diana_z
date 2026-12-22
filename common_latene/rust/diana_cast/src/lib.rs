//! The casts of Diana, such as as_i32 of 2d9_f64

use std::any::type_name;
use std::fmt::Display;

use num_traits::NumCast;

/// The value as another type of number; what is after the decimal point is dropped
/// when that is a whole one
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

#[cfg(test)]
mod tests {
    use super::cast;

    #[test]
    fn what_fits_is_kept() {
        assert_eq!(cast::<i64>(3u32), 3);
        assert_eq!(cast::<i8>(-128i128), -128);
        assert_eq!(cast::<u128>(u128::MAX), u128::MAX);
        assert_eq!(cast::<f32>(0.5f64), 0.5);
        assert_eq!(cast::<f64>(0.5f32), 0.5);
        assert_eq!(cast::<f32>(3u32), 3.0);
    }

    #[test]
    fn a_whole_number_type_drops_what_is_after_the_point() {
        assert_eq!(cast::<u32>(2.9f32), 2);
        assert_eq!(cast::<i32>(-2.9f64), -2);
        assert_eq!(cast::<u32>(-0.9f64), 0);
    }

    #[test]
    #[should_panic(expected = "-1 does not fit in u32")]
    fn a_negative_number_does_not_fit_in_an_unsigned_type() {
        cast::<u32>(-1i32);
    }

    #[test]
    #[should_panic(expected = "2147483648 does not fit in i32")]
    fn a_decimal_number_can_be_too_large() {
        cast::<i32>(2_147_483_648.0f64);
    }

    #[test]
    #[should_panic(expected = "does not fit in i128")]
    fn a_decimal_number_can_be_too_large_for_every_type() {
        cast::<i128>(1e300f64);
    }

    #[test]
    #[should_panic(expected = "does not fit in f32")]
    fn an_f64_can_be_too_large_for_an_f32() {
        cast::<f32>(1e300f64);
    }
}
