/// What is written in front of a staff, or of all staves of a piano, such as Violin and Vln.
#[derive(Clone, Default, PartialEq, Eq, Debug)]
pub struct InstrumentName {
    /// At the first line of music
    pub full: Option<String>,
    /// At every line after it
    pub short: Option<String>,
}
