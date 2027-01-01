/// Where a finger or the number of a string is when it is beside its head, and not over or under
/// the chord
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub enum HeadSide {
    /// In front of the accidentals of the chord
    Left,
    /// After its dots
    Right,
}
