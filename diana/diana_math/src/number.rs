use std::fmt::Display;

use crate::amount::{Amount, Whole};

/// Any number of a Diana program, whatever its type is
///
/// # Panics
///
/// Each `to_...` stops the program when the number does not fit in that type,
/// such as 3_000_000_000_u32 in an i32, instead of carrying on with another number
pub trait Number: Display {
    fn amount(&self) -> Amount;

    fn number_type(&self) -> NumberType;

    fn to_i8(&self) -> i8 {
        self.whole_for(NumberType::I8).signed() as i8
    }

    fn to_i16(&self) -> i16 {
        self.whole_for(NumberType::I16).signed() as i16
    }

    fn to_i32(&self) -> i32 {
        self.whole_for(NumberType::I32).signed() as i32
    }

    fn to_i64(&self) -> i64 {
        self.whole_for(NumberType::I64).signed() as i64
    }

    fn to_i128(&self) -> i128 {
        self.whole_for(NumberType::I128).signed()
    }

    fn to_isize(&self) -> isize {
        self.whole_for(NumberType::Isize).signed() as isize
    }

    fn to_u8(&self) -> u8 {
        self.whole_for(NumberType::U8).unsigned() as u8
    }

    fn to_u16(&self) -> u16 {
        self.whole_for(NumberType::U16).unsigned() as u16
    }

    fn to_u32(&self) -> u32 {
        self.whole_for(NumberType::U32).unsigned() as u32
    }

    fn to_u64(&self) -> u64 {
        self.whole_for(NumberType::U64).unsigned() as u64
    }

    fn to_u128(&self) -> u128 {
        self.whole_for(NumberType::U128).unsigned()
    }

    fn to_usize(&self) -> usize {
        self.whole_for(NumberType::Usize).unsigned() as usize
    }

    fn to_f32(&self) -> f32 {
        let number = self.amount().small_decimal();
        if !number.is_finite() {
            does_not_fit(&self.to_string(), NumberType::F32);
        }
        number
    }

    fn to_f64(&self) -> f64 {
        let number = self.amount().decimal();
        if !number.is_finite() {
            does_not_fit(&self.to_string(), NumberType::F64);
        }
        number
    }

    /// The number without what is after its decimal point, which has to fit in the whole type
    fn whole_for(&self, number_type: NumberType) -> Whole {
        match number_type.whole(self.amount()) {
            Some(whole) => whole,
            None => does_not_fit(&self.to_string(), number_type),
        }
    }
}

/// The type of a number, and the factory of numbers of that type
#[derive(Clone, Copy, PartialEq, Eq)]
pub enum NumberType {
    I8,
    I16,
    I32,
    I64,
    I128,
    Isize,
    U8,
    U16,
    U32,
    U64,
    U128,
    Usize,
    F32,
    F64,
}

impl NumberType {
    pub fn name(self) -> &'static str {
        match self {
            NumberType::I8 => "i8",
            NumberType::I16 => "i16",
            NumberType::I32 => "i32",
            NumberType::I64 => "i64",
            NumberType::I128 => "i128",
            NumberType::Isize => "isize",
            NumberType::U8 => "u8",
            NumberType::U16 => "u16",
            NumberType::U32 => "u32",
            NumberType::U64 => "u64",
            NumberType::U128 => "u128",
            NumberType::Usize => "usize",
            NumberType::F32 => "f32",
            NumberType::F64 => "f64",
        }
    }

    /// None when it does not fit in the type;
    /// a whole number drops what is after the decimal point
    pub fn create(self, amount: Amount) -> Option<Box<dyn Number>> {
        match self {
            NumberType::I8 => Some(Box::new(self.whole(amount)?.signed() as i8)),
            NumberType::I16 => Some(Box::new(self.whole(amount)?.signed() as i16)),
            NumberType::I32 => Some(Box::new(self.whole(amount)?.signed() as i32)),
            NumberType::I64 => Some(Box::new(self.whole(amount)?.signed() as i64)),
            NumberType::I128 => Some(Box::new(self.whole(amount)?.signed())),
            NumberType::Isize => Some(Box::new(self.whole(amount)?.signed() as isize)),
            NumberType::U8 => Some(Box::new(self.whole(amount)?.unsigned() as u8)),
            NumberType::U16 => Some(Box::new(self.whole(amount)?.unsigned() as u16)),
            NumberType::U32 => Some(Box::new(self.whole(amount)?.unsigned() as u32)),
            NumberType::U64 => Some(Box::new(self.whole(amount)?.unsigned() as u64)),
            NumberType::U128 => Some(Box::new(self.whole(amount)?.unsigned())),
            NumberType::Usize => Some(Box::new(self.whole(amount)?.unsigned() as usize)),
            NumberType::F32 => {
                let number = amount.small_decimal();
                if number.is_finite() {
                    Some(Box::new(number))
                } else {
                    None
                }
            }
            NumberType::F64 => {
                let number = amount.decimal();
                if number.is_finite() {
                    Some(Box::new(number))
                } else {
                    None
                }
            }
        }
    }

    /// None when it does not fit in this whole type
    fn whole(self, amount: Amount) -> Option<Whole> {
        let whole = amount.whole()?;
        let fits = match self {
            NumberType::I8 => whole.fits_signed(i128::from(i8::MIN), i128::from(i8::MAX)),
            NumberType::I16 => whole.fits_signed(i128::from(i16::MIN), i128::from(i16::MAX)),
            NumberType::I32 => whole.fits_signed(i128::from(i32::MIN), i128::from(i32::MAX)),
            NumberType::I64 => whole.fits_signed(i128::from(i64::MIN), i128::from(i64::MAX)),
            NumberType::I128 => whole.fits_signed(i128::MIN, i128::MAX),
            NumberType::Isize => whole.fits_signed(isize::MIN as i128, isize::MAX as i128),
            NumberType::U8 => whole.fits_unsigned(u128::from(u8::MAX)),
            NumberType::U16 => whole.fits_unsigned(u128::from(u16::MAX)),
            NumberType::U32 => whole.fits_unsigned(u128::from(u32::MAX)),
            NumberType::U64 => whole.fits_unsigned(u128::from(u64::MAX)),
            NumberType::U128 => whole.fits_unsigned(u128::MAX),
            NumberType::Usize => whole.fits_unsigned(usize::MAX as u128),
            NumberType::F32 | NumberType::F64 => panic!("{} is not a whole type", self.name()),
        };
        if fits { Some(whole) } else { None }
    }
}

/// For `as_f32 count_u32`, where the number is not the answer of a calculation
pub fn number(number: &dyn Number) -> &dyn Number {
    number
}

pub(crate) fn does_not_fit(calculation: &str, number_type: NumberType) -> ! {
    panic!("{calculation} does not fit in {}", number_type.name())
}

impl Number for i8 {
    fn amount(&self) -> Amount {
        Amount::Whole(Whole::from_signed(i128::from(*self)))
    }

    fn number_type(&self) -> NumberType {
        NumberType::I8
    }
}

impl Number for i16 {
    fn amount(&self) -> Amount {
        Amount::Whole(Whole::from_signed(i128::from(*self)))
    }

    fn number_type(&self) -> NumberType {
        NumberType::I16
    }
}

impl Number for i32 {
    fn amount(&self) -> Amount {
        Amount::Whole(Whole::from_signed(i128::from(*self)))
    }

    fn number_type(&self) -> NumberType {
        NumberType::I32
    }
}

impl Number for i64 {
    fn amount(&self) -> Amount {
        Amount::Whole(Whole::from_signed(i128::from(*self)))
    }

    fn number_type(&self) -> NumberType {
        NumberType::I64
    }
}

impl Number for i128 {
    fn amount(&self) -> Amount {
        Amount::Whole(Whole::from_signed(*self))
    }

    fn number_type(&self) -> NumberType {
        NumberType::I128
    }
}

impl Number for isize {
    fn amount(&self) -> Amount {
        Amount::Whole(Whole::from_signed(*self as i128))
    }

    fn number_type(&self) -> NumberType {
        NumberType::Isize
    }
}

impl Number for u8 {
    fn amount(&self) -> Amount {
        Amount::Whole(Whole::from_unsigned(u128::from(*self)))
    }

    fn number_type(&self) -> NumberType {
        NumberType::U8
    }
}

impl Number for u16 {
    fn amount(&self) -> Amount {
        Amount::Whole(Whole::from_unsigned(u128::from(*self)))
    }

    fn number_type(&self) -> NumberType {
        NumberType::U16
    }
}

impl Number for u32 {
    fn amount(&self) -> Amount {
        Amount::Whole(Whole::from_unsigned(u128::from(*self)))
    }

    fn number_type(&self) -> NumberType {
        NumberType::U32
    }
}

impl Number for u64 {
    fn amount(&self) -> Amount {
        Amount::Whole(Whole::from_unsigned(u128::from(*self)))
    }

    fn number_type(&self) -> NumberType {
        NumberType::U64
    }
}

impl Number for u128 {
    fn amount(&self) -> Amount {
        Amount::Whole(Whole::from_unsigned(*self))
    }

    fn number_type(&self) -> NumberType {
        NumberType::U128
    }
}

impl Number for usize {
    fn amount(&self) -> Amount {
        Amount::Whole(Whole::from_unsigned(*self as u128))
    }

    fn number_type(&self) -> NumberType {
        NumberType::Usize
    }
}

impl Number for f32 {
    fn amount(&self) -> Amount {
        Amount::Decimal(f64::from(*self))
    }

    fn number_type(&self) -> NumberType {
        NumberType::F32
    }
}

impl Number for f64 {
    fn amount(&self) -> Amount {
        Amount::Decimal(*self)
    }

    fn number_type(&self) -> NumberType {
        NumberType::F64
    }
}
