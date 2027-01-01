//! How a sign is drawn: in which color, how far from its place, or only as an
//! empty place

use diana_music::{Color, CurveShape, Event, Omission, SignOffset};

#[derive(Clone, Copy, PartialEq, Eq, PartialOrd, Ord)]
pub(super) struct Ink {
    /// It has its room, but cannot be seen
    pub(super) is_hidden: bool,
    /// None for the color of the page's signs
    pub(super) color: Option<Color>,
    pub(super) offset: SignOffset,
    /// Only for slurs and ties; None for the usual one
    pub(super) shape: Option<CurveShape>,
    /// How high it can be, only for slurs, in hundredths of a staff space; None when it is as usual
    pub(super) limit: Option<u32>,
    /// Where its left and its right end are to be, only for slurs, in hundredths of a staff space
    /// over the middle line; None when it is as usual
    pub(super) ends: Option<(i32, i32)>,
}

impl Ink {
    /// Drawn like most signs
    pub(super) const PLAIN: Ink = Ink {
        is_hidden: false,
        color: None,
        offset: SignOffset { right: 0, up: 0 },
        shape: None,
        limit: None,
        ends: None,
    };

    pub(super) fn of(event: &Event, sign: Omission) -> Ink {
        Ink {
            is_hidden: event.hides(sign),
            color: event.color(sign),
            offset: event.offset(sign),
            shape: event.curve_shape(sign),
            limit: event.curve_limit(sign),
            ends: event.curve_ends(sign),
        }
    }

    /// The same for a slur or tie that has its usual shape, such as the part of one in the next
    /// system: only its first part has a shape of its own
    pub(super) fn without_shape(self) -> Ink {
        Ink {
            shape: None,
            ..self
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
