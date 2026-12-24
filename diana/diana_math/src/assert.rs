//! The assert and expect_fail of Diana, with which a program checks itself

use std::any::Any;
use std::panic::catch_unwind;

/// A value as Diana writes it, such as 1_250_i32, 0d5_f32, "Ana"_str or no_i32
pub trait Written {
    fn written(&self) -> String;
}

/// Writes the same three implementations for each type, as Rust has no shorter way without
/// generics: an array of values, a value that may be missing, and an array that may be missing
macro_rules! written {
    ($($single:ident)*) => {$(
        impl Written for Vec<$single> {
            fn written(&self) -> String {
                let mut values: Vec<String> = Vec::new();
                for value in self {
                    values.push(value.written());
                }
                values.join(" ")
            }
        }

        impl Written for Option<$single> {
            fn written(&self) -> String {
                match self {
                    Some(value) => value.written(),
                    None => concat!("no_", stringify!($single)).to_string(),
                }
            }
        }

        impl Written for Option<Vec<$single>> {
            fn written(&self) -> String {
                match self {
                    Some(values) => values.written(),
                    None => concat!("no_ara_", stringify!($single)).to_string(),
                }
            }
        }
    )*};
}

/// Writes the same implementation for each type of number
macro_rules! number {
    ($($number:ident)*) => {$(
        impl Written for $number {
            fn written(&self) -> String {
                format!("{}_{}", grouped(&self.to_string()), stringify!($number))
            }
        }
    )*};
}

number!(i8 i16 i32 i64 i128 isize u8 u16 u32 u64 u128 usize f32 f64);
written!(i8 i16 i32 i64 i128 isize u8 u16 u32 u64 u128 usize f32 f64 bool);

impl Written for bool {
    fn written(&self) -> String {
        format!("{self}_bool")
    }
}

impl Written for String {
    fn written(&self) -> String {
        if self.is_empty() {
            "empty_str".to_string()
        } else {
            format!("\"{self}\"_str")
        }
    }
}

/// -1234.5678 -> -1_234d567_8
fn grouped(number: &str) -> String {
    let size = number.trim_start_matches('-');
    let sign = if size == "0" || size == number {
        ""
    } else {
        "-"
    };
    let (whole, fraction) = match size.split_once('.') {
        Some(parts) => parts,
        None => (size, ""),
    };
    let mut text = sign.to_string();
    for (i, digit) in whole.chars().enumerate() {
        if i > 0 && (whole.len() - i).is_multiple_of(3) {
            text.push('_');
        }
        text.push(digit);
    }
    for (i, digit) in fraction.chars().enumerate() {
        if i == 0 {
            text.push('d');
        } else if i.is_multiple_of(3) {
            text.push('_');
        }
        text.push(digit);
    }
    text
}

/// Stops the program when the val is not what it should be;
/// two values of one type are the same exactly when they are written the same
pub fn assert_is(name: &str, value: &dyn Written, expected: &dyn Written) {
    let value = value.written();
    let expected = expected.written();
    if value != expected {
        panic!("{name} is {value}, expected {expected}");
    }
}

/// Runs what has to stop with exactly this message
///
/// # Panics
///
/// When it does not stop, or with another message
pub fn expect_fail(expected: &str, run: fn()) {
    let message = match catch_unwind(run) {
        Ok(()) => panic!("nothing failed, expected \"{expected}\""),
        Err(stopped) => message(&*stopped),
    };
    if message != expected {
        panic!("expected \"{expected}\", got \"{message}\"");
    }
}

/// What a panic said: a String when values were put into it, and a &str when it is always the same
fn message(stopped: &dyn Any) -> String {
    if let Some(message) = stopped.downcast_ref::<String>() {
        return message.clone();
    }
    if let Some(message) = stopped.downcast_ref::<&str>() {
        return message.to_string();
    }
    String::new()
}
