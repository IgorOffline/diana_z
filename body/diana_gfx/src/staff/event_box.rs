//! The room that each note, chord or rest takes, for what goes over or under several of them

use super::fret::is_on_string;
use super::head::STEM_FROM_FRET;
use super::ink::Ink;
use super::loudness_sign::LoudnessSign;
use diana_music::{
    Articulation, ChordLabel, Event, Fermata, Omission, Pedal, Pitch, Side, Sign, Syllable, Tempo,
    TextPart, Tuplet, VerseNumber,
};

use super::beam::{BeamRole, STEM_THICKNESS, own_stem_length, stem_scale};
use super::dynamic::before_middle;
use super::hairpin_style::HairpinStyle;
use super::head::beyond_head;
use super::layout::{Head, Layout};
use super::line::LineGroup;
use super::note::Spot;
use super::other_pedal::PedalMove;
use super::outer_mark::{OuterMark, all_outer_marks, stem_marks};
use super::pedal::{pedal_glyphs, sustain_line};
use super::size::{finger_scale, scale_of};
use super::slur::OpenSlur;
use super::tuplet::TupletLook;
use super::words_line::WordsLine;

/// From the middle of a rest or notehead to its top, or more, in staff spaces
const HALF_REST_HEIGHT: f32 = 1.5;
const HALF_HEAD_HEIGHT: f32 = 0.5;
/// The same with a tie over the head
const HALF_TIED_HEIGHT: f32 = 1.4;

/// The room of a small clef, of a change of key, of grace notes, or of words
#[derive(Clone, Copy)]
pub(super) struct ChangeBox {
    pub(super) left: f32,
    pub(super) right: f32,
    pub(super) low: f32,
    pub(super) high: f32,
}

impl ChangeBox {
    pub(super) fn include(&mut self, y: f32) {
        self.low = self.low.min(y);
        self.high = self.high.max(y);
    }
}

/// Where a slur starts or ends that is at one note of a chord: from the left of its head to the
/// right, and in the middle of its height
#[derive(Clone, Copy)]
pub(super) struct HeadSpot {
    pub(super) left: f32,
    pub(super) right: f32,
    pub(super) y: f32,
}

/// The heads that the slurs of a chord start and end at, without those at the whole chord
#[derive(Clone)]
pub(super) struct SlurHeads {
    starts: Vec<(Sign, HeadSpot)>,
    ends: Vec<(Sign, HeadSpot)>,
}

impl SlurHeads {
    /// The heads of this event, at `at`, `width` wide and `scale` times as large as others
    pub(super) fn of(
        lines: LineGroup,
        event: &Event,
        heads: &[Head],
        at: Spot,
        width: f32,
        scale: f32,
    ) -> SlurHeads {
        let mut spots: Vec<(Pitch, HeadSpot)> = Vec::new();
        for head in heads {
            let left = at.x + scale * head.x;
            let spot = HeadSpot {
                left,
                right: left + scale * width,
                y: lines.y(at.staff, head.position),
            };
            spots.push((head.pitch, spot));
        }
        let mut starts: Vec<(Sign, HeadSpot)> = Vec::new();
        for sign in event.slur_starts() {
            if let Some(spot) = spot_of(&spots, event.slur_start_pitch(sign)) {
                starts.push((sign, spot));
            }
        }
        let mut ends: Vec<(Sign, HeadSpot)> = Vec::new();
        for sign in event.slur_ends() {
            if let Some(spot) = spot_of(&spots, event.slur_end_pitch(sign)) {
                ends.push((sign, spot));
            }
        }
        SlurHeads { starts, ends }
    }

    /// Where this slur starts; None when that is at no single head
    pub(super) fn start(&self, sign: Sign) -> Option<HeadSpot> {
        head_of(&self.starts, sign)
    }

    pub(super) fn end(&self, sign: Sign) -> Option<HeadSpot> {
        head_of(&self.ends, sign)
    }
}

fn head_of(heads: &[(Sign, HeadSpot)], wanted: Sign) -> Option<HeadSpot> {
    for &(sign, head) in heads {
        if sign == wanted {
            return Some(head);
        }
    }
    None
}

fn spot_of(spots: &[(Pitch, HeadSpot)], wanted: Option<Pitch>) -> Option<HeadSpot> {
    for &(pitch, spot) in spots {
        if wanted == Some(pitch) {
            return Some(spot);
        }
    }
    None
}

/// One of the small notes in front of a note or at its end, for the slurs
#[derive(Clone)]
pub(super) struct SmallNote {
    pub(super) room: ChangeBox,
    pub(super) event: Event,
    pub(super) slur_heads: SlurHeads,
}

/// What a grace note has at its full size, its dynamic and words, or the dynamic and hairpin that
/// come while a note goes on
#[derive(Clone)]
pub(super) struct SmallSign {
    pub(super) scale: f32,
    pub(super) left: f32,
    pub(super) center: f32,
    pub(super) right: f32,
    pub(super) dynamic: Option<LoudnessSign>,
    pub(super) dynamic_side: Option<Side>,
    /// Where the music says it starts, from the left end of the heads, in hundredths of a space
    pub(super) dynamic_start: Option<i32>,
    /// Which point of it is at the middle of the heads otherwise: -100 is its start, 100 its end
    pub(super) dynamic_alignment: i32,
    /// How far its row of dynamics is from the rest, as the music says, in hundredths of a space
    pub(super) dynamic_padding: Option<u32>,
    pub(super) dynamic_ink: Ink,
    pub(super) hairpin: Option<HairpinStyle>,
    pub(super) hairpin_ink: Ink,
    pub(super) hairpin_side: Option<Side>,
    pub(super) ends_hairpin: bool,
    pub(super) texts_over: Vec<Vec<TextPart>>,
    pub(super) texts_under: Vec<Vec<TextPart>>,
}

/// One event of the system that is being drawn
#[derive(Clone)]
pub(super) struct EventBox {
    pub(super) staff: usize,
    /// How large its signs are: smaller than 1 for a small note
    pub(super) scale: f32,
    /// Where its column is: the same as `left`, except for a rest that is in the middle of its bar
    pub(super) start: f32,
    /// The same for all of several voices, also where one stands aside for another
    pub(super) column: f32,
    /// Where the barline or repeat sign right in front of its column starts; None without one
    pub(super) barline_before: Option<f32>,
    pub(super) left: f32,
    pub(super) right: f32,
    pub(super) low: f32,
    pub(super) high: f32,
    pub(super) heads_low: f32,
    pub(super) heads_high: f32,
    /// Where the accidentals in front of it start, and how high they reach; without any they start
    /// at the event and reach no height at all
    pub(super) signs_left: f32,
    pub(super) signs_high: f32,
    /// Where the grace notes in front of it start; without any it is where the event does
    pub(super) graces_left: f32,
    /// Where the small notes at its end stop; without any it is where the event does
    pub(super) graces_right: f32,
    pub(super) grace_notes: Vec<SmallNote>,
    /// Those at its end
    pub(super) small_notes: Vec<SmallNote>,
    /// Those of its grace notes, and of the small notes at its end
    pub(super) signs_before: Vec<SmallSign>,
    pub(super) signs_after: Vec<SmallSign>,
    /// Those that come while it goes on, from left to right
    pub(super) signs_later: Vec<SmallSign>,
    /// What slurs take from note to note, and the brackets of tuplets right at `signs_later`
    pub(super) room_between: Vec<ChangeBox>,
    /// None when it is as fast as what comes before it
    pub(super) tempo: Option<Tempo>,
    pub(super) tempo_words: Option<Vec<TextPart>>,
    /// None for a rest
    pub(super) stem_up: Option<bool>,
    pub(super) beam: Option<BeamRole>,
    pub(super) is_skip: bool,
    /// Its side in one of several voices; None in a single one
    pub(super) side: Option<Side>,
    /// Where the two ends of a beam that starts here are, when the music says so, in hundredths of
    /// a staff space over the middle line
    pub(super) beam_ends: Option<(i32, i32)>,
    pub(super) tuplet: Option<Tuplet>,
    pub(super) inner_tuplet: Option<Tuplet>,
    /// That of a tuplet that starts here
    pub(super) tuplet_look: TupletLook,
    pub(super) slur_starts: Vec<OpenSlur>,
    pub(super) slur_ends: Vec<Sign>,
    pub(super) slur_heads: SlurHeads,
    /// The side of the trill with a wavy line that starts here; None when none does
    pub(super) trill_line: Option<Side>,
    /// How much earlier its line ends than usual, in hundredths of a staff space
    pub(super) trill_padding: i32,
    pub(super) ends_trill_line: bool,
    /// The words with a dashed line that start here
    pub(super) words_line: Option<WordsLine>,
    pub(super) ends_words_line: bool,
    /// How many octaves lower than it sounds it is written; below 0 it is written higher
    pub(super) octaves: i32,
    /// How far their bracket is from the notes, as the music says, in hundredths of a space
    pub(super) octaves_padding: Option<u32>,
    /// Whether that starts here, with a bracket of its own
    pub(super) starts_octaves: bool,
    /// None when it is as loud as what comes before it
    pub(super) dynamic: Option<LoudnessSign>,
    /// Where the music says that it starts, from `start`, in hundredths of a staff space
    pub(super) dynamic_start: Option<i32>,
    /// Which point of it is at the middle of the heads otherwise: -100 is its start, 100 its end
    pub(super) dynamic_alignment: i32,
    /// Where the music says that it is, if it does
    pub(super) dynamic_side: Option<Side>,
    /// How far its row of dynamics is from the rest, as the music says, in hundredths of a space
    pub(super) dynamic_padding: Option<u32>,
    pub(super) hairpin: Option<HairpinStyle>,
    pub(super) hairpin_side: Option<Side>,
    pub(super) ends_hairpin: bool,
    pub(super) fermata: Option<Fermata>,
    /// The glyphs of the right pedal, from left to right; none where it does not move
    pub(super) pedal: Vec<char>,
    /// What the right pedal does, where it is written as a line, and whether that has a Ped.
    pub(super) sustain_line: Option<(PedalMove, bool)>,
    /// What the middle pedal and the left one do
    pub(super) sostenuto_pedal: Option<PedalMove>,
    pub(super) soft_pedal: Option<PedalMove>,
    /// Which point of the sign of the right pedal and of the left one is where the event starts, if
    /// the music says so: -100 is its start, 100 its end
    pub(super) sustain_alignment: Option<i32>,
    pub(super) soft_alignment: Option<i32>,
    /// The articulations at the end of its stem, from the nearest to the farthest
    pub(super) stem_marks: Vec<Articulation>,
    /// The signs over it, such as fingers, from the nearest to the farthest
    pub(super) marks_over: Vec<OuterMark>,
    pub(super) marks_under: Vec<OuterMark>,
    /// The words over it, from the nearest to the farthest
    pub(super) texts_over: Vec<Vec<TextPart>>,
    pub(super) texts_under: Vec<Vec<TextPart>>,
    /// Whether its articulations, fermata and the like are drawn, or only keep their room
    pub(super) script_ink: Ink,
    pub(super) finger_ink: Ink,
    /// How far its fingers are from what is there, as the music says, in hundredths of a space
    pub(super) finger_padding: Option<u32>,
    /// How large its fingers are next to its other signs
    pub(super) finger_scale: f32,
    /// How far its articulations, fermata and the like are from what is there, when the music says
    /// so, in hundredths of a staff space
    pub(super) script_padding: Option<u32>,
    pub(super) text_ink: Ink,
    /// The least room between its words and the staff
    pub(super) text_padding: f32,
    pub(super) dynamic_ink: Ink,
    pub(super) hairpin_ink: Ink,
    /// Where the head of a note or chord, or a rest, is: lyrics are centered under it
    pub(super) head_left: f32,
    pub(super) head_right: f32,
    /// Whether it is a rest in the middle of its bar, whose lyrics are where the bar starts
    pub(super) fills_bar: bool,
    pub(super) syllables: Vec<Syllable>,
    pub(super) verse_numbers: Vec<VerseNumber>,
    pub(super) held_verses: Vec<usize>,
    pub(super) held_after: Vec<usize>,
    /// The names and grids of chords, drawn over the staff from `head_left`, each with its line
    pub(super) chord_labels: Vec<(usize, ChordLabel)>,
}

impl EventBox {
    /// A rest is `width` wide without its dots, and so is a head of a note or chord;
    /// its stem is in the box unless it waits for a beam
    pub(super) fn new(lines: LineGroup, layout: &Layout, at: Spot, width: f32) -> EventBox {
        let event = &layout.placed.event;
        let scale = scale_of(event);
        let middle = at.staff + lines.height() / 2.0;
        let mut lowest = middle;
        let mut highest = middle;
        let mut half_height = HALF_REST_HEIGHT;
        if !layout.heads.is_empty() {
            lowest = lines.y(at.staff, layout.heads[0].position);
            highest = lines.y(at.staff, layout.heads[layout.heads.len() - 1].position);
            let has_tie =
                event.has_tie() && !event.omits(Omission::Tie) || !layout.placed.tied_in.is_empty();
            half_height = if has_tie {
                HALF_TIED_HEIGHT
            } else {
                HALF_HEAD_HEIGHT
            };
            half_height = scale * (half_height + beyond_head(layout.heads[0].shape));
        }
        let stem_side = if layout.stem_up {
            Side::Above
        } else {
            Side::Below
        };
        let is_stem_side_beyond = layout.placed.sides_beyond_slurs.contains(&stem_side);
        let mut event_box = EventBox {
            staff: layout.placed.staff,
            scale,
            start: at.x,
            column: at.x - layout.x,
            barline_before: None,
            left: at.x,
            signs_left: at.x,
            signs_high: f32::NEG_INFINITY,
            graces_left: match &layout.grace {
                Some(grace) => at.x - grace.room,
                None => at.x,
            },
            graces_right: at.x + width,
            grace_notes: Vec::new(),
            small_notes: Vec::new(),
            signs_before: match &layout.grace {
                Some(grace) => grace.small_signs(lines, at.x),
                None => Vec::new(),
            },
            signs_after: Vec::new(),
            signs_later: Vec::new(),
            room_between: Vec::new(),
            right: at.x + width,
            low: lowest - half_height * lines.space,
            high: highest + half_height * lines.space,
            heads_low: lowest - half_height * lines.space,
            heads_high: highest + half_height * lines.space,
            tempo: event.tempo(),
            tempo_words: event.tempo_words().map(<[TextPart]>::to_vec),
            is_skip: event.is_skip(),
            stem_up: (!event.is_rest()).then_some(layout.stem_up),
            beam: layout.placed.beam,
            side: layout.placed.side,
            tuplet: event.length().tuplet,
            inner_tuplet: event.length().inner_tuplet,
            beam_ends: event.beam_ends(),
            tuplet_look: TupletLook::of(event, scale),
            slur_starts: layout.placed.slur_starts.clone(),
            slur_ends: event.slur_ends(),
            slur_heads: SlurHeads::of(lines, event, &layout.heads, at, width, 1.0),
            trill_line: event
                .starts_trill_line()
                .then_some(event.side(Sign::TrillLine).unwrap_or(Side::Above)),
            trill_padding: event.trill_padding(),
            ends_trill_line: event.ends_trill_line(),
            words_line: WordsLine::of(event),
            ends_words_line: event.ends_words_line(),
            octaves: layout.placed.reading.octaves,
            octaves_padding: layout.placed.reading.octaves_padding,
            starts_octaves: event.ottava().is_some(),
            dynamic: LoudnessSign::of(event),
            dynamic_start: event.dynamic_start(),
            dynamic_alignment: event.dynamic_alignment(),
            dynamic_side: event.side(Sign::Dynamic),
            dynamic_padding: event.dynamic_padding(),
            hairpin: HairpinStyle::of(event),
            hairpin_side: event.side(Sign::Hairpin),
            ends_hairpin: event.ends_hairpin(),
            fermata: event.fermata(),
            pedal: pedal_glyphs(event),
            sustain_line: sustain_line(event),
            sostenuto_pedal: PedalMove::of(event, Pedal::Sostenuto),
            soft_pedal: PedalMove::of(event, Pedal::Soft),
            sustain_alignment: event.pedal_alignment(Pedal::Sustain),
            soft_alignment: event.pedal_alignment(Pedal::Soft),
            stem_marks: if is_stem_side_beyond {
                Vec::new()
            } else {
                stem_marks(event, layout.stem_up)
            },
            marks_over: all_outer_marks(layout, Side::Above),
            marks_under: all_outer_marks(layout, Side::Below),
            texts_over: event.texts_over().to_vec(),
            texts_under: event.texts_under().to_vec(),
            script_ink: Ink::of(event, Omission::Script),
            finger_ink: Ink::of(event, Omission::Fingering),
            finger_padding: event.finger_padding(),
            finger_scale: finger_scale(event),
            script_padding: event.script_padding(),
            text_ink: Ink::of(event, Omission::TextScript),
            text_padding: event.words_padding() as f32 / 100.0 * lines.space,
            dynamic_ink: Ink::of(event, Omission::DynamicText),
            hairpin_ink: Ink::of(event, Omission::Hairpin),
            head_left: at.x,
            head_right: at.x + width,
            fills_bar: event.fills_bar(),
            syllables: event.syllables().to_vec(),
            verse_numbers: event.verse_numbers().to_vec(),
            held_verses: event.held_verses().to_vec(),
            held_after: layout.placed.held_after.clone(),
            chord_labels: event.chord_labels().to_vec(),
        };
        if lines.is_row() {
            (event_box.low, event_box.high) = (middle, middle);
        }
        // A flag is where the end of its stem would be
        let has_flag = event.length().duration.beams() > 0 && !event.omits(Omission::Flag);
        let has_own_stem = !event.is_rest()
            && event.length().duration.has_stem()
            && layout.placed.beam.is_none()
            && (has_flag || !event.omits(Omission::Stem));
        let usual = own_stem_length(event.length().duration.beams(), event.tremolo_lines());
        let mut stem = stem_scale(event) * usual * lines.scale * lines.space;
        if layout.heads.iter().any(|head| is_on_string(head.shape)) {
            // It starts beyond the number
            stem += scale * STEM_FROM_FRET * lines.space;
        }
        if has_own_stem && layout.stem_up {
            event_box.include(highest + stem);
        } else if has_own_stem {
            event_box.include(lowest - stem);
        }
        event_box
    }

    /// Its room and that of its accidentals, for what only keeps away from them
    pub(super) fn room(&self) -> Vec<ChangeBox> {
        let mut room = vec![ChangeBox {
            left: self.left,
            right: self.right,
            low: self.low,
            high: self.high,
        }];
        if self.signs_high > f32::NEG_INFINITY {
            room.push(ChangeBox {
                left: self.signs_left,
                right: self.left,
                low: self.signs_high,
                high: self.signs_high,
            });
        }
        room.extend_from_slice(&self.room_between);
        room
    }

    pub(super) fn include(&mut self, y: f32) {
        self.low = self.low.min(y);
        self.high = self.high.max(y);
    }

    pub(super) fn is_rest(&self) -> bool {
        self.stem_up.is_none()
    }

    /// Where its column is, also when it stands aside or is a rest in the middle of its bar
    pub(super) fn column_x(&self) -> f32 {
        self.start.min(self.column)
    }

    pub(super) fn center(&self) -> f32 {
        (self.left + self.right) / 2.0
    }

    /// The middle of its stem: at the right of a head when it goes up, and otherwise at the left
    pub(super) fn stem_x(&self, lines: LineGroup) -> f32 {
        let half = STEM_THICKNESS / 2.0 * lines.space;
        if self.stem_up == Some(true) {
            self.right - half
        } else {
            self.left + half
        }
    }

    /// Where the middle of its dynamic is: at a rest in the middle of a bar, the start of the bar
    pub(super) fn dynamic_center(&self) -> f32 {
        self.start + (self.right - self.left) / 2.0
    }

    /// Where the sign of a pedal starts that is this wide
    pub(super) fn pedal_left(&self, width: f32, alignment: Option<i32>) -> f32 {
        match alignment {
            Some(alignment) => self.start - before_middle(width, alignment),
            None => self.dynamic_center() - width / 2.0,
        }
    }
}

pub(super) fn is_across(events: &[EventBox]) -> bool {
    for event in events {
        if event.staff != events[0].staff {
            return true;
        }
    }
    false
}

pub(super) fn lowest(events: &[EventBox], changes: &[ChangeBox], left: f32, right: f32) -> f32 {
    let mut lowest = f32::INFINITY;
    for event in events {
        if event.left < right && event.right > left {
            lowest = lowest.min(event.low);
        }
    }
    for change in changes {
        if change.left < right && change.right > left {
            lowest = lowest.min(change.low);
        }
    }
    lowest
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
