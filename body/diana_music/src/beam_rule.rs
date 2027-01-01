use crate::Duration;

/// What the music itself says about the beams that the time signature makes
#[derive(Clone, Copy, PartialEq, Eq, Debug, Default)]
pub struct BeamRule {
    /// How many beats each beam may go over, again and again from the start
    /// of the bar: 3, 2 and 2; empty for the usual ones
    pub beats: &'static [u32],
    /// How long those beats are, when they are not those of the time signature
    pub beat: Option<Duration>,
    /// Whether every beam goes by these beats, also the eighths that would share a longer one: in
    /// 4/4 they do for half a bar
    pub is_only_by_beat: bool,
    /// Whether only as many beams go on inside a group as the place there is worth, so that it is
    /// easier to read: two sixteenths and two more have a single beam between them
    pub is_divided: bool,
}
