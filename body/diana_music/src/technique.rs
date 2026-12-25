/// A sign over a note for what the fingers do there: an ornament, or something that string players
/// do with the string
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub enum Technique {
    /// The note and the one above it in fast turns, for as long as it lasts
    Trill,
    /// Up to the next note and back once, quickly
    ShortTrill,
    /// Down to the next note and back once, quickly
    Mordent,
    /// Around the note: from the one above it to the one below it
    Turn,
    /// The other way around
    InvertedTurn,
    /// The string is only touched, so that it sounds high and thin
    Harmonic,
    /// No finger is on the string
    Open,
    /// Plucked with the hand that otherwise holds the string down
    LeftHandPizzicato,
    /// Plucked so hard that the string snaps back against the instrument
    SnapPizzicato,
}
