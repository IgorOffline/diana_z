mod addition;
mod drawn;
mod look;
mod piece;
mod sign_addition;
mod tab;
mod written;

pub use drawn::drawn_events;

use look::Look;

use crate::{
    AccidentalStyle, Again, AgainSign, Arpeggio, Articulation, Barline, BeamRule, Bow, BreathMark,
    ChordLabel, Clef, Color, CurveStyle, Drum, DrumStyle, Duration, Dynamic, EndMark, Ending,
    Fermata, Grace, Hairpin, HairpinWord, HeadShape, HeadSide, Instrument, JumpSign, Key, Later,
    Length, Letter, Mark, MergeChange, MidiNote, NoteArticulation, NoteFinger, NoteFret, NotePluck,
    NoteString, NoteTechnique, Omission, Pedal, Pitch, ShapeNotes, ShownAccidental, Side, Sign,
    StaffSignChange, Syllable, Technique, Tempo, TextPart, Time, TimeStyle, TremoloPlace,
    TrillNote, TupletBracket, VerseNumber,
};

/// Where a slur starts or ends
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
struct SlurPoint {
    /// Slur, Phrase, or one with a label
    sign: Sign,
    /// The note of a chord it is at, by place, as in `<c( e>4 d)`; None for the whole chord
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
    end_mark: Option<EndMark>,
    words_before: Option<Vec<TextPart>>,
    key: Option<Key>,
    clef: Option<Clef>,
    staff: Option<usize>,
    time: Option<Time>,
    numeric_times: Option<bool>,
    staff_time_style: Option<Option<TimeStyle>>,
    accidental_style: Option<AccidentalStyle>,
    staff_signs: Vec<StaffSignChange>,
    merges: Vec<MergeChange>,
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
    /// Heads that go by the places of the notes in the scale, instead of `heads`
    shape_notes: Option<ShapeNotes>,
    /// That of its key, which only shape notes need
    tonic: Letter,
    is_hidden: bool,
    /// Which of its notes have a head that is not drawn, by their places in `pitches`
    hidden_heads: Vec<usize>,
    hides_rest: bool,
    size: i8,
    omissions: Vec<Omission>,
    hidden_signs: Vec<Omission>,
    colors: Vec<(Omission, Color)>,
    /// Boxed, since most events have none of it and it would make every event larger
    look: Box<Look>,
    /// The colors of single heads, by their places in `pitches`
    head_colors: Vec<(usize, Color)>,
    voice_side: Option<Side>,
    starts_voice: bool,
    goes_on_in_voices: bool,
    ends_voice: bool,
    is_alone: bool,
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
    /// The places of the notes of a chord with open ties of their own, as in `<c\laissezVibrer e>`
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
    /// What is written in place of their letters; empty when those are used
    words_line_text: Vec<TextPart>,
    ends_words_line: bool,
    dynamic: Option<Dynamic>,
    /// Words written in place of the letters of that dynamic; empty when those are used
    dynamic_text: Vec<TextPart>,
    hairpin: Option<Hairpin>,
    hairpin_word: Option<HairpinWord>,
    /// Words written in place of the usual letters of that word; empty when those are used
    hairpin_text: Vec<TextPart>,
    has_hairpin_end: bool,
    laters: Vec<Later>,
    lifted_pedals: Vec<Pedal>,
    pressed_pedals: Vec<Pedal>,
    fermata: Option<Fermata>,
    bow: Option<Bow>,
    fingers: Vec<u8>,
    note_fingers: Vec<NoteFinger>,
    note_strings: Vec<NoteString>,
    note_frets: Vec<NoteFret>,
    /// The heads in place of those of its notes, on a staff that shows frets
    fret_heads: Vec<HeadShape>,
    /// Which of its notes only go on from the one before, on such a staff
    held_frets: Vec<usize>,
    /// Whether each slide after it goes up, on such a staff
    rising_slides: Vec<bool>,
    note_plucks: Vec<NotePluck>,
    shown_accidentals: Vec<ShownAccidental>,
    is_in_parentheses: bool,
    notes_in_parentheses: Vec<usize>,
    texts_over: Vec<Vec<TextPart>>,
    texts_under: Vec<Vec<TextPart>>,
    syllables: Vec<Syllable>,
    verse_numbers: Vec<VerseNumber>,
    held_verses: Vec<usize>,
    chord_labels: Vec<(usize, ChordLabel)>,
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
    head_sides: Vec<(Sign, HeadSide)>,
    tuplet_bracket: TupletBracket,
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
            end_mark: None,
            words_before: None,
            key: None,
            clef: None,
            staff: None,
            time: None,
            numeric_times: None,
            staff_time_style: None,
            accidental_style: None,
            staff_signs: Vec::new(),
            merges: Vec::new(),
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
            shape_notes: None,
            tonic: Letter::C,
            is_hidden: false,
            hidden_heads: Vec::new(),
            hides_rest: false,
            size: 0,
            omissions: Vec::new(),
            hidden_signs: Vec::new(),
            colors: Vec::new(),
            look: Box::default(),
            head_colors: Vec::new(),
            voice_side: None,
            starts_voice: false,
            goes_on_in_voices: false,
            ends_voice: false,
            is_alone: false,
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
            words_line_text: Vec::new(),
            ends_words_line: false,
            dynamic: None,
            dynamic_text: Vec::new(),
            hairpin: None,
            hairpin_word: None,
            hairpin_text: Vec::new(),
            has_hairpin_end: false,
            laters: Vec::new(),
            lifted_pedals: Vec::new(),
            pressed_pedals: Vec::new(),
            fermata: None,
            bow: None,
            fingers: Vec::new(),
            note_fingers: Vec::new(),
            note_strings: Vec::new(),
            note_frets: Vec::new(),
            fret_heads: Vec::new(),
            held_frets: Vec::new(),
            rising_slides: Vec::new(),
            note_plucks: Vec::new(),
            shown_accidentals: Vec::new(),
            is_in_parentheses: false,
            notes_in_parentheses: Vec::new(),
            texts_over: Vec::new(),
            texts_under: Vec::new(),
            syllables: Vec::new(),
            verse_numbers: Vec::new(),
            held_verses: Vec::new(),
            chord_labels: Vec::new(),
            techniques: Vec::new(),
            note_techniques: Vec::new(),
            tremolo: None,
            tremolo_place: None,
            articulations: Vec::new(),
            note_articulations: Vec::new(),
            sides: Vec::new(),
            curve_styles: Vec::new(),
            head_sides: Vec::new(),
            tuplet_bracket: TupletBracket::Usual,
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
        // The sign over two bars is drawn at the barline between them, and takes no room itself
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

    /// This pitch as MIDI has it, or the drum written there, which is for the drum channel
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

    /// The one after it, where the music ends
    pub fn end_mark(&self) -> Option<&EndMark> {
        self.end_mark.as_ref()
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

    /// The events of each voice that starts together with it, from the second one of the staff on
    pub fn other_voices(&self) -> &[Vec<Event>] {
        &self.other_voices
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

    /// Which different notes of its staff share one place from here on, or only here, in this order
    pub fn merges(&self) -> &[MergeChange] {
        &self.merges
    }

    /// Whether time signatures are only numbers from here on; None when it stays as before
    pub fn numeric_times(&self) -> Option<bool> {
        self.numeric_times
    }

    /// The style of the time signatures of its own staff from here on, which may again be that of
    /// all staves; None when it stays as before
    pub fn staff_time_style(&self) -> Option<Option<TimeStyle>> {
        self.staff_time_style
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
