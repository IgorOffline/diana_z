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

/// How many characters there are, which is less than how many bytes when one is like š
pub fn str_len(text: &str) -> u32 {
    u32::try_from(text.chars().count()).expect("a str in a program is never this long")
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn numbers_and_bools_are_added_as_they_print() {
        assert_eq!(
            str_add("Trees: ", &[&3u32, &" frozen, ", &0.5f32, &" ", &true]),
            "Trees: 3 frozen, 0.5 true"
        );
    }

    #[test]
    fn a_letter_is_one_however_it_is_stored() {
        assert_eq!(str_len("Šnajder"), 7);
        assert_eq!(str_len(""), 0);
    }
}
