/// How long a note is held at a fermata; the musicians choose the time themselves
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub enum Fermata {
    Short,
    Normal,
    Long,
    VeryLong,
}
