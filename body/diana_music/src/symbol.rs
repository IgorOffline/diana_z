use crate::Duration;

/// A note or rest shown on its own, without a staff, as in the picker
#[derive(Clone, Copy, PartialEq, Eq, Hash, Debug)]
pub enum Symbol {
    Note(Duration),
    Rest(Duration),
}

impl Symbol {
    /// What the picker offers
    pub const NOTES: [Symbol; 5] = [
        Symbol::Note(Duration::Whole),
        Symbol::Note(Duration::Half),
        Symbol::Note(Duration::Quarter),
        Symbol::Note(Duration::Eighth),
        Symbol::Note(Duration::Sixteenth),
    ];

    /// What the picker offers
    pub const RESTS: [Symbol; 5] = [
        Symbol::Rest(Duration::Whole),
        Symbol::Rest(Duration::Half),
        Symbol::Rest(Duration::Quarter),
        Symbol::Rest(Duration::Eighth),
        Symbol::Rest(Duration::Sixteenth),
    ];
}
