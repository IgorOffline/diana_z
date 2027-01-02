/// A sign that is for a whole staff, or for a whole score, and not for one note
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum StaffSign {
    /// Also those at the start of each system
    Clef,
    /// Only that of a staff that comes inside a system, or at the start of the music
    FirstClef,
    KeySignature,
    /// The naturals for what an earlier key had
    KeyCancellation,
    TimeSignature,
    /// Repeat signs too, but not what joins the barlines of two staves between them
    BarLine,
    /// All numbers of bars, for the whole score
    BarNumber,
    /// Only that of the first bar of each system, over its start
    LineStartNumber,
    /// Those over the barlines inside a system, which are left out until the music asks for them
    InnerNumber,
    /// That of the next bar over the end of each system, which is left out too
    LineEndNumber,
    /// The lines of the staff: where these are omitted it has no barlines either, but all else
    Lines,
    /// What a staff that is left out where it is empty has there, and what is not drawn itself:
    /// where these are omitted, rests no longer count as empty, and keep the staff in its system
    EmptyRest,
    /// The same for the rests that fill whole bars
    EmptyBarRest,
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
