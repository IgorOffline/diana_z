//! The assert and expect_fail of Diana, with which a program checks itself

use std::any::type_name;
use std::panic::catch_unwind;

/// A value as Diana writes it, such as 1_250_i32, 0d5_f32, "Ana"_str or no_i32
pub trait Written {
    /// i32, or ara_i32 for an array
    fn kind() -> String;

    fn written(&self) -> String;
}

macro_rules! number {
    ($($number:ty)*) => {$(
        impl Written for $number {
            fn kind() -> String {
                type_name::<Self>().to_string()
            }

            fn written(&self) -> String {
                format!("{}_{}", grouped(&self.to_string()), Self::kind())
            }
        }
    )*};
}

number!(i8 i16 i32 i64 i128 isize u8 u16 u32 u64 u128 usize f32 f64);

impl Written for bool {
    fn kind() -> String {
        "bool".to_string()
    }

    fn written(&self) -> String {
        format!("{self}_bool")
    }
}

impl Written for String {
    fn kind() -> String {
        "str".to_string()
    }

    fn written(&self) -> String {
        if self.is_empty() {
            "empty_str".to_string()
        } else {
            format!("\"{self}\"_str")
        }
    }
}

impl<T: Written> Written for Vec<T> {
    fn kind() -> String {
        format!("ara_{}", T::kind())
    }

    fn written(&self) -> String {
        let values: Vec<String> = self.iter().map(T::written).collect();
        values.join(" ")
    }
}

impl<T: Written> Written for Option<T> {
    fn kind() -> String {
        T::kind()
    }

    fn written(&self) -> String {
        self.as_ref()
            .map_or_else(|| format!("no_{}", T::kind()), T::written)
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
    let (whole, fraction) = size.split_once('.').unwrap_or((size, ""));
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

/// Stops the program when the val is not what it should be
pub fn assert_is<T: Written + PartialEq>(name: &str, value: &T, expected: &T) {
    if value != expected {
        panic!(
            "{name} is {}, expected {}",
            value.written(),
            expected.written()
        );
    }
}

/// Runs what has to stop with exactly this message
///
/// # Panics
///
/// When it does not stop, or with another message
pub fn expect_fail(expected: &str, run: fn()) {
    let Err(stopped) = catch_unwind(run) else {
        panic!("nothing failed, expected \"{expected}\"");
    };
    let message = stopped
        .downcast_ref::<String>()
        .map(String::as_str)
        .or_else(|| stopped.downcast_ref::<&str>().copied())
        .unwrap_or_default();
    if message != expected {
        panic!("expected \"{expected}\", got \"{message}\"");
    }
}
