/// How it is written when the right pedal of a piano goes down and up
#[derive(Clone, Copy, PartialEq, Eq, Default, Debug)]
pub enum PedalStyle {
    /// A Ped. and a star
    #[default]
    Text,
    /// A line with a hook at each end, and a peak where the pedal goes up and down again
    Bracket,
    /// The same, but with a Ped. in place of its first hook
    Mixed,
}
