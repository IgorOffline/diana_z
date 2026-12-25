use crate::Hairpin;

/// A word that is written in place of a hairpin
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub enum HairpinWord {
    Crescendo,
    Decrescendo,
    /// Diminuendo, which is the same as a decrescendo
    Diminuendo,
}

impl HairpinWord {
    /// The hairpin that says the same
    pub const fn hairpin(self) -> Hairpin {
        match self {
            HairpinWord::Crescendo => Hairpin::Crescendo,
            HairpinWord::Decrescendo | HairpinWord::Diminuendo => Hairpin::Decrescendo,
        }
    }

    /// As it is written, which is shorter than the whole word
    pub const fn text(self) -> &'static str {
        match self {
            HairpinWord::Crescendo => "cresc.",
            HairpinWord::Decrescendo => "decresc.",
            HairpinWord::Diminuendo => "dim.",
        }
    }
}
