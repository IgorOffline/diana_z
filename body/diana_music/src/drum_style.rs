/// Which drums a staff is for: it says how high each of them is written there, and with which head
///
/// One that a style does not know is written in the middle
#[derive(Clone, Copy, PartialEq, Eq, Debug, Default)]
pub enum DrumStyle {
    /// A drum set
    #[default]
    Set,
    Timbales,
    Congas,
    Bongos,
    /// Small instruments such as a tambourine or a triangle, all in the middle
    Percussion,
}
