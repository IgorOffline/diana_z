//! The room that each note, chord or rest takes, for what goes over or under several of them

use diana_music::{Duration, Dynamic, Hairpin, Tempo, TripletPart};

use super::beam::{BeamRole, stem_length};
use super::layout::Layout;
use super::line::Lines;
use super::note::Spot;
use super::placed::Side;

/// From the middle of a rest or notehead to its top, or more, in staff spaces
const HALF_REST_HEIGHT: f32 = 1.5;
const HALF_HEAD_HEIGHT: f32 = 0.5;
/// The same with a tie over the head
const HALF_TIED_HEIGHT: f32 = 1.4;

/// The room of a small clef, or of a change of key
#[derive(Clone, Copy)]
pub(super) struct ChangeBox {
    pub(super) left: f32,
    pub(super) right: f32,
    pub(super) low: f32,
    pub(super) high: f32,
}

/// One event of the system that is being drawn
#[derive(Clone)]
pub(super) struct EventBox {
    pub(super) left: f32,
    pub(super) right: f32,
    pub(super) low: f32,
    pub(super) high: f32,
    /// Where the accidentals in front of it start, and how high they reach; without any they start
    /// at the event and reach no height at all
    pub(super) signs_left: f32,
    pub(super) signs_high: f32,
    /// None when it is as fast as what comes before it
    pub(super) tempo: Option<Tempo>,
    /// None for a rest
    pub(super) stem_up: Option<bool>,
    /// None when it is not beamed
    pub(super) beam: Option<BeamRole>,
    /// None when it is in no triplet
    pub(super) triplet: Option<TripletPart>,
    /// The side of the slur that starts here; None when none does
    pub(super) slur: Option<Side>,
    pub(super) ends_slur: bool,
    /// None when it is as loud as what comes before it
    pub(super) dynamic: Option<Dynamic>,
    /// The hairpin that starts here
    pub(super) hairpin: Option<Hairpin>,
    /// Whether one that is still open ends here
    pub(super) ends_hairpin: bool,
    pub(super) has_fermata: bool,
}

impl EventBox {
    /// A rest is `width` wide without its dots, and so is a head of a note or chord;
    /// its stem is in the box unless it waits for a beam
    pub(super) fn new(lines: Lines, layout: &Layout, at: Spot, width: f32) -> EventBox {
        let event = &layout.placed.event;
        let middle = at.staff + lines.height() / 2.0;
        let mut lowest = middle;
        let mut highest = middle;
        let mut half_height = HALF_REST_HEIGHT;
        if !layout.heads.is_empty() {
            lowest = lines.y(at.staff, layout.heads[0].position);
            highest = lines.y(at.staff, layout.heads[layout.heads.len() - 1].position);
            let has_tie = event.is_tied() || !layout.placed.tied_in.is_empty();
            half_height = if has_tie {
                HALF_TIED_HEIGHT
            } else {
                HALF_HEAD_HEIGHT
            };
        }
        let mut event_box = EventBox {
            left: at.x,
            signs_left: at.x,
            signs_high: f32::NEG_INFINITY,
            right: at.x + width,
            low: lowest - half_height * lines.space,
            high: highest + half_height * lines.space,
            tempo: event.tempo(),
            stem_up: (!event.is_rest()).then_some(layout.stem_up),
            beam: layout.placed.beam,
            triplet: event.length().triplet,
            slur: layout.placed.slur,
            ends_slur: event.ends_slur(),
            dynamic: event.dynamic(),
            hairpin: event.hairpin(),
            ends_hairpin: event.ends_hairpin(),
            has_fermata: event.has_fermata(),
        };
        let has_own_stem = !event.is_rest()
            && event.length().duration != Duration::Whole
            && layout.placed.beam.is_none();
        let stem = stem_length(event.length().duration.beams()) * lines.space;
        if has_own_stem && layout.stem_up {
            event_box.include(highest + stem);
        } else if has_own_stem {
            event_box.include(lowest - stem);
        }
        event_box
    }

    /// Makes it reach this height
    pub(super) fn include(&mut self, y: f32) {
        self.low = self.low.min(y);
        self.high = self.high.max(y);
    }

    pub(super) fn is_rest(&self) -> bool {
        self.stem_up.is_none()
    }

    pub(super) fn center(&self) -> f32 {
        (self.left + self.right) / 2.0
    }
}

/// How high the events, their accidentals and the changes reach between `left` and `right`
pub(super) fn highest(events: &[EventBox], changes: &[ChangeBox], left: f32, right: f32) -> f32 {
    let mut highest = f32::NEG_INFINITY;
    for event in events {
        if event.left < right && event.right > left {
            highest = highest.max(event.high);
        }
        if event.signs_left < right && event.left > left {
            highest = highest.max(event.signs_high);
        }
    }
    for change in changes {
        if change.left < right && change.right > left {
            highest = highest.max(change.high);
        }
    }
    highest
}
