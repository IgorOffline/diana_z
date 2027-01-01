//! How much room hairpins need, or the words in place of them, beside their notes

use diana_music::{Event, HairpinWord};

use super::canvas::Canvas;
use super::event_box::SmallSign;
use super::hairpin_style::HairpinStyle;
use super::line::LineGroup;
use super::text::{TextBox, text};
use crate::Engraver;

/// All in staff spaces: between a hairpin and what is beside it
pub(super) const HAIRPIN_GAP: f32 = 0.4;
/// Between a wedge and the letters beside it, where there is room for that
const LETTER_GAP: f32 = 0.95;
const MIN_HAIRPIN: f32 = 1.8;
const MIN_SMALL_HAIRPIN: f32 = 1.2;
/// Words such as cresc. are this much larger than others
pub(super) const WORD_SCALE: f32 = 1.12;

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
        hairpin: HairpinStyle,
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
        if next.is_some_and(|next| next.dynamic().is_none() && next.hairpin().is_none()) {
            return Some(0.0);
        }
        let mut end = self.small_hairpin_room(lines, hairpin)?;
        if let Some(dynamic) = event.dynamic() {
            end += self.letters(dynamic, head / 2.0, 1.0)?.right + HAIRPIN_GAP * lines.space;
        }
        if let Some(dynamic) = next.and_then(Event::dynamic) {
            end += (-self.letters(dynamic, head / 2.0, 1.0)?.left).max(0.0);
        }
        Some(end)
    }

    /// The same without what is around it, but for a gap at its end
    fn small_hairpin_room(&self, lines: LineGroup, hairpin: HairpinStyle) -> Option<f32> {
        let length = match hairpin {
            HairpinStyle::Wedge { .. } => MIN_SMALL_HAIRPIN * lines.space,
            HairpinStyle::Word { word, .. } => self.hairpin_word(lines, word, 1.0)?.right,
        };
        Some(length + HAIRPIN_GAP * lines.space)
    }

    /// How far the words in place of hairpins at these grace notes reach to the right; None without
    /// any
    pub(super) fn small_word_end(
        &self,
        lines: LineGroup,
        signs: &[SmallSign],
    ) -> Option<Option<f32>> {
        let mut end: Option<f32> = None;
        for sign in signs {
            if let Some(hairpin @ HairpinStyle::Word { .. }) = sign.hairpin {
                let from = match sign.dynamic {
                    Some(dynamic) => {
                        self.letters(dynamic, sign.center, 1.0)?.right + HAIRPIN_GAP * lines.space
                    }
                    None => sign.left,
                };
                end = Some(from + self.small_hairpin_room(lines, hairpin)?);
            }
        }
        Some(end)
    }

    pub(super) fn hairpin_word(
        &self,
        lines: LineGroup,
        word: HairpinWord,
        scale: f32,
    ) -> Option<TextBox> {
        let font = self.fonts.italic_text.as_ref();
        let space = scale * WORD_SCALE * lines.space;
        text(&mut Canvas::new(), font, word.text(), 0.0, 0.0, space)
    }
}
