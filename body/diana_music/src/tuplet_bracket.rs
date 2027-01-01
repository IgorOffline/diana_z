/// When the notes of a tuplet have a bracket around its number
#[derive(Clone, Copy, PartialEq, Eq, Debug, Default)]
pub enum TupletBracket {
    /// Unless they have a beam of their own, which shows that they belong together
    #[default]
    Usual,
    Never,
    Always,
    /// Unless one beam is over all of them, also when it goes on to others
    WithoutBeam,
}
