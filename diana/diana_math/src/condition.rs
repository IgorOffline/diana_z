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
