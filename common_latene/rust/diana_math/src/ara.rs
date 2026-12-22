//! The arrays of Diana, whose first value is at 0

/// The value at the index, which has to be there
pub fn ara_get<T: Copy>(ara: &[T], index: u32) -> T {
    ara_get_so(ara, index).unwrap_or_else(|| {
        let len = ara.len();
        panic!("ara_get {index} is past the end of an array of {len}, whose first value is at 0")
    })
}

/// The value at the index, if there is one
pub fn ara_get_so<T: Copy>(ara: &[T], index: u32) -> Option<T> {
    ara.get(usize::try_from(index).ok()?).copied()
}

pub fn ara_len<T>(ara: &[T]) -> u32 {
    u32::try_from(ara.len()).expect("an array in a program is never this long")
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn the_first_value_is_at_0() {
        assert_eq!(ara_get(&[2, 3, 5], 0), 2);
        assert_eq!(ara_get(&[2, 3, 5], 2), 5);
        assert_eq!(ara_len(&[2, 3, 5]), 3);
    }

    #[test]
    fn past_the_end_there_is_none() {
        assert_eq!(ara_get_so(&[2.5, 3.5], 1), Some(3.5));
        assert_eq!(ara_get_so(&[2.5, 3.5], 2), None);
    }

    #[test]
    #[should_panic(expected = "ara_get 3 is past the end of an array of 3")]
    fn getting_past_the_end_stops() {
        ara_get(&[2, 3, 5], 3);
    }
}
