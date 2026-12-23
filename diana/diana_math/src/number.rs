//! What each type of number can do; None is an answer that does not fit in the type

use std::fmt::Display;

use num_traits::Zero;

pub trait Number: Copy + Display + PartialOrd + Zero {
    fn plus(self, other: Self) -> Option<Self>;
    fn minus(self, other: Self) -> Option<Self>;
    fn times(self, other: Self) -> Option<Self>;
    /// The other one is not zero
    fn over(self, other: Self) -> Option<Self>;
    /// What is left after dividing, by one that is not zero
    fn left_over(self, other: Self) -> Option<Self>;
    fn size(self) -> Option<Self>;
    /// Goes around from low up to high, without high itself; low is less than high
    fn around(self, low: Self, high: Self) -> Option<Self>;
}

/// f32 and f64, which are calculated as f64
pub trait Decimal: Number + Into<f64> + num_traits::NumCast {
    fn fitting(number: f64) -> Option<Self> {
        num_traits::cast(number).filter(|number: &Self| (*number).into().is_finite())
    }
}

macro_rules! whole {
    ($($number:ty)*) => {$(
        impl Number for $number {
            fn plus(self, other: Self) -> Option<Self> {
                self.checked_add(other)
            }

            fn minus(self, other: Self) -> Option<Self> {
                self.checked_sub(other)
            }

            fn times(self, other: Self) -> Option<Self> {
                self.checked_mul(other)
            }

            fn over(self, other: Self) -> Option<Self> {
                self.checked_div(other)
            }

            fn left_over(self, other: Self) -> Option<Self> {
                // The lowest number and -1 leave 0, which checked_rem finds too large
                Some(self.wrapping_rem(other))
            }

            fn size(self) -> Option<Self> {
                Self::try_from(self.abs_diff(0)).ok()
            }

            fn around(self, low: Self, high: Self) -> Option<Self> {
                // Distances have no sign, so they fit even from the lowest number to the highest
                let turn = high.abs_diff(low);
                let past = self.abs_diff(low) % turn;
                let from_low = if self >= low || past == 0 { past } else { turn - past };
                Some(low.wrapping_add(from_low as Self))
            }
        }
    )*};
}

macro_rules! decimal {
    ($($number:ty)*) => {$(
        impl Number for $number {
            fn plus(self, other: Self) -> Option<Self> {
                Self::fitting(f64::from(self) + f64::from(other))
            }

            fn minus(self, other: Self) -> Option<Self> {
                Self::fitting(f64::from(self) - f64::from(other))
            }

            fn times(self, other: Self) -> Option<Self> {
                Self::fitting(f64::from(self) * f64::from(other))
            }

            fn over(self, other: Self) -> Option<Self> {
                Self::fitting(f64::from(self) / f64::from(other))
            }

            fn left_over(self, other: Self) -> Option<Self> {
                Self::fitting(f64::from(self) % f64::from(other))
            }

            fn size(self) -> Option<Self> {
                Some(self.abs())
            }

            fn around(self, low: Self, high: Self) -> Option<Self> {
                let start = f64::from(low);
                let turn = f64::from(high) - start;
                let turned = Self::fitting((f64::from(self) - start).rem_euclid(turn) + start)?;
                // Rounding can land on high, which is where low starts again
                Some(if turned >= high { low } else { turned })
            }
        }

        impl Decimal for $number {}
    )*};
}

whole!(i8 i16 i32 i64 i128 isize u8 u16 u32 u64 u128 usize);
decimal!(f32 f64);
