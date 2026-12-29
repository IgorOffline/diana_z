/// Which one of the two notes or chords that a tremolo goes to and fro between
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub enum TremoloPlace {
    Start,
    End,
}
