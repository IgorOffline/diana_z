/// A sign that plays the music right before it again
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub struct Again {
    /// How long the sign lasts
    pub ticks: u32,
    /// How long the music is that is played again: twice as long for a sign over two equal bars
    pub pass_ticks: u32,
    pub sign: AgainSign,
}

#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub enum AgainSign {
    /// For a part of a bar with notes of one length: the shorter they are, the more slashes
    Slashes(u8),
    /// For a part of a bar with notes of several lengths
    Mixed,
    Bar,
    /// In the first of two bars, on the barline after it; the second one has a
    /// [`AgainSign::TwoBarsEnd`]
    TwoBars,
    TwoBarsEnd,
}

impl AgainSign {
    pub fn fills_bar(self) -> bool {
        match self {
            AgainSign::Slashes(_) | AgainSign::Mixed => false,
            AgainSign::Bar | AgainSign::TwoBars | AgainSign::TwoBarsEnd => true,
        }
    }
}
