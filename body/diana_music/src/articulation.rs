/// How a note is played: shorter, held for all of its length, or struck harder
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub enum Articulation {
    /// Short: half as long
    Staccato,
    /// As short as it can be
    Staccatissimo,
    /// Held for its full length
    Tenuto,
    /// A bit shorter, so there is a small gap after it
    Portato,
    /// Harder than the others
    Accent,
    /// Harder than an accent
    Marcato,
}
