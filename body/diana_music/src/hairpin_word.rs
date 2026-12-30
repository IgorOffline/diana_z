use crate::Hairpin;

/// A word that is written in place of a hairpin
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub enum HairpinWord {
    Crescendo,
    Decrescendo,
    /// The same with fewer letters
    ShortDecrescendo,
    Diminuendo,
}

impl HairpinWord {
    /// The hairpin that says the same
    pub const fn hairpin(self) -> Hairpin {
        match self {
            HairpinWord::Crescendo => Hairpin::Crescendo,
            HairpinWord::Decrescendo | HairpinWord::ShortDecrescendo | HairpinWord::Diminuendo => {
                Hairpin::Decrescendo
            }
        }
    }

    /// As it is written, which is shorter than the whole word
    pub const fn text(self) -> &'static str {
        match self {
            HairpinWord::Crescendo => "cresc.",
            HairpinWord::Decrescendo => "decresc.",
            HairpinWord::ShortDecrescendo => "decr.",
            HairpinWord::Diminuendo => "dim.",
        }
    }
}
