#[derive(Clone, Copy, PartialEq, Eq, Hash, Debug)]
pub enum Duration {
    Whole,
    Half,
    Quarter,
    Eighth,
    Sixteenth,
}
