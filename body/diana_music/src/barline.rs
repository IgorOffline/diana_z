/// A barline that the music asks for itself, also inside a bar
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub enum Barline {
    Single,
    /// Two thin lines, where a section ends
    Double,
    /// A thin line and a thick one, where a piece ends
    Final,
    ThickThick,
    Dashed,
    Dotted,
    /// A short stroke through the top line of the staff
    Tick,
    /// None at all, but a place where a line may end, also inside a bar
    Hidden,
    /// Repeat signs that are only drawn: they are not played again, as a repeat is. Dots after
    /// the lines, where what is repeated starts
    RepeatStart,
    /// Dots before the lines, where it ends
    RepeatEnd,
    /// Both, where one repeat ends and the next one starts
    RepeatBoth,
    /// The lines of [`Barline::RepeatStart`] without its dots
    ThickThin,
}

impl Barline {
    /// Whether what is repeated ends and starts here, for those that are repeat signs; neither
    /// for the one without dots, and None for all other barlines
    pub fn repeats(self) -> Option<(bool, bool)> {
        match self {
            Barline::RepeatStart => Some((false, true)),
            Barline::RepeatEnd => Some((true, false)),
            Barline::RepeatBoth => Some((true, true)),
            Barline::ThickThin => Some((false, false)),
            _ => None,
        }
    }
}
