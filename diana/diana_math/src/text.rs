//! What Diana does with a str

use std::fmt::Display;

/// The str with the others after it, each written the way `print_line` prints it
pub fn str_add(first: &str, others: &[&dyn Display]) -> String {
    let mut whole = first.to_owned();
    for other in others {
        whole.push_str(&other.to_string());
    }
    whole
}

/// How many characters there are, which is fewer than the bytes when one of them is like š
pub fn str_len(text: &str) -> u32 {
    u32::try_from(text.chars().count()).expect("a str in a program is never this long")
}
