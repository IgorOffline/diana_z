/// A wedge under the notes: from its first one to its last it gets louder, or softer
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub enum Hairpin {
    /// Louder
    Crescendo,
    /// Softer
    Decrescendo,
}
