use crate::Duration;

#[derive(Clone, Copy, PartialEq, Eq, Hash, Debug)]
pub enum Symbol {
    Note(Duration),
    Rest(Duration),
}

impl Symbol {
    pub const NOTES: [Self; 5] = [
        Self::Note(Duration::Whole),
        Self::Note(Duration::Half),
        Self::Note(Duration::Quarter),
        Self::Note(Duration::Eighth),
        Self::Note(Duration::Sixteenth),
    ];

    pub const RESTS: [Self; 5] = [
        Self::Rest(Duration::Whole),
        Self::Rest(Duration::Half),
        Self::Rest(Duration::Quarter),
        Self::Rest(Duration::Eighth),
        Self::Rest(Duration::Sixteenth),
    ];
}
