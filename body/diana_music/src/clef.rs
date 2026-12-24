/// The sign at the start of a staff, which says which line each note sits on
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub enum Clef {
    Treble,
    Bass,
}
