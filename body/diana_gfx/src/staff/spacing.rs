//! How far notes, rests and signs are from each other: each has a usual place, and a nearer one
//! that what is in front of the next note may take, such as its accidentals

use diana_music::{Duration, NoteSpacing};

use super::MIN_GAP;
use super::layout::Layout;
use super::part::Part;
use super::rest::rest_glyph;
use super::size::rest_scale;
use crate::Engraver;

/// Room between a note and a sign in front of the next one, where there is much room, at least
const SIGN_GAP: f32 = 0.3;
/// How much of the room between a note and the next one is in front of a small clef between them,
/// at most
const CLEF_GAP: f32 = 0.35;
/// How much more room is in front of a note that fills its bar
pub(super) const WHOLE_BAR_GAP: f32 = 1.0;

/// What is right before the place where a note goes
#[derive(Clone, Copy, PartialEq, Eq)]
pub(super) enum Before {
    /// Only the start of the staff
    Nothing,
    Clef,
    /// A small clef inside the line
    ClefChange,
    Key,
    Time,
    Barline,
    Note,
}

impl Before {
    /// From its right end to a note, in staff spaces: as usual, and at least
    fn gaps(self) -> (f32, f32) {
        match self {
            Before::Nothing => (1.0, MIN_GAP),
            Before::Clef => (2.3, 0.9),
            Before::ClefChange => (1.0, MIN_GAP),
            Before::Key => (2.5, 1.5),
            Before::Time => (2.0, 1.3),
            Before::Barline => (1.0, MIN_GAP),
            Before::Note => (MIN_GAP, MIN_GAP),
        }
    }
}

/// Where the next note goes, or a sign in front of it
#[derive(Clone, Copy)]
pub(super) struct Cursor {
    pub(super) before: Before,
    /// Where what is before it ends
    pub(super) right: f32,
    /// Where signs in front of the note may start
    pub(super) least: f32,
    /// Where the note goes when they have room before that
    pub(super) usual: f32,
    pub(super) space: f32,
}

impl Cursor {
    pub(super) fn after(before: Before, right: f32, space: f32) -> Cursor {
        let (usual, least) = before.gaps();
        Cursor {
            before,
            right,
            least: right + least * space,
            usual: right + usual * space,
            space,
        }
    }

    /// After a note that ends at `right`
    pub(super) fn after_note(right: f32, least: f32, usual: f32, space: f32) -> Cursor {
        Cursor {
            before: Before::Note,
            right,
            least,
            usual: usual.max(least),
            space,
        }
    }

    /// The same after one more sign that ends at `right`; the note goes no farther to the left
    pub(super) fn past(self, before: Before, right: f32) -> Cursor {
        let mut next = Cursor::after(before, right, self.space);
        next.usual = next.usual.max(self.usual);
        next
    }

    /// Nothing else starts before `x`
    pub(super) fn push(&mut self, x: f32) {
        self.least = self.least.max(x);
        self.usual = self.usual.max(x);
    }

    pub(super) fn move_by(&mut self, distance: f32) {
        self.least += distance;
        self.usual += distance;
    }

    /// Where a small clef starts, as far to the left as it can, when what is before it on its staff
    /// ends at `end`
    pub(super) fn for_clef(&self, end: f32) -> f32 {
        let spare = (self.usual - end) / 2.0 - 0.2 * self.space;
        end + spare.clamp(0.0, CLEF_GAP * self.space)
    }

    pub(super) fn for_key(&self) -> f32 {
        let gap = match self.before {
            Before::Clef | Before::ClefChange => 0.8,
            Before::Note => return self.least + SIGN_GAP * self.space,
            Before::Nothing | Before::Key | Before::Time | Before::Barline => 1.0,
        };
        self.right + gap * self.space
    }

    pub(super) fn for_time(&self) -> f32 {
        let gap = match self.before {
            Before::Clef | Before::ClefChange => 1.5,
            Before::Key => 1.15,
            Before::Note => return self.least + SIGN_GAP * self.space,
            Before::Nothing | Before::Time | Before::Barline => 0.75,
        };
        self.right + gap * self.space
    }
}

/// How much room notes of each length have
#[derive(Clone, Copy)]
pub(super) struct Spacing {
    /// How many ticks the shortest notes of most bars last
    pub(super) shortest: u32,
    notes: NoteSpacing,
}

impl Spacing {
    pub(super) fn new(shortest: u32, notes: NoteSpacing) -> Spacing {
        Spacing { shortest, notes }
    }

    /// Room after the head of a note or rest, in staff spaces, up to the next one `ticks` later: as
    /// much as the `playing` one, which is the shortest that sounds there, has for so much of its
    /// time
    pub(super) fn gap(&self, ticks: u32, playing: u32) -> f32 {
        let playing = playing.max(ticks).max(1) as f32;
        let times = playing / self.shortest_for_gaps();
        let longer = if times < 1.0 {
            times - 1.0
        } else {
            times.log2()
        };
        let steps = self.notes.shortest as f32 / 100.0 + longer;
        let part = ticks as f32 / playing;
        let step = self.notes.step as f32 / 100.0;
        // The head is about as wide as the first step
        (step * (steps * part - 1.0)).max(0.0)
    }

    /// Music with only long notes has them as near to each other as if some were dotted eighths
    fn shortest_for_gaps(&self) -> f32 {
        let dotted_eighth = Duration::Eighth.ticks() * 3 / 2;
        self.shortest.min(dotted_eighth).max(1) as f32
    }
}

/// The ticks of the shortest note or rest that starts at this tick or still goes on there, in any
/// voice; 0 without any
pub(super) fn shortest_playing(parts: &[Part], tick: u32) -> u32 {
    let mut shortest: Option<u32> = None;
    for part in parts {
        for voice in &part.voices {
            let Some((&start, placed)) = voice.placed.events.range(..=tick).next_back() else {
                continue;
            };
            let event = &placed.event;
            let ticks = event.ticks();
            if start + ticks > tick && !event.fills_bar() && !event.is_skip() {
                shortest = Some(shortest.map_or(ticks, |other| other.min(ticks)));
            }
        }
    }
    shortest.unwrap_or(0)
}

impl Engraver {
    /// How wide the head or the rest of this event is, after which its room starts; 0 for a skip
    pub(super) fn spaced_width(&self, layout: &Layout) -> Option<f32> {
        let event = &layout.placed.event;
        if event.is_skip() {
            return Some(0.0);
        }
        if layout.heads.is_empty() {
            return Some(rest_scale(event) * self.width(rest_glyph(event))?);
        }
        self.head_width(event)
    }
}
