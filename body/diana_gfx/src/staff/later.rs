//! Dynamics, hairpins and syllables that come while a note goes on: each has a column of its own

use super::dynamic::before_middle;
use super::ink::Ink;
use super::loudness_sign::LoudnessSign;
use diana_music::{Event, Later, Omission, Sign};

use super::event_box::SmallSign;
use super::hairpin_style::HairpinStyle;
use super::line::LineGroup;
use super::lyrics::{SungBox, SyllableReach};
use super::part::{Part, Voice};
use super::size::scale_of;
use crate::{Engraver, smufl};

/// The marks of one voice at a column, and the room that they need there
pub(super) struct LaterLayout {
    pub(super) voice: usize,
    marks: Event,
    /// The width of a quarter note head: they are centered under one
    head: f32,
    /// How far they reach to the left of the column
    pub(super) room: f32,
    /// The same to the right
    pub(super) marks_end: f32,
    /// How far the shortest hairpin from here reaches that way, or its word; None without any
    pub(super) hairpin_end: Option<f32>,
    /// How far the numbers of verses reach to the left; None without any
    pub(super) verse_numbers: Option<f32>,
    /// How far its syllables reach to the right; 0 without any
    pub(super) lyrics_right: f32,
    pub(super) syllables: Vec<SyllableReach>,
}

impl LaterLayout {
    /// Whether it has more than syllables
    pub(super) fn has_dynamic(&self) -> bool {
        self.marks.has_dynamic()
            || HairpinStyle::of(&self.marks).is_some()
            || self.marks.ends_hairpin()
    }

    /// Its syllables when the column is at `x`; None without any
    pub(super) fn sung(&self, x: f32) -> Option<SungBox> {
        SungBox::later(&self.marks, x, self.head)
    }

    /// The same for the row of dynamics, when the column is at `x`; a hairpin ends at `right`,
    /// where the notes of other voices in the column do
    pub(super) fn sign(&self, x: f32, right: f32) -> SmallSign {
        SmallSign {
            scale: scale_of(&self.marks),
            left: x,
            center: x + self.head / 2.0,
            right,
            dynamic: LoudnessSign::of(&self.marks),
            dynamic_start: self.marks.dynamic_start(),
            dynamic_alignment: self.marks.dynamic_alignment(),
            dynamic_side: self.marks.side(Sign::Dynamic),
            dynamic_padding: self.marks.dynamic_padding(),
            dynamic_ink: Ink::of(&self.marks, Omission::DynamicText),
            hairpin: HairpinStyle::of(&self.marks),
            hairpin_ink: Ink::of(&self.marks, Omission::Hairpin),
            hairpin_side: self.marks.side(Sign::Hairpin),
            ends_hairpin: self.marks.ends_hairpin(),
            texts_over: Vec::new(),
            texts_under: Vec::new(),
        }
    }
}

impl Voice {
    /// What comes at this tick while a note of it goes on; None when nothing does
    pub(super) fn later_at(&self, tick: u32) -> Option<&Later> {
        let (&start, placed) = self.placed.events.range(..tick).next_back()?;
        placed
            .event
            .laters()
            .iter()
            .find(|later| start + later.ticks == tick)
    }
}

impl Engraver {
    /// Those of every voice that has any at this tick; None when the font has no such glyph
    pub(super) fn later_layouts(
        &self,
        lines: LineGroup,
        part: &Part,
        tick: u32,
    ) -> Option<Vec<LaterLayout>> {
        let mut layouts: Vec<LaterLayout> = Vec::new();
        for (index, voice) in part.voices.iter().enumerate() {
            let Some(later) = voice.later_at(tick) else {
                continue;
            };
            let head = self.width(smufl::NOTEHEAD_BLACK)?;
            let scale = scale_of(&later.marks);
            let mut layout = LaterLayout {
                voice: index,
                marks: later.marks.clone(),
                head,
                room: 0.0,
                marks_end: 0.0,
                hairpin_end: None,
                verse_numbers: self.verse_numbers_reach(lines, &later.marks, head)?,
                lyrics_right: 0.0,
                syllables: Vec::new(),
            };
            if let Some(syllables) = self.syllable_room(lines, &later.marks, head)? {
                layout.lyrics_right = syllables.right;
                layout.syllables = syllables.reaches;
            }
            let mut dynamic_end = 0.0;
            if let Some(sign) = LoudnessSign::of(&later.marks) {
                let width = self.loudness_box(lines.space, &sign, scale)?.right;
                let start = head / 2.0 - before_middle(width, later.marks.dynamic_alignment());
                dynamic_end = start + width;
                if sign.has_room() {
                    layout.room = layout.room.max(-start);
                    layout.marks_end = layout.marks_end.max(dynamic_end);
                }
            }
            if let Some(hairpin) = HairpinStyle::of(&later.marks) {
                let is_after_letters = later.marks.has_dynamic();
                let length = self.hairpin_room(lines, &hairpin, scale, is_after_letters)?;
                layout.hairpin_end = Some(dynamic_end + length);
            }
            layouts.push(layout);
        }
        Some(layouts)
    }
}
