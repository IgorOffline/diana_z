/// The three pedals of a piano, from the right one to the left one
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub enum Pedal {
    /// While it is down, every note rings on
    Sustain,
    /// It holds only the notes that sound when it goes down
    Sostenuto,
    /// It makes the notes softer: una corda, which is one string; without it, tre corde
    Soft,
}

impl Pedal {
    pub const ALL: [Pedal; 3] = [Pedal::Sustain, Pedal::Sostenuto, Pedal::Soft];
}
