//! The questions of Diana: the first value is compared with each of the others,
//! so less 1_i32 2_i32 3_i32 asks if 1 is less than 2 and less than 3

pub fn eq<T: PartialEq>(first: T, others: &[T]) -> bool {
    others.iter().all(|other| first == *other)
}

pub fn not_eq<T: PartialEq>(first: T, others: &[T]) -> bool {
    others.iter().all(|other| first != *other)
}

pub fn less<T: PartialOrd>(first: T, others: &[T]) -> bool {
    others.iter().all(|other| first < *other)
}

pub fn less_eq<T: PartialOrd>(first: T, others: &[T]) -> bool {
    others.iter().all(|other| first <= *other)
}

pub fn greater<T: PartialOrd>(first: T, others: &[T]) -> bool {
    others.iter().all(|other| first > *other)
}

pub fn greater_eq<T: PartialOrd>(first: T, others: &[T]) -> bool {
    others.iter().all(|other| first >= *other)
}

pub fn and(first: bool, others: &[bool]) -> bool {
    first && others.iter().all(|other| *other)
}

pub fn or(first: bool, others: &[bool]) -> bool {
    first || others.contains(&true)
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn the_first_is_compared_with_each() {
        assert!(less(1, &[3, 2]));
        assert!(!less(2, &[3, 2]));
        assert!(less_eq(2, &[3, 2]));
        assert!(greater(3.5, &[1.0, 2.0]));
        assert!(!greater_eq(5, &[5, 9]));
        assert!(eq(3, &[3, 3]));
        assert!(!eq(3, &[3, 4]));
        assert!(not_eq(3, &[4, 4]));
        assert!(!not_eq(3, &[4, 3]));
    }

    #[test]
    fn and_needs_all_and_or_needs_one() {
        assert!(and(true, &[true, true]));
        assert!(!and(true, &[true, false]));
        assert!(!and(false, &[true]));
        assert!(or(false, &[false, true]));
        assert!(or(true, &[false]));
        assert!(!or(false, &[false]));
    }
}
