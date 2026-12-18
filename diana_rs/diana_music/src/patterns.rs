use crate::Pitch;

pub fn repeat(pitches: &[Pitch], times: u32) -> Vec<Pitch> {
    (0..times).flat_map(|_| pitches.iter().copied()).collect()
}

pub fn alternate(first: Pitch, second: Pitch, length: usize) -> Vec<Pitch> {
    [first, second].into_iter().cycle().take(length).collect()
}
