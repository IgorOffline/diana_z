/// A sign that players jump to, or from: where to is in words, such as D.S. al Coda; the music is
/// played as it is written, without the jumps
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub enum JumpSign {
    /// The number says which one of several it is; the first is 1
    Segno(u32),
    Coda(u32),
}
