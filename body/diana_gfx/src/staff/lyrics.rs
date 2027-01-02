//! The lyrics under and over a staff: a line of syllables for each verse, with a hyphen between two
//! of one word, and a line under the notes that a syllable is held for

use diana_music::{
    Event, LyricsPlace, LyricsSide, Score, Syllable, SyllableEnd, TextPart, VerseNumber,
};

use super::canvas::Canvas;
use super::event_box::{ChangeBox, EventBox, highest, lowest};
use super::line::LineGroup;
use super::part::Part;
use super::place::LowerStaff;
use super::placed::PlacedEvent;
use super::system::System;
use super::text::{TextBox, TextSpace, text};
use crate::Engraver;

/// All in staff spaces: between the lyrics and the staff with all that is around it, and from one
/// verse to the next
const CLEARANCE: f32 = 0.8;
const VERSE_HEIGHT: f32 = 2.6;
/// From the middle of a staff to the line that lyrics over it stand on, when they belong to it and
/// not to the staff over them
const LOWER_DISTANCE: f32 = 5.5;
/// How far a tall letter reaches over the line it stands on, and a p under it
const ASCENT: f32 = 1.8;
const DESCENT: f32 = 0.5;
const LETTER_SCALE: f32 = 1.12;
/// Between two words, and between two syllables of one word, at least
const WORD_GAP: f32 = 0.45;
const SYLLABLE_GAP: f32 = 0.1;
/// How long a hyphen is, and the shortest one: where there is no room for that, there is none
const HYPHEN_LENGTH: f32 = 0.6;
const SHORTEST_HYPHEN: f32 = 0.3;
const HYPHEN_HEIGHT: f32 = 0.5;
/// Between a syllable and a hyphen after it, at least
const HYPHEN_GAP: f32 = 0.06;
/// Between a line from the system before and the first note
const GAP: f32 = 0.25;
/// Between a line after a syllable and what is beside it
const LINE_GAP: f32 = 0.08;
/// How long such a line is at least, if there is room for it
const LEAST_LINE: f32 = 1.42;
/// Between the number of a verse and its syllable
const NUMBER_GAP: f32 = 1.0;
const HYPHEN_THICKNESS: f32 = 0.12;
const LINE_THICKNESS: f32 = 0.08;

pub(super) struct SyllableRoom {
    /// How far the longest one reaches to the right, with the gap after a word
    pub(super) right: f32,
    /// One for each verse
    pub(super) reaches: Vec<SyllableReach>,
}

/// How much room one syllable needs at its note; those of other verses are in lines of their own
pub(super) struct SyllableReach {
    pub(super) verse: usize,
    /// How far it reaches to the left; below 0 when it starts after the left end of the head
    pub(super) left: f32,
    /// The same to the right, with the least gap after it
    pub(super) right: f32,
}

/// Syllables that come while a note goes on, or at a rest for a whole bar
#[derive(Clone)]
pub(super) struct SungBox {
    /// Where the head of a note would be
    left: f32,
    right: f32,
    syllables: Vec<Syllable>,
    verse_numbers: Vec<VerseNumber>,
    held_verses: Vec<usize>,
    /// The verses that are held over what comes after it; None when that is up to the note that
    /// goes on here
    held_after: Option<Vec<usize>>,
}

impl SungBox {
    /// Those that come later than their event, at `x` under a head as wide as `head`; None
    /// without any
    pub(super) fn later(event: &Event, x: f32, head: f32) -> Option<SungBox> {
        let is_empty = event.syllables().is_empty()
            && event.verse_numbers().is_empty()
            && event.held_verses().is_empty();
        if is_empty {
            return None;
        }
        Some(SungBox::new(event, x, head, None))
    }

    pub(super) fn of_bar_rest(rest: &PlacedEvent, x: f32, head: f32) -> SungBox {
        SungBox::new(&rest.event, x, head, Some(rest.held_after.clone()))
    }

    fn new(event: &Event, x: f32, head: f32, held_after: Option<Vec<usize>>) -> SungBox {
        SungBox {
            left: x,
            right: x + head,
            syllables: event.syllables().to_vec(),
            verse_numbers: event.verse_numbers().to_vec(),
            held_verses: event.held_verses().to_vec(),
            held_after,
        }
    }

    fn has(&self, verse: usize) -> bool {
        syllable_of(&self.syllables, verse).is_some()
            || number_of(&self.verse_numbers, verse).is_some()
            || self.held_verses.contains(&verse)
            || self.is_held_after(verse)
    }

    fn is_held_after(&self, verse: usize) -> bool {
        match &self.held_after {
            Some(verses) => verses.contains(&verse),
            None => false,
        }
    }
}

/// A place with something of one verse
struct Spot<'a> {
    left: f32,
    right: f32,
    syllable: Option<&'a Syllable>,
    number: Option<&'a VerseNumber>,
    /// Whether the syllable before it is held over it
    is_held: bool,
    /// The same for what comes after it, also in the next system
    is_held_after: bool,
    /// Where the line under the notes that the syllable is held for ends; None without one
    held_to: Option<f32>,
}

/// A syllable where it is drawn, from the number in front of it if it has one
struct Drawn {
    left: f32,
    right: f32,
    end: SyllableEnd,
    /// See [`Spot::held_to`]
    held_to: Option<f32>,
}

struct Verse<'a> {
    spots: Vec<Spot<'a>>,
    /// Where a line under the first notes starts and ends, for a syllable of the system before
    held_from_before: Option<(f32, f32)>,
    /// How far its letters reach over the line they stand on, and under it
    ascent: f32,
    descent: f32,
}

/// The letters of lyrics are larger than those of other words
fn letter_space(space: f32) -> TextSpace {
    TextSpace {
        staff_space: space,
        ..TextSpace::new(LETTER_SCALE * space)
    }
}

/// How much of a syllable with this width is in front of its note, whose head is as wide as `head`
fn before_head(syllable: &Syllable, width: f32, head: f32) -> f32 {
    (width - head) * (1.0 + syllable.place as f32 / 100.0) / 2.0
}

impl Engraver {
    fn syllable_size(&self, lines: LineGroup, parts: &[TextPart]) -> Option<TextBox> {
        let measure = letter_space(lines.space);
        self.parts(&mut Canvas::new(), parts, 0.0, 0.0, measure)
    }

    /// The room of the syllables that are centered under this event, whose head or rest is as wide
    /// as `head`; None without any
    pub(super) fn syllable_room(
        &self,
        lines: LineGroup,
        event: &Event,
        head: f32,
    ) -> Option<Option<SyllableRoom>> {
        let mut all: Option<SyllableRoom> = None;
        for syllable in event.syllables() {
            let width = self.syllable_size(lines, &syllable.parts)?.right;
            let after = match syllable.end {
                SyllableEnd::Hyphen => SYLLABLE_GAP,
                _ => WORD_GAP,
            };
            let front = before_head(syllable, width, head);
            let end = width - front;
            let room = all.get_or_insert(SyllableRoom {
                right: 0.0,
                reaches: Vec::new(),
            });
            room.right = room.right.max(end + WORD_GAP * lines.space);
            room.reaches.push(SyllableReach {
                verse: syllable.verse,
                left: front,
                right: end + after * lines.space,
            });
        }
        Some(all)
    }

    /// How far the numbers of verses reach to the left of this event, whose head or rest is as wide
    /// as `head`; None without any
    pub(super) fn verse_numbers_reach(
        &self,
        lines: LineGroup,
        event: &Event,
        head: f32,
    ) -> Option<Option<f32>> {
        let mut reach: Option<f32> = None;
        for number in event.verse_numbers() {
            let mut own = self.verse_number_width(lines, &number.text)?;
            for syllable in event.syllables() {
                if syllable.verse == number.verse {
                    let width = self.syllable_size(lines, &syllable.parts)?.right;
                    own += before_head(syllable, width, head);
                }
            }
            reach = Some(reach.map_or(own, |other| other.max(own)));
        }
        Some(reach)
    }

    /// With the gap after it
    fn verse_number_width(&self, lines: LineGroup, number: &str) -> Option<f32> {
        let font = self.fonts.bold_text.as_ref();
        let size = text(&mut Canvas::new(), font, number, 0.0, 0.0, lines.space)?;
        Some(size.right + NUMBER_GAP * lines.space)
    }

    /// Draws the lyrics of the staff at this place, under and over all that is there in this system
    /// up to `end`, and adds their room to `room`
    pub(super) fn lyrics(
        &self,
        canvas: &mut Canvas,
        system: &System,
        (index, part): (usize, &Part),
        room: &mut Vec<ChangeBox>,
        end: f32,
    ) -> Option<()> {
        let Some((first, last)) = verses(part) else {
            return Some(());
        };
        let lines = system.lines_of(index);
        let staff = system.staves[index];
        let space = lines.space;
        let mut over: Vec<Verse> = Vec::new();
        let mut under: Vec<Verse> = Vec::new();
        let mut sides: Vec<Option<LyricsSide>> = Vec::new();
        for number in first.min(part.verses_over)..=last {
            let verse = self.verse(lines, part, number, end)?;
            if number >= part.verses_over {
                under.push(verse);
                let mut places = part.lyrics_places.iter();
                let place = places.find(|place| place.verse == number);
                sides.push(place.map(|place| place.side));
            } else if number >= first {
                over.push(verse);
            }
        }
        if !under.is_empty() {
            let mut edge = staff.min(lowest(&[], room, 0.0, end));
            for voice in &part.voices {
                edge = edge.min(lowest(&voice.boxes, &[], 0.0, end));
            }
            let high = edge - CLEARANCE * space;
            let mut base = high - under[0].ascent;
            let mut bases: Vec<f32> = Vec::new();
            for (place, verse) in under.iter().enumerate() {
                if place > 0 {
                    base -= skip(lines, &under[place - 1], verse);
                }
                bases.push(base);
            }
            let descent = under[under.len() - 1].descent;
            if let Some(lower) = system.lower_staves[index] {
                let middle = staff + lines.height() / 2.0;
                move_down(&mut bases, &sides, middle, &lower, descent, space);
            }
            for (verse, &base) in under.iter().zip(&bases) {
                self.draw_verse(canvas, lines, verse, base, end)?;
            }
            let low = bases[bases.len() - 1] - descent;
            room.push(ChangeBox {
                left: 0.0,
                right: end,
                low,
                high,
            });
        }
        if !over.is_empty() {
            let mut edge = (staff + lines.height()).max(highest(&[], room, 0.0, end));
            for voice in &part.voices {
                edge = edge.max(highest(&voice.boxes, &[], 0.0, end));
            }
            let low = edge + CLEARANCE * space;
            // From the one next to the staff up
            let mut base = low + over[over.len() - 1].descent;
            for (place, verse) in over.iter().enumerate().rev() {
                if place + 1 < over.len() {
                    base += skip(lines, verse, &over[place + 1]);
                }
                self.draw_verse(canvas, lines, verse, base, end)?;
            }
            room.push(ChangeBox {
                left: 0.0,
                right: end,
                low,
                high: base + over[0].ascent,
            });
        }
        Some(())
    }

    /// All that this system has of a verse, up to `end`, from left to right
    fn verse<'a>(
        &self,
        lines: LineGroup,
        part: &'a Part,
        index: usize,
        end: f32,
    ) -> Option<Verse<'a>> {
        let mut spots: Vec<Spot> = Vec::new();
        // Each verse is sung by one voice
        if let Some(voice) = part.voices.iter().find(|each| sings(&each.boxes, index)) {
            for event in &voice.boxes {
                // Those of a rest for a whole bar are where the bar starts, see `SungBox`
                if event.fills_bar {
                    continue;
                }
                spots.push(Spot {
                    left: event.head_left,
                    right: event.head_right,
                    syllable: syllable_of(&event.syllables, index),
                    number: number_of(&event.verse_numbers, index),
                    is_held: event.held_verses.contains(&index),
                    is_held_after: event.held_after.contains(&index),
                    held_to: None,
                });
            }
        }
        for sung in &part.sung {
            if sung.has(index) {
                let held_after = match &sung.held_after {
                    Some(held_after) => held_after.contains(&index),
                    None => is_held_after(&spots, sung.left),
                };
                spots.push(Spot {
                    left: sung.left,
                    right: sung.right,
                    syllable: syllable_of(&sung.syllables, index),
                    number: number_of(&sung.verse_numbers, index),
                    is_held: sung.held_verses.contains(&index),
                    is_held_after: held_after,
                    held_to: None,
                });
            }
        }
        spots.sort_by(|one, other| one.left.total_cmp(&other.left));
        for place in 0..spots.len() {
            spots[place].held_to = held_to(&spots[place..], end);
        }
        let mut held_from_before: Option<(f32, f32)> = None;
        if let Some(first) = spots.first()
            && first.is_held
        {
            let to = first.held_to.unwrap_or(first.right);
            held_from_before = Some((first.left - GAP * lines.space, to));
        }
        spots.retain(|spot| spot.syllable.is_some() || spot.number.is_some());
        let mut ascent = ASCENT * lines.space;
        let mut descent = DESCENT * lines.space;
        for spot in &spots {
            if let Some(syllable) = spot.syllable {
                let size = self.syllable_size(lines, &syllable.parts)?;
                ascent = ascent.max(size.high);
                descent = descent.max(-size.low);
            }
        }
        Some(Verse {
            spots,
            held_from_before,
            ascent,
            descent,
        })
    }

    fn draw_verse(
        &self,
        canvas: &mut Canvas,
        lines: LineGroup,
        verse: &Verse,
        base: f32,
        end: f32,
    ) -> Option<()> {
        let space = lines.space;
        let mut drawn: Vec<Drawn> = Vec::new();
        for spot in &verse.spots {
            let mut left = spot.left;
            if let Some(syllable) = spot.syllable {
                let width = self.syllable_size(lines, &syllable.parts)?.right;
                left = spot.left - before_head(syllable, width, spot.right - spot.left);
            }
            let mut front = left;
            if let Some(number) = spot.number {
                front -= self.verse_number_width(lines, &number.text)?;
                let bold = self.fonts.bold_text.as_ref();
                text(canvas, bold, &number.text, front, base, space)?;
            }
            let Some(syllable) = spot.syllable else {
                continue;
            };
            let size = self.parts(canvas, &syllable.parts, left, base, letter_space(space))?;
            drawn.push(Drawn {
                left: front,
                right: size.right,
                end: syllable.end,
                held_to: spot.held_to,
            });
        }
        self.hyphens_and_lines(canvas, lines, &drawn, base, end);
        let first_left = drawn.first().map_or(end, |each| each.left);
        if let Some((from, to)) = verse.held_from_before
            && to < first_left
        {
            canvas.line(from, to, base, LINE_THICKNESS * space);
        }
        Some(())
    }

    /// Draws the hyphens between these syllables of one verse, and the lines after them; a hyphen
    /// after the last one, whose word goes on in the next system, is drawn before `end`
    fn hyphens_and_lines(
        &self,
        canvas: &mut Canvas,
        lines: LineGroup,
        drawn: &[Drawn],
        base: f32,
        end: f32,
    ) {
        let space = lines.space;
        let thickness = LINE_THICKNESS * space;
        for (index, syllable) in drawn.iter().enumerate() {
            match syllable.end {
                SyllableEnd::Hyphen => {
                    let from = syllable.right + HYPHEN_GAP * space;
                    let to = match drawn.get(index + 1) {
                        Some(next) => next.left - HYPHEN_GAP * space,
                        None => end,
                    };
                    let length = (HYPHEN_LENGTH * space).min(to - from);
                    if length >= SHORTEST_HYPHEN * space {
                        let middle = match drawn.get(index + 1) {
                            Some(_) => (from + to) / 2.0,
                            None => from + length / 2.0,
                        };
                        let y = base + HYPHEN_HEIGHT * space;
                        let thickness = HYPHEN_THICKNESS * space;
                        canvas.line(middle - length / 2.0, middle + length / 2.0, y, thickness);
                    }
                }
                SyllableEnd::Extender => {
                    let from = syllable.right + LINE_GAP * space;
                    let mut to = from + LEAST_LINE * space;
                    if let Some(held_to) = syllable.held_to {
                        to = to.max(held_to);
                    }
                    let most = match drawn.get(index + 1) {
                        Some(next) => next.left - LINE_GAP * space,
                        None => end,
                    };
                    to = to.min(most);
                    if to > from {
                        canvas.line(from, to, base, thickness);
                    }
                }
                SyllableEnd::Plain => {}
            }
        }
    }
}

pub(super) fn lyrics_places(score: &Score, staff: usize) -> Vec<LyricsPlace> {
    let all = score.lyrics_places.iter();
    all.filter(|place| place.staff == staff).copied().collect()
}

/// Whether these events have a syllable or the number of this verse, or hold a syllable on, or
/// the one after them does
fn sings(events: &[EventBox], verse: usize) -> bool {
    for event in events {
        let has_syllable = event.syllables.iter().any(|each| each.verse == verse);
        let has_number = event.verse_numbers.iter().any(|each| each.verse == verse);
        let is_held = event.held_verses.contains(&verse) || event.held_after.contains(&verse);
        if has_syllable || has_number || is_held {
            return true;
        }
    }
    false
}

fn syllable_of(syllables: &[Syllable], verse: usize) -> Option<&Syllable> {
    syllables.iter().find(|each| each.verse == verse)
}

fn number_of(numbers: &[VerseNumber], verse: usize) -> Option<&VerseNumber> {
    numbers.iter().find(|each| each.verse == verse)
}

/// Moves the lines that verses stand on, which are as near to their staff as they can be, down to
/// where they are asked to be over the `lower` staff: the last ones to that staff, or all of them
/// to the middle between it and the `middle` of their own one
fn move_down(
    bases: &mut [f32],
    sides: &[Option<LyricsSide>],
    middle: f32,
    lower: &LowerStaff,
    descent: f32,
    space: f32,
) {
    let last = bases.len() - 1;
    let lowest = lower.top + CLEARANCE * space + descent;
    let (first, wanted) = match sides[last] {
        Some(LyricsSide::Middle) => {
            let half = (bases[0] - bases[last]) / 2.0;
            (0, (middle + lower.middle) / 2.0 - half)
        }
        Some(LyricsSide::Lower) => {
            let others = sides
                .iter()
                .rposition(|&side| side != Some(LyricsSide::Lower));
            let first = others.map_or(0, |place| place + 1);
            (first, lower.middle + LOWER_DISTANCE * space)
        }
        None => return,
    };
    let down = (bases[last] - wanted.max(lowest)).max(0.0);
    for base in &mut bases[first..] {
        *base -= down;
    }
}

/// From the line that a verse stands on to that of the next one: more when their letters are large
fn skip(lines: LineGroup, verse: &Verse, next: &Verse) -> f32 {
    (VERSE_HEIGHT * lines.space).max(verse.descent + next.ascent)
}

/// The first and the last verse that this system has something of; None without lyrics
fn verses(part: &Part) -> Option<(usize, usize)> {
    let mut all: Vec<usize> = Vec::new();
    for voice in &part.voices {
        for event in &voice.boxes {
            add_verses(&mut all, &event.syllables, &event.verse_numbers);
            all.extend(&event.held_verses);
        }
    }
    for sung in &part.sung {
        add_verses(&mut all, &sung.syllables, &sung.verse_numbers);
        all.extend(&sung.held_verses);
    }
    Some((*all.iter().min()?, *all.iter().max()?))
}

fn add_verses(all: &mut Vec<usize>, syllables: &[Syllable], numbers: &[VerseNumber]) {
    for syllable in syllables {
        all.push(syllable.verse);
    }
    for number in numbers {
        all.push(number.verse);
    }
}

/// Whether what comes after the last of these spots that starts before `x` is held
fn is_held_after(spots: &[Spot], x: f32) -> bool {
    let mut last: Option<&Spot> = None;
    for spot in spots {
        if spot.left < x && last.is_none_or(|last| last.left < spot.left) {
            last = Some(spot);
        }
    }
    last.is_some_and(|last| last.is_held_after)
}

/// Where the heads that the syllable at the first of these spots is held over end, the last of
/// those right after each other, or `end` when they go on in the next system; None when the one
/// after it is not held
fn held_to(spots: &[Spot], end: f32) -> Option<f32> {
    let mut to: Option<f32> = None;
    let mut goes_on = false;
    for (place, spot) in spots.iter().enumerate() {
        if place > 0 {
            if !spot.is_held {
                return to;
            }
            to = Some(spot.right);
        }
        goes_on = spot.is_held_after;
    }
    if goes_on {
        return Some(end);
    }
    to
}
