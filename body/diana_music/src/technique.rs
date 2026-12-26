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
    /// Like the short trill, but longer
    LongerTrill,
    /// The longer trill with a mordent at its end
    TrillAndMordent,
    /// The longer trill after a slide up to it
    TrillFromBelow,
    /// The longer trill after a slide down to it
    TrillFromAbove,
    /// The longer trill, which ends upward
    TrillThenUp,
    /// The longer trill, which ends downward
    TrillThenDown,
    /// The longer trill, which stays on the note above it first
    TrillAfterLongNote,
    /// The longer trill with a mordent at its end, after a slide up to it
    MordentFromBelow,
    /// The longer trill with a mordent at its end, after a slide down to it
    MordentFromAbove,
    /// The inverted turn, shown by a line through the sign of a turn
    SlashedTurn,
    /// A turn or a mordent, whichever suits the music better: Joseph Haydn used it for both
    HaydnTurn,
    /// The string is only touched, so that it sounds high and thin
    Harmonic,
    /// No finger is on the string
    Open,
    /// Plucked with the hand that otherwise holds the string down
    LeftHandPizzicato,
    /// Plucked so hard that the string snaps back against the instrument
    SnapPizzicato,
}
