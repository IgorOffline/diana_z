/// A sign that a note or rest has, but that is left out, that is only not drawn, or that has a color
/// of its own; all sounds the same
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum Omission {
    /// Its stem, dots and accidentals stay, but not its ledger lines when it is left out
    NoteHead,
    /// Its dots stay, and it has the same room either way; one that fills a bar is another sign
    Rest,
    /// The flag or the beam at its end stays
    Stem,
    Flag,
    /// Only the first note or rest of a beam counts; the stems stay as long as with it
    Beam,
    Dots,
    /// One in parentheses stays
    Accidental,
    /// Only the note or rest that a tuplet starts with counts for this and for its bracket
    TupletNumber,
    TupletBracket,
    /// Those that start here, for this and for the next two
    Slur,
    PhrasingSlur,
    Tie,
    /// Articulations, ornaments, fermatas, bow strokes and the like
    Script,
    Fingering,
    /// Words over and under it
    TextScript,
    DynamicText,
    /// Only a wedge: a word such as cresc. stays
    Hairpin,
    /// The comma after it; a caesura stays
    BreathingSign,
}
