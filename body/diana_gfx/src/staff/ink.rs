//! How a sign is drawn: in which color, how far from its place, or only as an
//! empty place

use diana_music::{Color, Event, Omission, SignOffset};

#[derive(Clone, Copy, PartialEq, Eq, PartialOrd, Ord)]
pub(super) struct Ink {
    /// It has its room, but cannot be seen
    pub(super) is_hidden: bool,
    /// None for the color of the page's signs
    pub(super) color: Option<Color>,
    pub(super) offset: SignOffset,
}

impl Ink {
    /// Drawn like most signs
    pub(super) const PLAIN: Ink = Ink {
        is_hidden: false,
        color: None,
        offset: SignOffset { right: 0, up: 0 },
    };

    pub(super) fn of(event: &Event, sign: Omission) -> Ink {
        Ink {
            is_hidden: event.hides(sign),
            color: event.color(sign),
            offset: event.offset(sign),
        }
    }

    /// The same, but it cannot be seen when this holds either
    pub(super) fn hidden_if(self, is_hidden: bool) -> Ink {
        Ink {
            is_hidden: self.is_hidden || is_hidden,
            ..self
        }
    }
}
