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

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn values_are_written_as_in_a_program() {
        assert_eq!(1_250i32.written(), "1_250_i32");
        assert_eq!((-128i8).written(), "-128_i8");
        assert_eq!((-1_000_000i64).written(), "-1_000_000_i64");
        assert_eq!(0.5f32.written(), "0d5_f32");
        assert_eq!((-1_234.567_8f64).written(), "-1_234d567_8_f64");
        assert_eq!(2.0f64.written(), "2_f64");
        assert_eq!((-0.0f64).written(), "0_f64");
        assert_eq!(true.written(), "true_bool");
        assert_eq!("Ana".to_string().written(), "\"Ana\"_str");
        assert_eq!(String::new().written(), "empty_str");
        assert_eq!(vec![2i32, 3].written(), "2_i32 3_i32");
        assert_eq!(Some(5u8).written(), "5_u8");
        assert_eq!(None::<i32>.written(), "no_i32");
        assert_eq!(None::<Vec<f32>>.written(), "no_ara_f32");
    }

    #[test]
    fn what_is_expected_goes_on() {
        assert_is("sum", &5, &5);
        assert_is("found?", &None::<i32>, &None);
        expect_fail("sum is 5_i32, expected 6_i32", || assert_is("sum", &5, &6));
        expect_fail("no way", || panic!("no way"));
    }

    #[test]
    #[should_panic(expected = "nothing failed, expected \"a mistake\"")]
    fn not_failing_is_a_mistake() {
        expect_fail("a mistake", || {});
    }

    #[test]
    #[should_panic(expected = "expected \"a mistake\", got \"another mistake\"")]
    fn another_mistake_is_not_the_expected_one() {
        expect_fail("a mistake", || panic!("another mistake"));
    }
}
