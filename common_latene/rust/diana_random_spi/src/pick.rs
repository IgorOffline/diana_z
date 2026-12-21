use crate::RandomSource;

pub fn pick_other<T: Copy + PartialEq>(random: &dyn RandomSource, items: &[T], current: T) -> T {
    let others: Vec<T> = items
        .iter()
        .copied()
        .filter(|&item| item != current)
        .collect();
    if others.is_empty() {
        return current;
    }
    others[random.below(others.len())]
}
