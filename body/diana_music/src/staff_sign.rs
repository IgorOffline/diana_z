/// A sign that is for a whole staff, or for a whole score, and not for one note
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum StaffSign {
    /// Also those at the start of each system
    Clef,
    KeySignature,
    /// The naturals for what an earlier key had
    KeyCancellation,
    TimeSignature,
    /// Repeat signs too, but not what joins the barlines of two staves between them
    BarLine,
    /// That of the first bar of a system, for the whole score
    BarNumber,
    /// The lines of the staff: where these are omitted it has no barlines either, but all else
    Lines,
}

/// How a sign is not drawn
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum SignLook {
    /// Without any room for it
    Omitted,
    /// Its room stays empty
    Hidden,
}

/// How long that holds
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum LookSpan {
    /// Only for the signs at this place in the music
    Here,
    FromHere,
    /// From here on they are drawn again
    UntilHere,
}

/// From this event on, or only there, the signs of its staff look another way; all sounds the same
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct StaffSignChange {
    pub sign: StaffSign,
    pub look: SignLook,
    pub span: LookSpan,
}
