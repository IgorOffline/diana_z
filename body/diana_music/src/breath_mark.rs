/// What is between a note or rest and the next one, for a moment without sound; it is only drawn:
/// the note before it is played just as long as without it
#[derive(Clone, Copy, PartialEq, Eq, PartialOrd, Ord, Debug)]
pub enum BreathMark {
    /// A comma, for a breath of a singer or a wind player
    Comma,
    /// Two strokes, for a sudden pause of everyone
    Caesura,
}
