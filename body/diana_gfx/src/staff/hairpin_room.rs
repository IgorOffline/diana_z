//! How much room hairpins need, or the words in place of them, beside their notes

use diana_music::Event;

use super::canvas::Canvas;
use super::dynamic::before_middle;
use super::event_box::SmallSign;
use super::hairpin_style::{HairpinStyle, WrittenWord};
use super::line::LineGroup;
use super::loudness_sign::LoudnessSign;
use super::part::Part;
use super::size::scale_of;
use super::text::{TextBox, TextSpace, text};
use crate::{Engraver, smufl};

/// All in staff spaces: between a hairpin and what is beside it
pub(super) const HAIRPIN_GAP: f32 = 0.4;
/// Between a wedge and the letters beside it, where there is room for that
const LETTER_GAP: f32 = 0.95;
const MIN_HAIRPIN: f32 = 1.8;
const MIN_SMALL_HAIRPIN: f32 = 1.2;
/// Words such as cresc. are this much larger than others
const WORD_SCALE: f32 = 1.12;

/// How much farther than the least a wedge of this length, which has letters at so many of its
/// ends, can be from each of them
pub(super) fn gap_to_letters(length: f32, ends: u32, space: f32) -> f32 {
    if ends == 0 {
        return 0.0;
    }
    let spare = (length - MIN_HAIRPIN * space) / ends as f32;
    spare.clamp(0.0, (LETTER_GAP - HAIRPIN_GAP) * space)
}

impl Engraver {
    /// The room that the shortest one needs up to what ends it; `scale` is how large its word is
    pub(super) fn hairpin_room(
        &self,
        lines: LineGroup,
        hairpin: &HairpinStyle,
        scale: f32,
        is_after_letters: bool,
    ) -> Option<f32> {
        let length = match hairpin {
            HairpinStyle::Wedge { .. } => MIN_HAIRPIN * lines.space,
            HairpinStyle::Word { word, .. } => self.hairpin_word(lines, word, scale)?.right,
        };
        let gaps = if is_after_letters { 2.0 } else { 1.0 };
        Some(length + gaps * HAIRPIN_GAP * lines.space)
    }

    /// How far the words of a dynamic at this tick are in front of their note, where the hairpin
    /// before them ends; letters have room of their own there already
    pub(super) fn loudness_reach(&self, lines: LineGroup, part: &Part, tick: u32) -> Option<f32> {
        let mut reach = 0.0_f32;
        for voice in &part.voices {
            let own = voice.placed.events.get(&tick).map(|placed| &placed.event);
            let Some(event) = own.or(voice.later_at(tick).map(|later| &later.marks)) else {
                continue;
            };
            let Some(sign) = LoudnessSign::of(event).filter(|sign| !sign.has_room()) else {
                continue;
            };
            let width = self
                .loudness_box(lines.space, &sign, scale_of(event))?
                .right;
            let before = match event.dynamic_start() {
                Some(start) => -start as f32 / 100.0 * lines.space,
                None => {
                    let middle = self.width(smufl::NOTEHEAD_BLACK)? / 2.0;
                    before_middle(width, event.dynamic_alignment()) - middle
                }
            };
            reach = reach.max(before);
        }
        Some(reach)
    }

    /// How far the hairpin that starts at a grace note reaches from the left of its head, which is
    /// `head` wide, when a dynamic or another hairpin comes right after it at `next`
    pub(super) fn small_hairpin_end(
        &self,
        lines: LineGroup,
        event: &Event,
        head: f32,
        next: Option<&Event>,
    ) -> Option<f32> {
        let Some(hairpin) = HairpinStyle::of(event) else {
            return Some(0.0);
        };
        if next.is_some_and(|next| !next.has_dynamic() && next.hairpin().is_none()) {
            return Some(0.0);
        }
        let mut end = self.small_hairpin_room(lines, &hairpin)?;
        let space = lines.space;
        if let Some(sign) = LoudnessSign::of(event) {
            end += self.letters(space, &sign, head / 2.0, 1.0)?.right + HAIRPIN_GAP * space;
        }
        if let Some(sign) = next.and_then(LoudnessSign::of) {
            end += (-self.letters(space, &sign, head / 2.0, 1.0)?.left).max(0.0);
        }
        Some(end)
    }

    /// The same without what is around it, except for a gap at its end
    fn small_hairpin_room(&self, lines: LineGroup, hairpin: &HairpinStyle) -> Option<f32> {
        let length = match hairpin {
            HairpinStyle::Wedge { .. } => MIN_SMALL_HAIRPIN * lines.space,
            HairpinStyle::Word { word, .. } => self.hairpin_word(lines, word, 1.0)?.right,
        };
        Some(length + HAIRPIN_GAP * lines.space)
    }

    /// How far the words in place of hairpins at these grace notes reach right; None without any
    pub(super) fn small_word_end(
        &self,
        lines: LineGroup,
        signs: &[SmallSign],
    ) -> Option<Option<f32>> {
        let mut end: Option<f32> = None;
        for sign in signs {
            if let Some(hairpin @ HairpinStyle::Word { .. }) = &sign.hairpin {
                let from = match &sign.dynamic {
                    Some(dynamic) => {
                        let letters = self.letters(lines.space, dynamic, sign.center, 1.0)?;
                        letters.right + HAIRPIN_GAP * lines.space
                    }
                    None => sign.left,
                };
                end = Some(from + self.small_hairpin_room(lines, hairpin)?);
            }
        }
        Some(end)
    }

    /// The room of a word that starts at 0
    pub(super) fn hairpin_word(
        &self,
        lines: LineGroup,
        word: &WrittenWord,
        scale: f32,
    ) -> Option<TextBox> {
        self.draw_hairpin_word(&mut Canvas::new(), lines.space, word, (0.0, 0.0), scale)
    }

    /// Draws a word from this place on, in letters that are `scale` times as large as usual
    pub(super) fn draw_hairpin_word(
        &self,
        canvas: &mut Canvas,
        staff_space: f32,
        word: &WrittenWord,
        (x, y): (f32, f32),
        scale: f32,
    ) -> Option<TextBox> {
        let space = scale * WORD_SCALE * staff_space;
        if word.text.is_empty() {
            let font = self.fonts.italic_text.as_ref();
            return text(canvas, font, word.word.text(), x, y, space);
        }
        self.parts(canvas, &word.text, x, y, TextSpace::new(space))
    }
}
