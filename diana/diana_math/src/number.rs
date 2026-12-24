use std::fmt::Display;

use crate::amount::{Amount, Whole};

pub trait Number: Display {
    fn amount(&self) -> Amount;

    fn factory(&self) -> &'static dyn NumberFactory;
}

pub trait NumberFactory {
    fn type_name(&self) -> &'static str;

    /// None when it does not fit in the type;
    /// a whole number drops what is after the decimal point
    fn create(&self, amount: Amount) -> Option<Box<dyn Number>>;
}

pub fn number(number: &dyn Number) -> &dyn Number {
    number
}

pub(crate) fn does_not_fit(calculation: &str, type_name: &str) -> ! {
    panic!("{calculation} does not fit in {type_name}")
}

macro_rules! number_type {
    ($number:ident, $factory:ident, $to:ident) => {
        struct $factory;

        impl NumberFactory for $factory {
            fn type_name(&self) -> &'static str {
                stringify!($number)
            }

            fn create(&self, amount: Amount) -> Option<Box<dyn Number>> {
                match $factory::fitting(amount) {
                    Some(number) => Some(Box::new(number)),
                    None => None,
                }
            }
        }

        impl dyn Number + '_ {
            /// # Panics
            ///
            /// When it does not fit, such as 3_000_000_000_u32 in an i32,
            /// instead of carrying on with another number
            pub fn $to(&self) -> $number {
                $factory::fitting(self.amount())
                    .unwrap_or_else(|| does_not_fit(&self.to_string(), stringify!($number)))
            }
        }
    };
}

macro_rules! whole {
    ($($number:ident $factory:ident $to:ident;)*) => {$(
        number_type!($number, $factory, $to);

        impl $factory {
            fn fitting(amount: Amount) -> Option<$number> {
                let whole = amount.whole()?;
                match whole.below_zero() {
                    Some(below_zero) => $number::try_from(below_zero).ok(),
                    None => $number::try_from(whole.zero_or_more()?).ok(),
                }
            }
        }

        impl Number for $number {
            fn amount(&self) -> Amount {
                let is_negative = i128::try_from(*self).is_ok_and(|number| number < 0);
                Amount::Whole(Whole::new(is_negative, self.abs_diff(0) as u128))
            }

            fn factory(&self) -> &'static dyn NumberFactory {
                &$factory
            }
        }
    )*};
}

macro_rules! decimal {
    ($($number:ident $factory:ident $to:ident $from_amount:ident;)*) => {$(
        number_type!($number, $factory, $to);

        impl $factory {
            fn fitting(amount: Amount) -> Option<$number> {
                Some(amount.$from_amount()).filter(|number| number.is_finite())
            }
        }

        impl Number for $number {
            fn amount(&self) -> Amount {
                Amount::Decimal(f64::from(*self))
            }

            fn factory(&self) -> &'static dyn NumberFactory {
                &$factory
            }
        }
    )*};
}

whole! {
    i8 I8Factory to_i8;
    i16 I16Factory to_i16;
    i32 I32Factory to_i32;
    i64 I64Factory to_i64;
    i128 I128Factory to_i128;
    isize IsizeFactory to_isize;
    u8 U8Factory to_u8;
    u16 U16Factory to_u16;
    u32 U32Factory to_u32;
    u64 U64Factory to_u64;
    u128 U128Factory to_u128;
    usize UsizeFactory to_usize;
}
decimal! {
    f32 F32Factory to_f32 small_decimal;
    f64 F64Factory to_f64 decimal;
}
