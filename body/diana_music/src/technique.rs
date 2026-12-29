use crate::Side;

/// A sign over or under a note: an ornament, what a string player does with the string or an
/// organist with the feet, or a place in the music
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
    InvertedTurn,
    LongerTrill,
    /// The longer trill with a mordent at its end
    TrillAndMordent,
    /// The longer trill after a slide up to it
    TrillFromBelow,
    /// The longer trill after a slide down to it
    TrillFromAbove,
    TrillThenUp,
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
    /// Between open and stopped, as for a hi-hat or a mute
    HalfOpen,
    /// The note swells and fades again
    Espressivo,
    /// On the pedals of an organ, with either foot
    Heel,
    Toe,
    LeftHeel,
    LeftToe,
    RightHeel,
    RightToe,
    /// Heels and a toe as other composers write them: open to the other side, or as a ring
    UpsideDownHeel,
    UpsideDownToe,
    RoundHeel,
    /// In front of its note: a fast slide up to it from two notes below
    Schleifer,
    /// Where the next voice of a canon comes in, or all of them wait for each other
    SignumCongruentiae,
    /// At a note, only as a sign: see [`crate::Mark`] for the ones that the music jumps to
    Segno,
    Coda,
    SquareCoda,
}

impl Technique {
    /// The side it always is on, which tells the feet apart; None for the others
    pub fn own_side(self) -> Option<Side> {
        match self {
            Technique::LeftHeel | Technique::LeftToe => Some(Side::Below),
            Technique::RightHeel | Technique::RightToe => Some(Side::Above),
            _ => None,
        }
    }
}
