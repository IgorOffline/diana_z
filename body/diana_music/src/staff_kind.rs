/// How many lines a staff has, and whether its notes are as high as their pitches
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub enum StaffKind {
    /// As many lines as all others on its paper
    Usual,
    /// So many lines, around the same middle: only for drums
    Lines(u8),
    /// So many lines, without a clef, a key or accidentals, and with all notes in the middle: only
    /// their rhythm can be seen, but they sound as high as they are
    Rhythmic(u8),
    /// A line for each of so many strings, with the frets of the notes on them instead of heads; it
    /// shows neither how long they are nor most signs at them, but they sound the same
    Tab(u8),
    /// The same, but with stems, beams, dots, rests, ties and signs around the notes; it still has
    /// no key, no accidentals and no fingers
    FullTab(u8),
    /// No lines at all, only a row of signs such as dynamics and words next to the other staves:
    /// all of its events are skips, and nothing of it is played
    Dynamics,
}

/// Whether a staff is left out of the systems where it has nothing but rests
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub enum WhenEmpty {
    /// It is in every system
    Kept,
    /// It is only in those where it has music, and in the first one
    LeftOut,
    /// The same, but for the first one too
    LeftOutAtStartToo,
}

impl StaffKind {
    /// None for as many as all others have
    pub fn line_count(self) -> Option<u8> {
        match self {
            StaffKind::Usual => None,
            StaffKind::Lines(count) | StaffKind::Rhythmic(count) => Some(count),
            StaffKind::Tab(_) | StaffKind::FullTab(_) => self.string_count(),
            StaffKind::Dynamics => Some(0),
        }
    }

    /// How many strings its lines are; None for notes with heads
    pub fn string_count(self) -> Option<u8> {
        match self {
            StaffKind::Tab(count) | StaffKind::FullTab(count) => Some(count),
            _ => None,
        }
    }
}
