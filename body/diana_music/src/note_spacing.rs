/// How far apart the notes of a score are, in hundredths of the distance between two staff lines
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub struct NoteSpacing {
    /// How many times the [`step`](NoteSpacing::step) the shortest notes of most bars have, in
    /// hundredths too
    pub shortest: u32,
    /// As much as the shortest notes have is added to for each time that a note is twice as long
    pub step: u32,
}

impl NoteSpacing {
    pub const USUAL: NoteSpacing = NoteSpacing {
        shortest: 200,
        step: 120,
    };
}
