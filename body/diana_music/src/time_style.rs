/// How the time signatures of one staff are written, whatever those of the others are like
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub enum TimeStyle {
    /// A C for 4/4, one with a line through it for 2/2, and numbers for all others
    Letters,
    /// Always the number of beats over that of the beat
    Numbers,
    /// Only the number of beats
    BeatsOnly,
}
