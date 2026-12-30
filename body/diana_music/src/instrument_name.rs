use crate::TextPart;

/// What is written in front of a staff, or of all staves of a piano or group, such as Violin and
/// Vln.; nothing where there are no words
#[derive(Clone, Default, PartialEq, Eq, Debug)]
pub struct InstrumentName {
    /// At the first line of music
    pub full: Vec<TextPart>,
    /// At every line after it, until another one takes its place
    pub short: Vec<TextPart>,
    /// The short names that come later in the music, in order
    pub later: Vec<NameChange>,
}

/// Another short name, such as that of a second instrument of the same player
#[derive(Clone, PartialEq, Eq, Debug)]
pub struct NameChange {
    /// In ticks after the start of the music: a line that starts there has the name already
    pub at: u32,
    pub short: Vec<TextPart>,
}

impl InstrumentName {
    /// The short name of a line of music that starts at this tick after the start of the music
    pub fn short_at(&self, tick: u32) -> &[TextPart] {
        let mut short = &self.short;
        for change in &self.later {
            if change.at <= tick {
                short = &change.short;
            }
        }
        short
    }
}
