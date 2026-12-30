mod addition;
mod drawn;
mod piece;

pub use drawn::drawn_events;

use crate::{
    AccidentalStyle, Again, AgainSign, Arpeggio, Articulation, Barline, BeamRule, Bow, BreathMark,
    ChordName, Clef, CurveStyle, Drum, DrumStyle, Duration, Dynamic, Ending, Fermata, Grace,
    Hairpin, HairpinWord, HeadShape, Instrument, JumpSign, Key, Later, Length, Mark, MidiNote,
    NoteArticulation, NoteFinger, NotePluck, NoteString, NoteTechnique, Omission, Pedal, Pitch,
    ShownAccidental, Side, Sign, StaffSignChange, Syllable, Technique, Tempo, TextPart, Time,
    TremoloPlace, TrillNote, VerseNumber,
};

/// Where a slur starts or ends
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
struct SlurPoint {
    /// Slur, Phrase, or one with a label
    sign: Sign,
    /// The note of a chord that it is at, by its place, as in `<c( e>4 d)`; None when it is at the
    /// whole chord
    note: Option<usize>,
}

fn find(points: &[SlurPoint], sign: Sign) -> Option<SlurPoint> {
    points.iter().find(|point| point.sign == sign).copied()
}

/// One thing a musician plays: a note, a chord, drums or a rest, with its length
#[derive(Clone, PartialEq, Eq, Debug)]
pub struct Event {
    /// One for a note, more for a chord in the order they are written, and none for a rest; for
    /// drums these are their places on the staff
    pitches: Vec<Pitch>,
    /// The drums that are struck, whose places are the `pitches`; none for notes with a pitch
    drums: Vec<Drum>,
    /// What says how the drums are written
    drum_style: DrumStyle,
    length: Length,
    bar_rest: Option<Time>,
    bar_count: u32,
    rest_goes_on: Option<bool>,
    rest_pitch: Option<Pitch>,
    again: Option<Again>,
    is_skip: bool,
    tempo: Option<Tempo>,
    tempo_words: Option<Vec<TextPart>>,
    mark: Option<Mark>,
    words_before: Option<Vec<TextPart>>,
    key: Option<Key>,
    clef: Option<Clef>,
    staff: Option<usize>,
    time: Option<Time>,
    numeric_times: Option<bool>,
    accidental_style: Option<AccidentalStyle>,
    staff_signs: Vec<StaffSignChange>,
    instrument: Option<Instrument>,
    /// What a written middle C sounds like from here on
    transposition: Option<Pitch>,
    ottava: Option<i32>,
    grace: Option<Grace>,
    other_voices: Vec<Vec<Event>>,
    is_in_voices: bool,
    partial: Option<Length>,
    starts_cadenza: bool,
    ends_cadenza: bool,
    repeat_starts: u32,
    repeat_passes: Vec<u32>,
    ending: Option<Ending>,
    ending_ends: u32,
    by_segno: bool,
    is_fine: bool,
    barline: Option<Barline>,
    after_grace: Option<Grace>,
    breath: Option<BreathMark>,
    has_line_break: bool,
    has_page_break: bool,
    has_no_break: bool,
    has_no_page_break: bool,
    sign_after: Option<JumpSign>,
    words_after: Option<Vec<TextPart>>,
    jump_after: Option<String>,
    is_tied: bool,
    /// The notes of a chord with a tie of their own, by their places, as in `<c~ e>`; with
    /// `is_tied` all of them are tied anyway
    tied_notes: Vec<usize>,
    slides: bool,
    heads: HeadShape,
    is_hidden: bool,
    /// Which of its notes have a head that is not drawn, by their places in `pitches`
    hidden_heads: Vec<usize>,
    hides_rest: bool,
    size: i8,
    omissions: Vec<Omission>,
    hidden_signs: Vec<Omission>,
    voice_side: Option<Side>,
    shift: Option<u8>,
    has_room_for_words: bool,
    /// The notes of a chord with the head of a harmonic, whatever the others have
    harmonics: Vec<usize>,
    /// Which of its notes have an x as their head, by their places in `pitches`
    crosses: Vec<usize>,
    arpeggio: Option<Arpeggio>,
    bend_after: Option<i8>,
    has_open_tie_after: bool,
    has_open_tie_before: bool,
    /// The notes of a chord with open ties of their own, by their places, as in
    /// `<c\laissezVibrer e>`
    open_notes_after: Vec<usize>,
    open_notes_before: Vec<usize>,
    starts_beam: bool,
    ends_beam: bool,
    has_no_beam: bool,
    beam_rule: BeamRule,
    slur_starts: Vec<SlurPoint>,
    slur_ends: Vec<SlurPoint>,
    starts_trill_line: bool,
    trill_note: Option<TrillNote>,
    ends_trill_line: bool,
    words_with_line: Option<String>,
    ends_words_line: bool,
    dynamic: Option<Dynamic>,
    hairpin: Option<Hairpin>,
    hairpin_word: Option<HairpinWord>,
    has_hairpin_end: bool,
    /// The dynamics and hairpins that come while it goes on, in order
    laters: Vec<Later>,
    lifted_pedals: Vec<Pedal>,
    pressed_pedals: Vec<Pedal>,
    fermata: Option<Fermata>,
    bow: Option<Bow>,
    fingers: Vec<u8>,
    note_fingers: Vec<NoteFinger>,
    note_strings: Vec<NoteString>,
    note_plucks: Vec<NotePluck>,
    shown_accidentals: Vec<ShownAccidental>,
    is_in_parentheses: bool,
    notes_in_parentheses: Vec<usize>,
    texts_over: Vec<Vec<TextPart>>,
    texts_under: Vec<Vec<TextPart>>,
    syllables: Vec<Syllable>,
    verse_numbers: Vec<VerseNumber>,
    held_verses: Vec<usize>,
    chord_names: Vec<(usize, ChordName)>,
    techniques: Vec<Technique>,
    /// Those of `techniques` that are for one note of a chord
    note_techniques: Vec<NoteTechnique>,
    tremolo: Option<Duration>,
    tremolo_place: Option<TremoloPlace>,
    articulations: Vec<Articulation>,
    note_articulations: Vec<NoteArticulation>,
    /// Only for signs that are not where they always are
    sides: Vec<(Sign, Side)>,
    /// Only for slurs, phrasing slurs and ties that are not solid
    curve_styles: Vec<(Sign, CurveStyle)>,
}

impl Event {
    pub fn note(pitch: Pitch, length: Length) -> Event {
        Event::chord(vec![pitch], length)
    }

    /// Notes that start and end together
    pub fn chord(pitches: Vec<Pitch>, length: Length) -> Event {
        Event {
            pitches,
            drums: Vec::new(),
            drum_style: DrumStyle::Set,
            length,
            bar_rest: None,
            bar_count: 1,
            rest_goes_on: None,
            rest_pitch: None,
            again: None,
            is_skip: false,
            tempo: None,
            tempo_words: None,
            mark: None,
            words_before: None,
            key: None,
            clef: None,
            staff: None,
            time: None,
            numeric_times: None,
            accidental_style: None,
            staff_signs: Vec::new(),
            instrument: None,
            transposition: None,
            ottava: None,
            grace: None,
            other_voices: Vec::new(),
            is_in_voices: false,
            partial: None,
            starts_cadenza: false,
            ends_cadenza: false,
            repeat_starts: 0,
            repeat_passes: Vec::new(),
            ending: None,
            ending_ends: 0,
            by_segno: false,
            is_fine: false,
            barline: None,
            after_grace: None,
            breath: None,
            has_line_break: false,
            has_page_break: false,
            has_no_break: false,
            has_no_page_break: false,
            sign_after: None,
            words_after: None,
            jump_after: None,
            is_tied: false,
            tied_notes: Vec::new(),
            slides: false,
            heads: HeadShape::Normal,
            is_hidden: false,
            hidden_heads: Vec::new(),
            hides_rest: false,
            size: 0,
            omissions: Vec::new(),
            hidden_signs: Vec::new(),
            voice_side: None,
            shift: None,
            has_room_for_words: false,
            harmonics: Vec::new(),
            crosses: Vec::new(),
            arpeggio: None,
            bend_after: None,
            has_open_tie_after: false,
            has_open_tie_before: false,
            open_notes_after: Vec::new(),
            open_notes_before: Vec::new(),
            starts_beam: false,
            ends_beam: false,
            has_no_beam: false,
            beam_rule: BeamRule::default(),
            slur_starts: Vec::new(),
            slur_ends: Vec::new(),
            starts_trill_line: false,
            trill_note: None,
            ends_trill_line: false,
            words_with_line: None,
            ends_words_line: false,
            dynamic: None,
            hairpin: None,
            hairpin_word: None,
            has_hairpin_end: false,
            laters: Vec::new(),
            lifted_pedals: Vec::new(),
            pressed_pedals: Vec::new(),
            fermata: None,
            bow: None,
            fingers: Vec::new(),
            note_fingers: Vec::new(),
            note_strings: Vec::new(),
            note_plucks: Vec::new(),
            shown_accidentals: Vec::new(),
            is_in_parentheses: false,
            notes_in_parentheses: Vec::new(),
            texts_over: Vec::new(),
            texts_under: Vec::new(),
            syllables: Vec::new(),
            verse_numbers: Vec::new(),
            held_verses: Vec::new(),
            chord_names: Vec::new(),
            techniques: Vec::new(),
            note_techniques: Vec::new(),
            tremolo: None,
            tremolo_place: None,
            articulations: Vec::new(),
            note_articulations: Vec::new(),
            sides: Vec::new(),
            curve_styles: Vec::new(),
        }
    }

    /// One drum of a drum set that is struck
    pub fn drum(drum: Drum, length: Length) -> Event {
        Event::drums(vec![drum], length)
    }

    /// Drums of a drum set that are struck together, each with a place of its own on the staff; one
    /// with a sign, such as an open hi-hat, has it already
    pub fn drums(drums: Vec<Drum>, length: Length) -> Event {
        Event::drums_in(DrumStyle::Set, drums, length)
    }

    /// One drum on a staff for other drums, as this style writes it
    pub fn drum_in(style: DrumStyle, drum: Drum, length: Length) -> Event {
        Event::drums_in(style, vec![drum], length)
    }

    pub fn drums_in(style: DrumStyle, drums: Vec<Drum>, length: Length) -> Event {
        let mut places: Vec<Pitch> = Vec::new();
        for drum in &drums {
            places.push(drum.place(style));
        }
        let mut event = Event::chord(places, length);
        for (note, drum) in drums.iter().enumerate() {
            let Some((technique, side)) = drum.sign(style) else {
                continue;
            };
            event = if drums.len() == 1 {
                event.with_technique(technique)
            } else {
                event.with_note_technique(note, technique)
            };
            if let Some(side) = side {
                event = event.on_side(Sign::Technique(technique), side);
            }
        }
        event.drums = drums;
        event.drum_style = style;
        event
    }

    pub fn rest(length: Length) -> Event {
        Event::chord(Vec::new(), length)
    }

    /// A rest that is not drawn: only what else is at it can be seen, such as a dynamic or words
    pub fn skip(length: Length) -> Event {
        let mut skip = Event::rest(length);
        skip.is_skip = true;
        skip
    }

    /// A rest for one whole bar of this time signature, which starts where the bar does
    pub fn bar_rest(time: Time) -> Event {
        let mut rest = Event::rest(Length::new(Duration::Whole, 0));
        rest.bar_rest = Some(time);
        rest
    }

    /// A sign that plays the music right before it again, which has no notes itself
    pub fn again(again: Again) -> Event {
        let mut event = Event::rest(Length::new(Duration::Whole, 0));
        // The one over two bars is drawn with their barline
        event.is_skip = matches!(again.sign, AgainSign::TwoBars | AgainSign::TwoBarsEnd);
        event.again = Some(again);
        event
    }

    pub fn pitches(&self) -> &[Pitch] {
        &self.pitches
    }

    /// The drums that it strikes, which are written where its pitches are; none for other notes
    pub fn struck_drums(&self) -> &[Drum] {
        &self.drums
    }

    /// The articulations that its drums always have, such as the dot of a short guiro: they are
    /// only written, and change nothing about how it sounds
    pub fn drum_articulations(&self) -> Vec<Articulation> {
        let mut articulations: Vec<Articulation> = Vec::new();
        for drum in &self.drums {
            articulations.extend(drum.articulation(self.drum_style));
        }
        articulations
    }

    /// The drum that is written at this place; None for a note with a pitch
    fn drum_at(&self, pitch: Pitch) -> Option<Drum> {
        for (index, &drum) in self.drums.iter().enumerate() {
            if self.pitches.get(index) == Some(&pitch) {
                return Some(drum);
            }
        }
        None
    }

    /// This one of its pitches as MIDI has it, or the drum written there, which is for the drum
    /// channel
    pub fn midi_note(&self, pitch: Pitch) -> MidiNote {
        match self.drum_at(pitch) {
            Some(drum) => MidiNote {
                number: drum.midi_note_number(),
                is_raised: false,
            },
            None => pitch.midi_note(),
        }
    }

    /// Whether anything in it is between two keys of a piano: a note, one in its other voices or
    /// among its grace notes, or the second one of its trill
    pub fn has_quarter_tones(&self) -> bool {
        for pitch in &self.pitches {
            if pitch.accidental.is_between_keys() {
                return true;
            }
        }
        if let Some(note) = self.trill_note()
            && note.pitch.accidental.is_between_keys()
        {
            return true;
        }
        for grace in [self.grace(), self.after_grace()].into_iter().flatten() {
            if any_has_quarter_tones(&grace.notes) {
                return true;
            }
        }
        for voice in self.other_voices() {
            if any_has_quarter_tones(voice) {
                return true;
            }
        }
        false
    }

    /// How it is written: a rest that fills its bar is a whole one, however long it lasts, and the
    /// two notes of a tremolo are each as long as both of them last
    pub fn length(&self) -> Length {
        self.length
    }

    /// How long it lasts, in the ticks of [`Duration::ticks`]
    pub fn ticks(&self) -> u32 {
        if let Some(again) = self.again {
            return again.ticks;
        }
        match self.bar_rest {
            Some(time) => time.bar_ticks() * self.bar_count,
            None if self.tremolo_place.is_some() => self.length.ticks() / 2,
            None => self.length.ticks(),
        }
    }

    /// None when it is as fast as what comes before it
    pub fn tempo(&self) -> Option<Tempo> {
        self.tempo
    }

    pub fn tempo_words(&self) -> Option<&[TextPart]> {
        self.tempo_words.as_deref()
    }

    pub fn words_before(&self) -> Option<&[TextPart]> {
        self.words_before.as_deref()
    }

    pub fn mark(&self) -> Option<&Mark> {
        self.mark.as_ref()
    }

    /// None when it is in the same key as what comes before it
    pub fn key(&self) -> Option<Key> {
        self.key
    }

    /// The staff that it moves to; None when it is on the same one as what comes before it
    pub fn staff(&self) -> Option<usize> {
        self.staff
    }

    /// None when it is in the same clef as what comes before it
    pub fn clef(&self) -> Option<Clef> {
        self.clef
    }

    /// None when it has the same time signature as what comes before it
    pub fn time(&self) -> Option<Time> {
        self.time
    }

    /// What is played just before it, taking its time from the note or rest before
    pub fn grace(&self) -> Option<&Grace> {
        self.grace.as_ref()
    }

    /// The events of each voice that starts together with it, from the second one of the staff on;
    /// empty when none does
    pub fn other_voices(&self) -> &[Vec<Event>] {
        &self.other_voices
    }

    pub fn other_voices_ticks(&self) -> u32 {
        let mut longest = 0;
        for voice in &self.other_voices {
            let mut ticks = 0;
            for event in voice {
                ticks += event.ticks();
            }
            longest = longest.max(ticks);
        }
        longest
    }

    /// How long after its start the bar that it is in ends; None when the time signature says so
    pub fn partial(&self) -> Option<Length> {
        self.partial
    }

    pub fn starts_cadenza(&self) -> bool {
        self.starts_cadenza
    }

    pub fn ends_cadenza(&self) -> bool {
        self.ends_cadenza
    }

    pub fn repeat_starts(&self) -> u32 {
        self.repeat_starts
    }

    /// How many times each repeat that ends after it is played, the innermost one first; those
    /// that have endings are not among them
    pub fn repeat_passes(&self) -> &[u32] {
        &self.repeat_passes
    }

    pub fn ending(&self) -> Option<&Ending> {
        self.ending.as_ref()
    }

    pub fn ending_ends(&self) -> u32 {
        self.ending_ends
    }

    /// Whether its repeat starts, ends and endings are written with a segno, D.S. and codas,
    /// without repeat signs and ending brackets; they are played the same
    pub fn is_by_segno(&self) -> bool {
        self.by_segno
    }

    /// Whether the music ends after it, the last time it is played: a Fine
    pub fn is_fine(&self) -> bool {
        self.is_fine
    }

    /// What its whole staff sounds like from here on, also the grace notes right before it; None
    /// when it stays as it was
    pub fn instrument(&self) -> Option<Instrument> {
        self.instrument
    }

    /// What a written middle C of its staff starts to sound like here, such as the B flat below it
    /// for a clarinet in B flat; None when nothing changes
    pub fn transposition(&self) -> Option<Pitch> {
        self.transposition
    }

    /// Which notes of its staff have accidentals from here on; None when it stays as before
    pub fn accidental_style(&self) -> Option<AccidentalStyle> {
        self.accidental_style
    }

    /// Which signs of its staff look another way from here on, or only here, in this order
    pub fn staff_signs(&self) -> &[StaffSignChange] {
        &self.staff_signs
    }

    /// Whether time signatures are only numbers from here on; None when it stays as before
    pub fn numeric_times(&self) -> Option<bool> {
        self.numeric_times
    }

    /// How many octaves lower the notes are written from here on; None when it stays as before
    pub fn ottava(&self) -> Option<i32> {
        self.ottava
    }

    /// What is played at its end, taking its time from it
    pub fn after_grace(&self) -> Option<&Grace> {
        self.after_grace.as_ref()
    }

    pub fn breath(&self) -> Option<BreathMark> {
        self.breath
    }

    pub fn has_line_break(&self) -> bool {
        self.has_line_break
    }

    pub fn has_page_break(&self) -> bool {
        self.has_page_break
    }

    /// Whether the line must go on after it
    pub fn has_no_break(&self) -> bool {
        self.has_no_break
    }

    /// Whether the page must go on after it
    pub fn has_no_page_break(&self) -> bool {
        self.has_no_page_break
    }

    pub fn sign_after(&self) -> Option<JumpSign> {
        self.sign_after
    }

    pub fn words_after(&self) -> Option<&[TextPart]> {
        self.words_after.as_deref()
    }

    /// The D.S. or D.C. under the staff that ends where it does, which a \repeat segno writes
    pub fn jump_after(&self) -> Option<&str> {
        self.jump_after.as_deref()
    }

    /// The barline that the music asks for right after it;
    /// None where it is up to the time signature
    pub fn barline(&self) -> Option<Barline> {
        self.barline
    }

    /// The time signature whose bar this rest fills; None for anything else
    pub fn fills_bar_of(&self) -> Option<Time> {
        self.bar_rest
    }

    /// For how many bars it rests, in one bar with their number over it; 1 for anything else
    pub fn bar_count(&self) -> u32 {
        self.bar_count
    }

    /// For a rest that is a later bar of the same rest as the one before, whether that asks for one
    /// bar with a number in place of all of them; None for anything else
    pub fn rest_goes_on(&self) -> Option<bool> {
        self.rest_goes_on
    }

    /// The note that this rest is as high as; None when it has its usual place
    pub fn rest_pitch(&self) -> Option<Pitch> {
        self.rest_pitch
    }

    /// Whether it is a rest or a sign for a whole bar, which is in the middle of it
    pub fn fills_bar(&self) -> bool {
        self.bar_rest.is_some() || self.again.is_some_and(|again| again.sign.fills_bar())
    }

    /// The sign that it is; None for a note, chord or rest
    pub fn again_sign(&self) -> Option<Again> {
        self.again
    }

    /// Whether it is not drawn itself, but takes the same room and sounds the same, and the ties,
    /// slurs and marks at it are still drawn
    pub fn is_hidden(&self) -> bool {
        self.is_hidden
    }

    /// Whether the head of its note of this pitch is not drawn; it takes the same room, and its
    /// stem, dots, accidental and ledger lines are still drawn
    pub fn hides_head(&self, pitch: Pitch) -> bool {
        self.hides(Omission::NoteHead) || self.is_among(&self.hidden_heads, pitch)
    }

    /// The same for a rest: only its dots are drawn
    pub fn hides_rest(&self) -> bool {
        self.hides_rest || self.omits(Omission::Rest) || self.hides(Omission::Rest)
    }

    /// How much larger or smaller than others its heads or its rest and its signs are, in steps of
    /// which six are twice as large: -2 for a tiny one; stems, beams, slurs and ties stay as they
    /// are
    pub fn size(&self) -> i8 {
        self.size
    }

    pub fn omits(&self, omission: Omission) -> bool {
        self.omissions.contains(&omission)
    }

    /// Whether this sign is not drawn, but has as much room as if it were
    pub fn hides(&self, sign: Omission) -> bool {
        self.hidden_signs.contains(&sign)
    }

    /// Whether it looks like an event of the first of several voices, with its stem and signs
    /// above, or of the second one, although it is in the only one; None when it does not
    pub fn voice_side(&self) -> Option<Side> {
        self.voice_side
    }

    /// How far aside it stands when other voices have their stems on the same side: 0 for the
    /// nearest to where all notes are; None for the usual place of its voice
    pub fn shift(&self) -> Option<u8> {
        self.shift
    }

    /// Whether what comes after it waits for the end of the words over and under it
    pub fn has_room_for_words(&self) -> bool {
        self.has_room_for_words
    }

    /// How many dots are drawn after it: those of its length, unless they are left out
    pub fn shown_dots(&self) -> u8 {
        if self.omits(Omission::Dots) {
            return 0;
        }
        self.length.dots
    }

    /// Whether it leaves this sign out, or only does not draw it
    pub fn has_no(&self, sign: Omission) -> bool {
        self.omits(sign) || self.hides(sign)
    }

    pub fn is_skip(&self) -> bool {
        self.is_skip
    }

    /// Also when it is not drawn
    pub fn is_rest(&self) -> bool {
        self.pitches.is_empty()
    }

    /// Whether all of its notes are tied, as in `<c e>~`; see also [`Event::ties`]
    pub fn is_tied(&self) -> bool {
        self.is_tied
    }

    /// Whether a tie starts at it: at all of its notes, or only at some of a chord
    pub fn has_tie(&self) -> bool {
        self.is_tied || !self.tied_notes.is_empty()
    }

    /// Whether a tie starts at its note of this pitch
    pub fn ties(&self, pitch: Pitch) -> bool {
        self.is_tied || self.is_among(&self.tied_notes, pitch)
    }

    /// How many steps of the staff a curve after it rises, or falls when below 0, as in jazz; it is
    /// only drawn: when played the note stays as it is
    pub fn bend_after(&self) -> Option<i8> {
        self.bend_after
    }

    /// Whether an open tie is after it: after all of its notes, or only some of a chord
    pub fn has_open_tie_after(&self) -> bool {
        self.has_open_tie_after || !self.open_notes_after.is_empty()
    }

    pub fn has_open_tie_before(&self) -> bool {
        self.has_open_tie_before || !self.open_notes_before.is_empty()
    }

    /// Whether an open tie is after its note of this pitch
    pub fn rings_on(&self, pitch: Pitch) -> bool {
        self.has_open_tie_after || self.is_among(&self.open_notes_after, pitch)
    }

    /// Whether an open tie is before its note of this pitch
    pub fn comes_from_nothing(&self, pitch: Pitch) -> bool {
        self.has_open_tie_before || self.is_among(&self.open_notes_before, pitch)
    }

    /// Whether one of the notes at these places in the chord has this pitch
    fn is_among(&self, notes: &[usize], pitch: Pitch) -> bool {
        for &note in notes {
            if self.pitches.get(note) == Some(&pitch) {
                return true;
            }
        }
        false
    }

    /// The head of this one of its pitches; a drum has its own, unless the music asks for another
    pub fn head_shape(&self, pitch: Pitch) -> HeadShape {
        for &note in &self.harmonics {
            if self.pitches().get(note) == Some(&pitch) {
                return HeadShape::Diamond;
            }
        }
        if self.is_among(&self.crosses, pitch) {
            return HeadShape::Cross;
        }
        if self.heads == HeadShape::Normal
            && let Some(drum) = self.drum_at(pitch)
        {
            return drum.head(self.drum_style);
        }
        self.heads
    }

    pub fn arpeggio(&self) -> Option<Arpeggio> {
        self.arpeggio
    }

    /// Whether it slides on to the next note or chord: its first pitch to the first one there, and
    /// so on, as long as both have one
    pub fn slides(&self) -> bool {
        self.slides
    }

    /// Whether a beam starts here and goes on to the next event that ends one, however the time
    /// signature would group them
    pub fn starts_beam(&self) -> bool {
        self.starts_beam
    }

    pub fn ends_beam(&self) -> bool {
        self.ends_beam
    }

    /// Whether it keeps its flag even where the time signature would beam it
    pub fn has_no_beam(&self) -> bool {
        self.has_no_beam
    }

    /// How its beam goes when the time signature makes it; whether it is divided also counts at the
    /// first note of any other one
    pub fn beam_rule(&self) -> BeamRule {
        self.beam_rule
    }

    /// Which slurs start here: Slur, Phrase, or those with labels
    pub fn slur_starts(&self) -> Vec<Sign> {
        let mut signs: Vec<Sign> = Vec::new();
        for point in &self.slur_starts {
            signs.push(point.sign);
        }
        signs
    }

    pub fn slur_ends(&self) -> Vec<Sign> {
        let mut signs: Vec<Sign> = Vec::new();
        for point in &self.slur_ends {
            signs.push(point.sign);
        }
        signs
    }

    /// The note of the chord that this slur starts at; None when that is at the whole chord
    pub fn slur_start_pitch(&self, sign: Sign) -> Option<Pitch> {
        self.pitch_at(find(&self.slur_starts, sign)?.note)
    }

    pub fn slur_end_pitch(&self, sign: Sign) -> Option<Pitch> {
        self.pitch_at(find(&self.slur_ends, sign)?.note)
    }

    fn pitch_at(&self, note: Option<usize>) -> Option<Pitch> {
        self.pitches.get(note?).copied()
    }

    pub fn starts_trill_line(&self) -> bool {
        self.starts_trill_line
    }

    /// The second note of the trill that starts here; None when it is the next one of the scale
    pub fn trill_note(&self) -> Option<TrillNote> {
        self.trill_note
    }

    pub fn ends_trill_line(&self) -> bool {
        self.ends_trill_line
    }

    /// The words that start here with a dashed line; None without any
    pub fn words_with_line(&self) -> Option<&str> {
        self.words_with_line.as_deref()
    }

    pub fn ends_words_line(&self) -> bool {
        self.ends_words_line
    }

    /// None when it is as loud as what comes before it
    pub fn dynamic(&self) -> Option<Dynamic> {
        self.dynamic
    }

    pub fn hairpin(&self) -> Option<Hairpin> {
        self.hairpin
    }

    /// What is written in place of that hairpin; None when it is drawn as a wedge
    pub fn hairpin_word(&self) -> Option<HairpinWord> {
        self.hairpin_word
    }

    /// Whether a hairpin that is still open ends here: a dynamic and the next hairpin end it too
    pub fn ends_hairpin(&self) -> bool {
        self.has_hairpin_end || self.dynamic.is_some() || self.hairpin.is_some()
    }

    /// The dynamics and hairpins that come while it goes on, in order
    pub fn laters(&self) -> &[Later] {
        &self.laters
    }

    pub fn presses_pedal(&self, pedal: Pedal) -> bool {
        self.pressed_pedals.contains(&pedal)
    }

    pub fn lifts_pedal(&self, pedal: Pedal) -> bool {
        self.lifted_pedals.contains(&pedal)
    }

    pub fn fermata(&self) -> Option<Fermata> {
        self.fermata
    }

    /// None when nothing is said about it
    pub fn bow(&self) -> Option<Bow> {
        self.bow
    }

    /// Those that no note of a chord has for itself, in the order they are written
    pub fn fingers(&self) -> &[u8] {
        &self.fingers
    }

    pub fn note_fingers(&self) -> &[NoteFinger] {
        &self.note_fingers
    }

    pub fn note_strings(&self) -> &[NoteString] {
        &self.note_strings
    }

    pub fn note_plucks(&self) -> &[NotePluck] {
        &self.note_plucks
    }

    /// Whether one pair of parentheses is around all of it, as it may be left out or hardly be
    /// heard; it is only drawn: when played it sounds the same
    pub fn is_in_parentheses(&self) -> bool {
        self.is_in_parentheses
    }

    /// The places in [`Event::pitches`] of the notes with a pair of parentheses of their own
    pub fn notes_in_parentheses(&self) -> &[usize] {
        &self.notes_in_parentheses
    }

    pub fn shown_accidentals(&self) -> &[ShownAccidental] {
        &self.shown_accidentals
    }

    /// The words over it, from the nearest to the farthest, each with its parts of different styles
    pub fn texts_over(&self) -> &[Vec<TextPart>] {
        &self.texts_over
    }

    pub fn texts_under(&self) -> &[Vec<TextPart>] {
        &self.texts_under
    }

    /// The syllables of lyrics that are sung to it, one for each verse that has one here
    pub fn syllables(&self) -> &[Syllable] {
        &self.syllables
    }

    /// The numbers of verses in front of its syllables
    pub fn verse_numbers(&self) -> &[VerseNumber] {
        &self.verse_numbers
    }

    /// The verses whose syllable from a note before is held over this one, under a line
    pub fn held_verses(&self) -> &[usize] {
        &self.held_verses
    }

    /// The name of its chord, or N.C., in a [`crate::ChordLine`]
    pub fn chord_name(&self) -> Option<&ChordName> {
        self.chord_names.first().map(|(_, name)| name)
    }

    /// Those of all the lines that are drawn at its staff, each with the place of its line
    pub fn chord_names(&self) -> &[(usize, ChordName)] {
        &self.chord_names
    }

    pub fn techniques(&self) -> &[Technique] {
        &self.techniques
    }

    /// The note of a chord that has this sign, as in `<c\trill e>`; None when it is for all of them
    pub fn technique_pitch(&self, technique: Technique) -> Option<Pitch> {
        for each in &self.note_techniques {
            if each.technique == technique {
                return self.pitches.get(each.note).copied();
            }
        }
        None
    }

    /// The side that this sign has to be on; None when it is where such signs always are
    pub fn side(&self, sign: Sign) -> Option<Side> {
        for &(each, side) in &self.sides {
            if each == sign {
                return Some(side);
            }
        }
        None
    }

    /// How the slur or phrasing slur that starts here is drawn, or its ties to the next event; for
    /// grace notes with a slur to their main note, the first one has the style of that slur
    pub fn curve_style(&self, sign: Sign) -> CurveStyle {
        for &(each, style) in &self.curve_styles {
            if each == sign {
                return style;
            }
        }
        CurveStyle::Solid
    }

    /// The same as an event of one of several voices, so that a dynamic of it is only for that one
    pub(crate) fn in_voices(mut self) -> Event {
        self.is_in_voices = true;
        self
    }

    /// Whether [`crate::voices`] found it where the staff has several voices
    pub fn is_in_voices(&self) -> bool {
        self.is_in_voices
    }

    /// How long each stroke of its tremolo is; None when it is struck once
    pub fn tremolo(&self) -> Option<Duration> {
        self.tremolo
    }

    /// None when it has no tremolo, or one that only strikes it again and again
    pub fn tremolo_place(&self) -> Option<TremoloPlace> {
        self.tremolo_place
    }

    /// How many lines through its stem show the tremolo, besides the flags or beams that it has: a
    /// quarter with a tremolo of sixteenths has 2, and an eighth 1; 0 without a
    /// tremolo, or with one between two notes, which has beams
    pub fn tremolo_lines(&self) -> u32 {
        match self.tremolo {
            Some(_) if self.tremolo_place.is_some() => 0,
            Some(each) => each.beams().saturating_sub(self.length.duration.beams()),
            None => 0,
        }
    }

    /// Those of all its notes together
    pub fn articulations(&self) -> &[Articulation] {
        &self.articulations
    }

    /// Those that only one note of a chord has, as in `<c-. e>`
    pub fn note_articulations(&self) -> &[NoteArticulation] {
        &self.note_articulations
    }
}

/// Whether there is anything between two keys of a piano in these events
fn any_has_quarter_tones(events: &[Event]) -> bool {
    for event in events {
        if event.has_quarter_tones() {
            return true;
        }
    }
    false
}
