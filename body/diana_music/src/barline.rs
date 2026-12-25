/// A barline that the music asks for itself, also inside a bar
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub enum Barline {
    Single,
    /// Two thin lines, where a section ends
    Double,
    /// A thin line and a thick one, where a piece ends
    Final,
    Dashed,
    Dotted,
    /// A short stroke through the top line of the staff
    Tick,
}
