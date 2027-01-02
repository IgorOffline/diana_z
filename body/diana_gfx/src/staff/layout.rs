//! Where the heads and accidentals of a note or chord go, worked out before any of it is drawn

use std::slice;

use super::dynamic::before_middle;
use super::ink::Ink;
use super::loudness_sign::LoudnessSign;
use diana_music::{
    Event, HeadShape, HeadSide, Omission, Pedal, Pitch, ShownAccidental, Side, Technique,
    TremoloPlace,
};

use super::accidental::AccidentalMemory;
use super::arpeggio::{ArpeggioPlace, schleifer_room};
use super::beam::STEM_THICKNESS;
use super::bend::BEND_ROOM;
use super::beside::BesideGroup;
use super::canvas::Canvas;
use super::chord_name::LabelReach;
use super::grace::GraceLayout;
use super::hairpin_style::HairpinStyle;
use super::line::{LineGroup, Reading, staff_position};
use super::lyrics::SyllableReach;
use super::note::{Spot, dot_positions};
use super::other_pedal::{PedalMove, PedalReach};
use super::outer_mark::OuterMark;
use super::outer_mark::fermata_reach;
use super::pedal::pedal_glyphs;
use super::placed::PlacedEvent;
use super::rest::rest_position;
use super::size::scale_of;
use super::slide::SLIDE_ROOM;
use super::stem_side::has_stems_up;
use super::tie::OPEN_TIE_ROOM;
use super::trill_head::{TrillHead, trill_sign};
use super::voice::lower_voice_dots;
use crate::{Engraver, smufl};

/// Between the first head of a tremolo and the second note, for the beams, in staff spaces
const TREMOLO_ROOM: f32 = 1.8;
/// The same between whole notes, whose beams stay away from their heads
const WHOLE_TREMOLO_ROOM: f32 = 3.0;
/// Between an accidental and what is to the right of it, in staff spaces
const ACCIDENTAL_GAP: f32 = 0.2;
const PARENTHESIS_GAP: f32 = 0.15;
/// Between a natural and the accidental after it
pub(super) const NATURAL_GAP: f32 = 0.1;
/// Accidentals this many staff positions apart fit above each other
pub(super) const ACCIDENTAL_HEIGHT: i32 = 6;

pub(super) struct HeadGroup {
    pub(super) heads: Vec<Head>,
    /// Those in front of the heads
    pub(super) signs: Vec<Sign>,
    /// Those over or under the staff
    pub(super) outside: Vec<OuterMark>,
    /// How far the heads and the signs reach to the left of its column
    pub(super) room: f32,
}

/// One event of a part, ready to be drawn
pub(super) struct Layout {
    pub(super) placed: PlacedEvent,
    /// From the lowest to the highest: one for a note, more for a chord, none for a rest
    pub(super) heads: Vec<Head>,
    pub(super) signs: Vec<Sign>,
    /// Those over or under the staff in place of in front of the heads
    pub(super) outside: Vec<OuterMark>,
    pub(super) stem_up: bool,
    /// From the column to the note, with its stem: 0 unless it makes room for another voice
    pub(super) x: f32,
    /// How far a rest is over the middle line, in staff positions: below 0 it is under it
    pub(super) rest_position: i32,
    /// The staff positions of its dots, and how far to the right of the note they may start
    pub(super) dots: Vec<i32>,
    pub(super) dots_left: f32,
    /// The fingers, strings and letters in front of its accidentals, and those after its dots
    pub(super) before: BesideGroup,
    pub(super) after: BesideGroup,
    /// How far its heads reach to the right, with their dots, parentheses and flag
    pub(super) heads_end: f32,
    /// The second note of a trill that starts here; None without one
    pub(super) trill_head: Option<TrillHead>,
    /// How far its heads, its accidentals and the fingers in front reach to the left of its column
    pub(super) reach: f32,
    /// None when no grace notes are in front of it, or until these have their places
    pub(super) grace: Option<GraceLayout>,
    /// None without one, or in front of a rest
    pub(super) arpeggio: Option<ArpeggioPlace>,
    /// Between these, those of the other voices included, and its arpeggio or its open ties from
    /// before: 0 unless those of another voice are there
    pub(super) front_gap: f32,
    /// The same with its arpeggio and its ties from before: the grace notes stand in front of it
    pub(super) front: f32,
    /// The same with its grace notes, and with what is under it
    pub(super) room: f32,
    /// How far its dynamic, its techniques, its tremolo, its slide, its fermata and the signs of
    /// the right pedal reach to the right of its column; 0 without them
    pub(super) marks_end: f32,
    /// How far the shortest hairpin after it reaches that way, or its word; None without any
    pub(super) hairpin_end: Option<f32>,
    /// The room of the sign of the middle pedal; None without one
    pub(super) sostenuto: Option<PedalReach>,
    /// How far the numbers of verses reach to the left; None without any
    pub(super) verse_numbers: Option<f32>,
    /// How far its syllables reach to the right, with those it holds on
    pub(super) lyrics_right: f32,
    pub(super) syllables: Vec<SyllableReach>,
    pub(super) labels: Vec<LabelReach>,
}

pub(super) struct Head {
    pub(super) pitch: Pitch,
    pub(super) shape: HeadShape,
    /// When it is hidden, its stem and ledger lines are still there
    pub(super) ink: Ink,
    /// Whether a head of another voice is drawn for it, together with the dots of that one
    pub(super) is_merged: bool,
    pub(super) position: i32,
    /// From its column: 0, unless the head is on the other side of the stem,
    /// because the one next to it is only a step away
    pub(super) x: f32,
}

pub(super) struct Sign {
    pub(super) glyph: char,
    pub(super) has_natural: bool,
    pub(super) has_parentheses: bool,
    /// Smaller than 1 in front of a small note
    pub(super) scale: f32,
    pub(super) ink: Ink,
    pub(super) position: i32,
    /// From its column, so below 0; with parentheses it is where the left one starts
    pub(super) x: f32,
}

impl Engraver {
    /// Everything but its grace notes, which come before it, so that an accidental of theirs holds
    /// for it too; None when the font has no such glyph
    pub(super) fn layout(
        &self,
        lines: LineGroup,
        mut placed: PlacedEvent,
        written: &mut AccidentalMemory,
    ) -> Option<Layout> {
        if !placed.event.held_frets().is_empty() {
            let event = &placed.event;
            let starts_line_after = event.slides() || !event.slur_starts().is_empty();
            let is_shown = starts_line_after || written.starts_line();
            placed.event = placed.event.with_held_frets(is_shown);
        }
        let reading = placed.reading;
        let stem_up = match placed.beam {
            Some(role) => role.stem_up,
            None => has_stems_up(
                slice::from_ref(&placed.event),
                slice::from_ref(&reading),
                lines.middle_position(),
            ),
        };
        let scale = scale_of(&placed.event);
        let head = self.head_width(&placed.event)?;
        let before = written.clone();
        let HeadGroup {
            heads,
            signs,
            outside,
            mut room,
        } = self.heads_and_signs(
            lines,
            &placed.event,
            reading,
            stem_up,
            &placed.tied_in,
            written,
        )?;
        let trill = trill_sign(&placed.event, reading, &before, written);
        let before_heads = self.beside(lines, &placed.event, &heads, HeadSide::Left, room)?;
        room = room.max(before_heads.end);
        let reach = room;
        room += scale * schleifer_room(&placed.event) * lines.space;
        let arpeggio = ArpeggioPlace::of(&placed.event, &heads, scale);
        if let Some(place) = arpeggio {
            room += place.room() * lines.space;
        }
        // The second half of a tie from the line before goes in front of the accidentals too
        let has_half_tie = written.starts_line() && !placed.tied_in.is_empty();
        if has_half_tie && !signs.is_empty() {
            room += OPEN_TIE_ROOM * lines.space;
        }
        if placed.event.has_open_tie_before() {
            room += OPEN_TIE_ROOM * lines.space;
        }
        let front = room;
        let mut marks_end = 0.0;
        // A dynamic is centered under the head or rest, and so are the signs of the pedal
        let over = if placed.event.is_rest() {
            self.rest_width(lines, &placed.event)?
        } else {
            head
        };
        let mut dynamic_end = 0.0;
        if let Some(sign) = LoudnessSign::of(&placed.event) {
            let width = self.loudness_box(lines.space, &sign, scale)?.right;
            let start = over / 2.0 - before_middle(width, placed.event.dynamic_alignment());
            dynamic_end = start + width;
            if sign.has_room() {
                room = room.max(-start);
                marks_end = dynamic_end;
            }
        }
        let mut hairpin_end: Option<f32> = None;
        if let Some(hairpin) = HairpinStyle::of(&placed.event) {
            let is_after_letters = placed.event.has_dynamic();
            let length = self.hairpin_room(lines, &hairpin, scale, is_after_letters)?;
            hairpin_end = Some(dynamic_end + length);
        }
        let pedal = pedal_glyphs(&placed.event);
        if !pedal.is_empty() {
            let width = self.pedal_width(lines, &pedal)?;
            let before = match placed.event.pedal_alignment(Pedal::Sustain) {
                Some(alignment) => before_middle(width, alignment),
                None => (width - over) / 2.0,
            };
            room = room.max(before);
            marks_end = marks_end.max(width - before);
        }
        let sostenuto = match PedalMove::of(&placed.event, Pedal::Sostenuto) {
            Some(moves) => Some(self.sostenuto_reach(lines, moves, over)?),
            None => None,
        };
        if let Some(tremolo) = smufl::tremolo(placed.event.tremolo_lines())
            && placed.event.length().duration.has_stem()
        {
            let bounds = self.outline(tremolo)?.bounds;
            let half_width = (bounds.x_max - bounds.x_min) / 2.0;
            if stem_up {
                marks_end = marks_end.max(head + half_width);
            } else {
                room = room.max(half_width);
            }
        }
        if placed.event.tremolo_place() == Some(TremoloPlace::Start) {
            let room = if placed.event.length().duration.has_stem() {
                TREMOLO_ROOM
            } else {
                WHOLE_TREMOLO_ROOM
            };
            marks_end = marks_end.max(head + room * lines.space);
        }
        let mut heads_end = 0.0_f32;
        for each in &heads {
            heads_end = heads_end.max(each.x + head);
        }
        let mut letters_start = heads_end;
        let dots_end = self.dots_end(lines, &placed.event, heads_end);
        for pair in self.parentheses(lines, &placed.event, (&heads, &signs), over, dots_end)? {
            letters_start = letters_start.max(pair.end);
        }
        letters_start = letters_start.max(dots_end.unwrap_or(0.0));
        let flag_width = self.flag_width(&placed, stem_up)?;
        if stem_up && flag_width > 0.0 {
            letters_start = letters_start.max(head + flag_width);
        }
        let after = self.beside(lines, &placed.event, &heads, HeadSide::Right, letters_start)?;
        let mut signs_end = after.end;
        let mut trill_head: Option<TrillHead> = None;
        if let Some((position, glyph)) = trill {
            let from = letters_start.max(after.end);
            let trill = self.trill_head(lines, position, glyph, from, scale)?;
            signs_end = trill.end();
            trill_head = Some(trill);
        }
        marks_end = marks_end.max(signs_end);
        if has_line_after(&placed.event) {
            let mut end = head;
            for each in &heads {
                end = end.max(each.x + head);
            }
            end = self.dots_end(lines, &placed.event, end).unwrap_or(end);
            // A curve up starts after a flag that hangs down at its height
            if placed.event.bend_after().is_some_and(|steps| steps > 0)
                && stem_up
                && flag_width > 0.0
            {
                end = end.max(head + flag_width);
            }
            end = end.max(signs_end);
            let room = if placed.event.slides() {
                SLIDE_ROOM.max(OPEN_TIE_ROOM)
            } else if placed.event.bend_after().is_some() {
                BEND_ROOM
            } else {
                OPEN_TIE_ROOM
            };
            marks_end = marks_end.max(end + room * lines.space);
        }
        for &technique in placed.event.techniques() {
            if technique == Technique::Schleifer {
                continue;
            }
            // So that those of fast notes can stand side by side
            marks_end = marks_end.max(scale * self.technique_width(lines, technique)?);
        }
        if let Some(fermata) = placed.event.fermata() {
            // As much as another one after it needs, so that the two can stand side by side
            marks_end = marks_end.max(2.0 * scale * fermata_reach(fermata) * lines.space);
        }
        let mut lyrics_right = 0.0_f32;
        let mut syllable_reaches: Vec<SyllableReach> = Vec::new();
        if !placed.event.held_verses().is_empty() {
            lyrics_right = over;
        }
        // The syllables of lyrics are centered under it
        if let Some(syllables) = self.syllable_room(lines, &placed.event, over)? {
            lyrics_right = lyrics_right.max(syllables.right);
            syllable_reaches = syllables.reaches;
        }
        let verse_numbers = self.verse_numbers_reach(lines, &placed.event, over)?;
        if placed.event.has_room_for_words() {
            for words in [placed.event.texts_over(), placed.event.texts_under()] {
                for parts in words {
                    marks_end = marks_end.max(self.words_width(lines, parts, scale)?);
                }
            }
        }
        let labels = self.label_reaches(lines, &placed.event)?;
        let mut dots_left = 0.0_f32;
        for each in &heads {
            dots_left = dots_left.max(each.x + head);
        }
        let widest = if heads.is_empty() { over } else { dots_left };
        let dots_end = self.dots_end(lines, &placed.event, widest);
        for pair in self.parentheses(lines, &placed.event, (&heads, &signs), over, dots_end)? {
            marks_end = marks_end.max(pair.end);
        }
        Some(Layout {
            x: 0.0,
            rest_position: rest_position(lines, &placed),
            dots: if dots_side(&placed) == Some(Side::Below) {
                lower_voice_dots(&heads)
            } else {
                dot_positions(&heads)
            },
            dots_left,
            before: before_heads,
            after,
            heads_end: letters_start,
            trill_head,
            front_gap: 0.0,
            arpeggio,
            reach,
            placed,
            heads,
            signs,
            outside,
            grace: None,
            stem_up,
            front,
            room,
            marks_end,
            hairpin_end,
            sostenuto,
            verse_numbers,
            lyrics_right,
            syllables: syllable_reaches,
            labels,
        })
    }

    /// How wide its flag is; 0 without one
    fn flag_width(&self, placed: &PlacedEvent, stem_up: bool) -> Option<f32> {
        let event = &placed.event;
        if placed.beam.is_some() || event.omits(Omission::Flag) {
            return Some(0.0);
        }
        match smufl::flag(event.length().duration, stem_up) {
            Some(flag) => Some(scale_of(event) * self.width(flag)?),
            None => Some(0.0),
        }
    }

    /// The heads on its stem, with their accidentals; `tied_in` are the pitches a tie holds on
    pub(super) fn heads_and_signs(
        &self,
        lines: LineGroup,
        event: &Event,
        reading: Reading,
        stem_up: bool,
        tied_in: &[Pitch],
        written: &mut AccidentalMemory,
    ) -> Option<HeadGroup> {
        let mut pitches: Vec<Pitch> = event.pitches().to_vec();
        pitches.sort_by_key(|pitch| {
            (
                staff_position(reading, *pitch),
                pitch.accidental.quarter_tones(),
            )
        });
        let head = self.head_width(event)?;
        let heads = heads(
            event,
            reading,
            &pitches,
            stem_up,
            head - STEM_THICKNESS * lines.space,
        );
        let mut left = 0.0_f32;
        for head in &heads {
            left = left.max(-head.x);
        }
        let mut signs: Vec<Sign> = Vec::new();
        let mut outside: Vec<OuterMark> = Vec::new();
        let mut seen: Vec<Pitch> = Vec::new();
        for &pitch in &pitches {
            // Later notes go by those that can be seen
            if event.head_shape(pitch) == HeadShape::Slash {
                continue;
            }
            let shown = shown_accidental(event, pitch);
            let is_tied_in = tied_in.contains(&pitch);
            seen.push(pitch);
            if reading.has_pitches()
                && let Some(sign) = written.next(pitch, is_tied_in, shown.is_some())
            {
                if event.has_accidentals_outside() {
                    outside.push(OuterMark::Accidental {
                        glyph: sign.glyph,
                        has_natural: sign.has_natural,
                    });
                    continue;
                }
                let has_parentheses =
                    sign.has_parentheses || shown.is_some_and(|shown| shown.has_parentheses);
                if event.omits(Omission::Accidental) && !has_parentheses {
                    continue;
                }
                signs.push(Sign {
                    glyph: sign.glyph,
                    has_natural: sign.has_natural,
                    has_parentheses,
                    scale: scale_of(event),
                    // Those in parentheses are signs of another kind
                    ink: if has_parentheses {
                        Ink::PLAIN
                    } else {
                        Ink::of(event, Omission::Accidental)
                    },
                    position: staff_position(reading, pitch),
                    x: 0.0,
                });
            }
        }
        written.hear(&seen, tied_in, event.ticks());
        let room = self.place_signs(lines, &mut signs, left)?;
        let room = room.max(self.parentheses_reach(lines, event, &heads, &signs)?);
        Some(HeadGroup {
            heads,
            signs,
            outside,
            room,
        })
    }

    /// Puts the accidentals in columns to the left of the heads, which reach `left` that way:
    /// each one, from the highest down, in the nearest column where it does not touch another;
    /// returns how far they reach
    pub(super) fn place_signs(
        &self,
        lines: LineGroup,
        signs: &mut [Sign],
        left: f32,
    ) -> Option<f32> {
        let gap = ACCIDENTAL_GAP * lines.space;
        let mut reach = left;
        let mut waiting: Vec<usize> = (0..signs.len()).rev().collect();
        while !waiting.is_empty() {
            let mut column: Vec<usize> = Vec::new();
            let mut others: Vec<usize> = Vec::new();
            let mut width = 0.0_f32;
            for index in waiting {
                let fits = match column.last() {
                    Some(&above) => {
                        signs[above].position - signs[index].position >= ACCIDENTAL_HEIGHT
                    }
                    None => true,
                };
                if fits {
                    column.push(index);
                    width = width.max(self.sign_width(lines, &signs[index])?);
                } else {
                    others.push(index);
                }
            }
            for index in column {
                signs[index].x = -(reach + gap + self.sign_width(lines, &signs[index])?);
            }
            reach += gap + width;
            waiting = others;
        }
        Some(reach)
    }

    fn sign_width(&self, lines: LineGroup, sign: &Sign) -> Option<f32> {
        let mut width = self.width(sign.glyph)?;
        if sign.has_natural {
            width += self.width(smufl::NATURAL)? + NATURAL_GAP * lines.space;
        }
        if sign.has_parentheses {
            width += self.width(smufl::LEFT_PARENTHESIS)? + self.width(smufl::RIGHT_PARENTHESIS)?;
            width += 2.0 * PARENTHESIS_GAP * lines.space;
        }
        Some(sign.scale * width)
    }

    /// Draws an accidental, with any natural and parentheses, for a head in the column at `at`
    pub(super) fn draw_sign(
        &self,
        canvas: &mut Canvas,
        lines: LineGroup,
        sign: &Sign,
        at: Spot,
        scale: f32,
    ) -> Option<()> {
        let mut x = at.x + scale * sign.x;
        let scale = scale * sign.scale;
        let y = lines.y(at.staff, sign.position);
        let gap = PARENTHESIS_GAP * lines.space;
        if sign.ink.is_hidden {
            return Some(());
        }
        let before = canvas.dip_unless_hidden(sign.ink);
        if sign.has_parentheses {
            canvas.scaled_glyph(self, smufl::LEFT_PARENTHESIS, x, y, scale)?;
            x += scale * (self.width(smufl::LEFT_PARENTHESIS)? + gap);
        }
        if sign.has_natural {
            canvas.scaled_glyph(self, smufl::NATURAL, x, y, scale)?;
            x += scale * (self.width(smufl::NATURAL)? + NATURAL_GAP * lines.space);
        }
        canvas.scaled_glyph(self, sign.glyph, x, y, scale)?;
        if sign.has_parentheses {
            x += scale * (self.width(sign.glyph)? + gap);
            canvas.scaled_glyph(self, smufl::RIGHT_PARENTHESIS, x, y, scale)?;
        }
        canvas.dip(before);
        Some(())
    }
}

/// The side of the dots of notes on lines, by a sign of the event itself or by its voice
pub(super) fn dots_side(placed: &PlacedEvent) -> Option<Side> {
    placed.event.side(diana_music::Sign::Dots).or(placed.side)
}

/// Whether something goes on after its heads and dots, for which there must be room
pub(super) fn has_line_after(event: &Event) -> bool {
    event.slides() || event.has_open_tie_after() || event.bend_after().is_some()
}

fn shown_accidental(event: &Event, pitch: Pitch) -> Option<ShownAccidental> {
    let mut all = event.shown_accidentals().iter().copied();
    all.find(|shown| event.pitches()[shown.note] == pitch)
}

/// The heads on their side of the stem, which is the left of one that goes up and the right of
/// one that goes down; of two heads a step apart, the one nearer to the stem's end is moved
/// across it, by `across`
fn heads(
    event: &Event,
    reading: Reading,
    pitches: &[Pitch],
    stem_up: bool,
    across: f32,
) -> Vec<Head> {
    let mut heads: Vec<Head> = Vec::new();
    for &pitch in pitches {
        heads.push(Head {
            is_merged: false,
            pitch,
            shape: event.head_shape(pitch),
            ink: Ink {
                is_hidden: event.hides_head(pitch) || event.omits(Omission::NoteHead),
                color: event.head_color(pitch),
                offset: event.offset(Omission::NoteHead),
                ..Ink::PLAIN
            },
            position: staff_position(reading, pitch),
            x: 0.0,
        });
    }
    // From where the stem begins to its end
    if !stem_up {
        heads.reverse();
    }
    for index in 1..heads.len() {
        let is_next_to = (heads[index].position - heads[index - 1].position).abs() <= 1;
        if is_next_to && heads[index - 1].x == 0.0 {
            heads[index].x = if stem_up { across } else { -across };
        }
    }
    if !stem_up {
        heads.reverse();
    }
    heads
}
