use crate::{
    Articulation, Barline, Bow, BreathMark, Clef, Duration, Dynamic, Ending, Fermata, Grace,
    Hairpin, HairpinWord, JumpSign, Key, Length, Mark, NoteFinger, Pedal, Pitch, ShownAccidental,
    Side, Sign, Technique, Tempo, Time,
};

/// One thing a musician plays: a note, a chord or a rest, with its length
#[derive(Clone, PartialEq, Eq, Debug)]
pub struct Event {
    /// One for a note, more for a chord in the order they are written, and none for a rest
    pitches: Vec<Pitch>,
    length: Length,
    bar_rest: Option<Time>,
    is_skip: bool,
    tempo: Option<Tempo>,
    tempo_words: Option<String>,
    mark: Option<Mark>,
    words_before: Option<String>,
    key: Option<Key>,
    clef: Option<Clef>,
    staff: Option<usize>,
    time: Option<Time>,
    numeric_times: Option<bool>,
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
    barline: Option<Barline>,
    after_grace: Option<Grace>,
    breath: Option<BreathMark>,
    has_line_break: bool,
    has_page_break: bool,
    sign_after: Option<JumpSign>,
    words_after: Option<String>,
    is_tied: bool,
    slides: bool,
    has_arpeggio: bool,
    has_open_tie_after: bool,
    has_open_tie_before: bool,
    starts_beam: bool,
    ends_beam: bool,
    has_no_beam: bool,
    starts_slur: bool,
    ends_slur: bool,
    starts_phrase: bool,
    ends_phrase: bool,
    starts_trill_line: bool,
    ends_trill_line: bool,
    words_with_line: Option<String>,
    ends_words_line: bool,
    dynamic: Option<Dynamic>,
    hairpin: Option<Hairpin>,
    hairpin_word: Option<HairpinWord>,
    has_hairpin_end: bool,
    lifted_pedals: Vec<Pedal>,
    pressed_pedals: Vec<Pedal>,
    fermata: Option<Fermata>,
    bow: Option<Bow>,
    fingers: Vec<u8>,
    note_fingers: Vec<NoteFinger>,
    shown_accidentals: Vec<ShownAccidental>,
    texts_over: Vec<String>,
    texts_under: Vec<String>,
    techniques: Vec<Technique>,
    tremolo: Option<Duration>,
    articulations: Vec<Articulation>,
    /// Only for signs that are not where they always are
    sides: Vec<(Sign, Side)>,
}

impl Event {
    pub fn note(pitch: Pitch, length: Length) -> Event {
        Event::chord(vec![pitch], length)
    }

    /// Notes that start and end together
    pub fn chord(pitches: Vec<Pitch>, length: Length) -> Event {
        Event {
            pitches,
            length,
            bar_rest: None,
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
            barline: None,
            after_grace: None,
            breath: None,
            has_line_break: false,
            has_page_break: false,
            sign_after: None,
            words_after: None,
            is_tied: false,
            slides: false,
            has_arpeggio: false,
            has_open_tie_after: false,
            has_open_tie_before: false,
            starts_beam: false,
            ends_beam: false,
            has_no_beam: false,
            starts_slur: false,
            ends_slur: false,
            starts_phrase: false,
            ends_phrase: false,
            starts_trill_line: false,
            ends_trill_line: false,
            words_with_line: None,
            ends_words_line: false,
            dynamic: None,
            hairpin: None,
            hairpin_word: None,
            has_hairpin_end: false,
            lifted_pedals: Vec::new(),
            pressed_pedals: Vec::new(),
            fermata: None,
            bow: None,
            fingers: Vec::new(),
            note_fingers: Vec::new(),
            shown_accidentals: Vec::new(),
            texts_over: Vec::new(),
            texts_under: Vec::new(),
            techniques: Vec::new(),
            tremolo: None,
            articulations: Vec::new(),
            sides: Vec::new(),
        }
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
    ///
    /// It looks like a whole rest in most of them, however long the bar is, and is in the middle
    /// of the bar
    pub fn bar_rest(time: Time) -> Event {
        let mut rest = Event::rest(Length::new(Duration::Whole, 0));
        rest.bar_rest = Some(time);
        rest
    }

    /// The same, with a new tempo from here on
    pub fn with_tempo(mut self, tempo: Tempo) -> Event {
        self.tempo = Some(tempo);
        self
    }

    /// The same, with words such as Allegro over it, in front of its new tempo if it has one; alone
    /// they are only drawn: the music stays as fast as it was
    pub fn with_tempo_words(mut self, words: &str) -> Event {
        self.tempo_words = Some(words.to_string());
        self
    }

    /// The same, with words over the staff that start where it does, or at the barline in front of
    /// it, such as Trio
    pub fn with_words_before(mut self, words: &str) -> Event {
        self.words_before = Some(words.to_string());
        self
    }

    /// The same, with the rehearsal mark of this number at its start: 1 is A
    pub fn with_mark(mut self, number: u32) -> Event {
        self.mark = Some(Mark::Number(number));
        self
    }

    /// The same, with a rehearsal mark that has words of its own, such as Solo
    pub fn with_mark_words(mut self, words: &str) -> Event {
        self.mark = Some(Mark::Words(words.to_string()));
        self
    }

    /// The same, with a new key from here on
    pub fn with_key(mut self, key: Key) -> Event {
        self.key = Some(key);
        self
    }

    /// The same, on another staff of its score from here on, where 0 is the highest one: that is
    /// where the notes are written, but they still belong to the music of their own staff
    ///
    /// The other voices start on their own staff, wherever the first one is
    pub fn with_staff(mut self, staff: usize) -> Event {
        self.staff = Some(staff);
        self
    }

    /// The same, with a new clef from here on
    pub fn with_clef(mut self, clef: Clef) -> Event {
        self.clef = Some(clef);
        self
    }

    /// The same, with a new time signature from here on, in all staves of its score; it is at the
    /// start of a bar
    pub fn with_time(mut self, time: Time) -> Event {
        self.time = Some(time);
        self
    }

    /// The same, where time signatures start to be written as numbers, also 4/4 and 2/2, or with
    /// false as a C again; it is for all staves of its score, and changes none that is before it
    pub fn with_numeric_times(mut self, is_numeric: bool) -> Event {
        self.numeric_times = Some(is_numeric);
        self
    }

    /// The same, with these small notes just before it; it is a note or chord
    pub fn with_grace(mut self, grace: Grace) -> Event {
        self.grace = Some(grace);
        self
    }

    /// The same, where another voice starts on the same staff: these events are played one after
    /// another while the event itself, and those after it, go on as the first voice
    ///
    /// Used once it adds the second voice, and used again the third and the fourth; each ends
    /// together with one of the events of the first, and starts no other voices
    pub fn with_voice(mut self, events: Vec<Event>) -> Event {
        self.other_voices.push(events);
        self
    }

    /// The same with only these voices next to the first one
    pub(crate) fn with_other_voices(mut self, voices: Vec<Vec<Event>>) -> Event {
        self.other_voices = voices;
        self
    }

    /// The same, where the bar that it is in ends so long after its start, in all staves; at the
    /// start of the music this is the pickup of its staff instead
    pub fn with_partial(mut self, length: Length) -> Event {
        self.partial = Some(length);
        self
    }

    /// The same, as the first event of a cadenza: free music without bars, in all staves
    pub fn cadenza_start(mut self) -> Event {
        self.starts_cadenza = true;
        self
    }

    /// The same, as the last event of a cadenza
    pub fn cadenza_end(mut self) -> Event {
        self.ends_cadenza = true;
        self
    }

    /// The same, with a repeat sign before it: the next repeat sign that ends a repeat goes back
    /// to here
    ///
    /// Used once more for each repeat inside that one that starts here too
    pub fn repeat_start(mut self) -> Event {
        self.repeat_starts += 1;
        self
    }

    /// The same, with a repeat sign after it: what is between the two signs is played this many
    /// times in all
    ///
    /// Used once more for each repeat around that one that ends here too
    pub fn repeat_end(mut self, passes: u32) -> Event {
        self.repeat_passes.push(passes);
        self
    }

    /// The same, as the first event of an ending: the repeat it belongs to started before it, and
    /// the endings of one repeat follow each other
    ///
    /// Each of them starts a bar, even when the one before it is shorter than its bars
    pub fn ending_start(mut self, ending: Ending) -> Event {
        self.ending = Some(ending);
        self
    }

    /// The same, as the last event of an ending; used once more for each one around it that ends
    /// here too
    pub fn ending_end(mut self) -> Event {
        self.ending_ends += 1;
        self
    }

    /// The same, without repeat signs around it and in no ending
    pub(crate) fn without_repeat(&self) -> Event {
        let mut plain = self.clone();
        plain.repeat_starts = 0;
        plain.repeat_passes = Vec::new();
        plain.ending = None;
        plain.ending_ends = 0;
        plain
    }

    /// A rest as long as this event, with the dynamic and hairpins that it has, as these are for
    /// all voices of a staff, and the end of a trill, which may have started on this staff
    pub(crate) fn silent(&self) -> Event {
        let mut silent = Event::rest(self.length);
        silent.bar_rest = self.bar_rest;
        silent.dynamic = self.dynamic;
        silent.hairpin = self.hairpin;
        silent.hairpin_word = self.hairpin_word;
        silent.has_hairpin_end = self.has_hairpin_end;
        silent.is_in_voices = self.is_in_voices;
        silent.ends_trill_line = self.ends_trill_line;
        silent
    }

    /// The same, where the notes start to be written this many octaves lower than they sound, under
    /// a bracket with an 8, 15 or 22; below 0 they are written higher, over one, and with 0 as they
    /// sound; at most three octaves can be drawn
    pub fn with_ottava(mut self, octaves: i32) -> Event {
        self.ottava = Some(octaves);
        self
    }

    /// The same, with these small notes at its end, such as after a trill; it is a note or chord
    pub fn with_after_grace(mut self, after_grace: Grace) -> Event {
        self.after_grace = Some(after_grace);
        self
    }

    /// The same, with this breath mark after it
    pub fn with_breath_after(mut self, breath: BreathMark) -> Event {
        self.breath = Some(breath);
        self
    }

    /// The same, as the last event of its line of music, in all staves of a score; it must be the
    /// last one of its bar
    pub fn with_line_break_after(mut self) -> Event {
        self.has_line_break = true;
        self
    }

    /// The same, but the next line is on a new page too, where there are pages
    pub fn with_page_break_after(mut self) -> Event {
        self.has_page_break = true;
        self.with_line_break_after()
    }

    /// The same, with this sign at the barline after it
    pub fn with_sign_after(mut self, sign: JumpSign) -> Event {
        self.sign_after = Some(sign);
        self
    }

    /// The same, with words over the staff that end where it does, such as D.S. al Coda
    pub fn with_words_after(mut self, words: &str) -> Event {
        self.words_after = Some(words.to_string());
        self
    }

    /// The same, with this barline right after it, in place of the usual one if there is one; it is
    /// for all staves of a score
    pub fn with_barline_after(mut self, barline: Barline) -> Event {
        self.barline = Some(barline);
        self
    }

    /// The same, held on into the next note or chord: each pitch that the next one has too
    pub fn tied(mut self) -> Event {
        self.is_tied = true;
        self
    }

    /// The same, with a short tie to nothing after each of its notes, which asks to let them ring
    /// on; it is only drawn: when played they are as long as they were
    pub fn with_open_tie_after(mut self) -> Event {
        self.has_open_tie_after = true;
        self
    }

    /// The same, with a short tie from nothing before each of its notes, such as at the start of a
    /// second ending, where the note that they go on from is not the one before them; it is only
    /// drawn: when played they start again
    pub fn with_open_tie_before(mut self) -> Event {
        self.has_open_tie_before = true;
        self
    }

    /// The same, with its notes played one after another, the lowest first; it is only drawn: when
    /// played they still start together
    pub fn with_arpeggio(mut self) -> Event {
        self.has_arpeggio = true;
        self
    }

    /// The same, sliding on to the next note or chord; it is only drawn: when played it sounds
    /// the same
    pub fn with_slide(mut self) -> Event {
        self.slides = true;
        self
    }

    /// The same, as the first one under a beam: see [`Event::starts_beam`]
    pub fn beam_start(mut self) -> Event {
        self.starts_beam = true;
        self
    }

    /// The same, as the last one under that beam
    pub fn beam_end(mut self) -> Event {
        self.ends_beam = true;
        self
    }

    /// The same, with a flag and no beam
    pub fn without_beam(mut self) -> Event {
        self.has_no_beam = true;
        self
    }

    /// The same, with a slur from it to the next event that ends one
    pub fn slur_start(mut self) -> Event {
        self.starts_slur = true;
        self
    }

    /// The same, with the slur before it ending here; it may start the next one too
    pub fn slur_end(mut self) -> Event {
        self.ends_slur = true;
        self
    }

    /// The same, with a longer slur, around others, from it to the next event that ends one
    pub fn phrase_start(mut self) -> Event {
        self.starts_phrase = true;
        self
    }

    /// The same, with that slur ending here; it may start the next one too
    pub fn phrase_end(mut self) -> Event {
        self.ends_phrase = true;
        self
    }

    /// The same, with a trill from it up to the next event that ends one, which is not in it
    pub fn trill_line_start(mut self) -> Event {
        self.starts_trill_line = true;
        self
    }

    /// The same, with the trill before it ending here; it may start the next one too
    pub fn trill_line_end(mut self) -> Event {
        self.ends_trill_line = true;
        self
    }

    /// The same, with these words, such as rit., and a dashed line from it to the next event that
    /// ends one; they do not change the tempo
    pub fn words_line_start(mut self, words: &str) -> Event {
        self.words_with_line = Some(words.to_string());
        self
    }

    /// The same, with the dashed line before it ending here; it may start the next one too
    pub fn words_line_end(mut self) -> Event {
        self.ends_words_line = true;
        self
    }

    /// The same, this loud, and so is what follows until the next dynamic, unless it is a sudden
    /// one: see [`Dynamic::is_sudden`]
    pub fn with_dynamic(mut self, dynamic: Dynamic) -> Event {
        self.dynamic = Some(dynamic);
        self
    }

    /// The same, getting louder or softer until the next event that ends a hairpin
    pub fn hairpin_start(mut self, hairpin: Hairpin) -> Event {
        self.hairpin = Some(hairpin);
        self
    }

    /// The same as [`Event::hairpin_start`], but drawn as this word and a dashed line
    pub fn hairpin_word_start(mut self, word: HairpinWord) -> Event {
        self.hairpin = Some(word.hairpin());
        self.hairpin_word = Some(word);
        self
    }

    /// The same, with the hairpin before it ending here; it may start the next one too
    pub fn hairpin_end(mut self) -> Event {
        self.has_hairpin_end = true;
        self
    }

    /// The same, with this pedal of the piano going down here until it goes up again; an event
    /// with both has it go up first
    pub fn pedal_down(mut self, pedal: Pedal) -> Event {
        self.pressed_pedals.push(pedal);
        self
    }

    /// The same, with this pedal going up here, which ends the notes that only it held
    pub fn pedal_up(mut self, pedal: Pedal) -> Event {
        self.lifted_pedals.push(pedal);
        self
    }

    /// Moves what the pedals do at the other event, which starts at the same time, to this one
    pub fn take_pedals(&mut self, other: &mut Event) {
        for pedal in other.lifted_pedals.drain(..) {
            if !self.lifted_pedals.contains(&pedal) {
                self.lifted_pedals.push(pedal);
            }
        }
        for pedal in other.pressed_pedals.drain(..) {
            if !self.pressed_pedals.contains(&pedal) {
                self.pressed_pedals.push(pedal);
            }
        }
    }

    /// The same, held for as long as the musicians like; it is only drawn: when played it is not
    /// longer
    pub fn with_fermata(mut self, fermata: Fermata) -> Event {
        self.fermata = Some(fermata);
        self
    }

    /// The same, played with this stroke of the bow; it is only drawn: when played it sounds
    /// the same
    pub fn bowed(mut self, bow: Bow) -> Event {
        self.bow = Some(bow);
        self
    }

    /// The same, played with this finger, or with one more for a chord: 1 to 5, or 0 for none, as
    /// on an open string; it is only drawn
    pub fn with_finger(mut self, finger: u8) -> Event {
        self.fingers.push(finger);
        self
    }

    /// The same, with a finger for one note of the chord: that of `pitches()[note]`
    pub fn with_note_finger(mut self, note: usize, finger: u8) -> Event {
        self.note_fingers.push(NoteFinger { note, finger });
        self
    }

    /// The same, with the accidental of `pitches()[note]` drawn in any case, maybe in parentheses
    pub fn with_shown_accidental(mut self, note: usize, has_parentheses: bool) -> Event {
        self.shown_accidentals.push(ShownAccidental {
            note,
            has_parentheses,
        });
        self
    }

    /// The same, with words such as pizz. over it, or over those it has there already;
    /// they are only drawn
    pub fn with_text_over(mut self, words: &str) -> Event {
        self.texts_over.push(words.to_string());
        self
    }

    /// The same, with words under it, or under those it has there already
    pub fn with_text_under(mut self, words: &str) -> Event {
        self.texts_under.push(words.to_string());
        self
    }

    /// The same, with this sign over it too; it is only drawn: when played it sounds the same
    pub fn with_technique(mut self, technique: Technique) -> Event {
        self.techniques.push(technique);
        self
    }

    /// The same, but struck again and again for as long as it lasts: a quarter with a tremolo of
    /// sixteenths sounds like four of them; `each` is shorter than the note
    pub fn with_tremolo(mut self, each: Duration) -> Event {
        self.tremolo = Some(each);
        self
    }

    /// The same, played this way too
    pub fn articulated(mut self, articulation: Articulation) -> Event {
        self.articulations.push(articulation);
        self
    }

    /// The same, with this sign of it on this side, wherever it would be otherwise
    pub fn on_side(mut self, sign: Sign, side: Side) -> Event {
        self.sides.push((sign, side));
        self
    }

    pub fn pitches(&self) -> &[Pitch] {
        &self.pitches
    }

    /// How it is written: a rest that fills its bar is a whole one, however long it lasts
    pub fn length(&self) -> Length {
        self.length
    }

    /// How long it lasts, in the ticks of [`Duration::ticks`]
    pub fn ticks(&self) -> u32 {
        match self.bar_rest {
            Some(time) => time.bar_ticks(),
            None => self.length.ticks(),
        }
    }

    /// None when it is as fast as what comes before it
    pub fn tempo(&self) -> Option<Tempo> {
        self.tempo
    }

    /// None when no words are over it
    pub fn tempo_words(&self) -> Option<&str> {
        self.tempo_words.as_deref()
    }

    /// The words over the staff that start where it does
    pub fn words_before(&self) -> Option<&str> {
        self.words_before.as_deref()
    }

    /// The rehearsal mark at its start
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

    /// How long the longest of those voices goes on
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

    /// How many repeats start with it, one inside another
    pub fn repeat_starts(&self) -> u32 {
        self.repeat_starts
    }

    /// How many times each repeat that ends after it is played, the innermost one first; those
    /// that have endings are not among them
    pub fn repeat_passes(&self) -> &[u32] {
        &self.repeat_passes
    }

    /// The ending that starts here
    pub fn ending(&self) -> Option<Ending> {
        self.ending
    }

    /// How many endings end after it, one inside another
    pub fn ending_ends(&self) -> u32 {
        self.ending_ends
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

    /// The breath mark after it; None without one
    pub fn breath(&self) -> Option<BreathMark> {
        self.breath
    }

    /// Whether a new line of music starts after it
    pub fn has_line_break(&self) -> bool {
        self.has_line_break
    }

    /// Whether that line is on a new page
    pub fn has_page_break(&self) -> bool {
        self.has_page_break
    }

    pub fn sign_after(&self) -> Option<JumpSign> {
        self.sign_after
    }

    /// The words over the staff that end where it does
    pub fn words_after(&self) -> Option<&str> {
        self.words_after.as_deref()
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

    /// Whether it is a rest that is not drawn
    pub fn is_skip(&self) -> bool {
        self.is_skip
    }

    /// Also when it is not drawn
    pub fn is_rest(&self) -> bool {
        self.pitches.is_empty()
    }

    pub fn is_tied(&self) -> bool {
        self.is_tied
    }

    /// Whether its notes have a short tie to nothing after them
    pub fn has_open_tie_after(&self) -> bool {
        self.has_open_tie_after
    }

    /// Whether its notes have a short tie from nothing before them
    pub fn has_open_tie_before(&self) -> bool {
        self.has_open_tie_before
    }

    pub fn has_arpeggio(&self) -> bool {
        self.has_arpeggio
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

    pub fn starts_slur(&self) -> bool {
        self.starts_slur
    }

    pub fn ends_slur(&self) -> bool {
        self.ends_slur
    }

    /// The same for a longer slur, around others
    pub fn starts_phrase(&self) -> bool {
        self.starts_phrase
    }

    pub fn ends_phrase(&self) -> bool {
        self.ends_phrase
    }

    /// Whether a trill starts here that goes on up to a later event
    pub fn starts_trill_line(&self) -> bool {
        self.starts_trill_line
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

    /// The hairpin that starts here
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

    pub fn shown_accidentals(&self) -> &[ShownAccidental] {
        &self.shown_accidentals
    }

    /// The words over it, from the nearest to the farthest
    pub fn texts_over(&self) -> &[String] {
        &self.texts_over
    }

    /// The same under it
    pub fn texts_under(&self) -> &[String] {
        &self.texts_under
    }

    pub fn techniques(&self) -> &[Technique] {
        &self.techniques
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

    /// How many lines through its stem show the tremolo, besides the flags or beams that it has: a
    /// quarter with a tremolo of sixteenths has 2, and an eighth 1; 0 without a tremolo
    pub fn tremolo_lines(&self) -> u32 {
        match self.tremolo {
            Some(each) => each.beams().saturating_sub(self.length.duration.beams()),
            None => 0,
        }
    }

    /// Every stroke of its tremolo as an event of its own; only the event itself when it has none,
    /// or one that does not fill it exactly
    ///
    /// Each stroke is as short as the event's articulations say, but only the first one is harder
    pub fn strokes(&self) -> Vec<Event> {
        let Some(each) = self.tremolo else {
            return vec![self.clone()];
        };
        let stroke = self.length.before_end(each);
        // A tuplet that ends with the event ends with its last stroke
        let last = Length {
            duration: each,
            dots: 0,
            ..self.length
        };
        let count = self.ticks() / stroke.ticks();
        if count == 0 || count * stroke.ticks() != self.ticks() {
            return vec![self.clone()];
        }
        let mut lengths = vec![stroke; count as usize - 1];
        lengths.push(last);

        let mut strokes = self.pieces(&lengths);
        let last_index = strokes.len() - 1;
        for (index, stroke) in strokes.iter_mut().enumerate() {
            stroke.tremolo = None;
            if index < last_index {
                stroke.is_tied = false;
            }
            if index > 0 {
                for &articulation in &self.articulations {
                    if !articulation.is_harder() {
                        stroke.articulations.push(articulation);
                    }
                }
            }
        }
        strokes
    }

    /// In the order they are written
    pub fn articulations(&self) -> &[Articulation] {
        &self.articulations
    }

    /// The pitches that are held on into `next`: none unless this event is tied
    pub fn held_into(&self, next: &Event) -> Vec<Pitch> {
        let mut held: Vec<Pitch> = Vec::new();
        if !self.is_tied {
            return held;
        }
        for &pitch in &self.pitches {
            if next.pitches.contains(&pitch) {
                held.push(pitch);
            }
        }
        held
    }

    /// The same event as several, one after another, with these lengths: a note or chord is tied
    /// from each to the next, and the last one is tied on as the event itself was; the first one
    /// has its other voices, grace notes, tempo, mark, key, clef, staff, octave sign, time
    /// signature, dynamic, hairpins, pedals, bow stroke, fingers, shown accidentals, techniques,
    /// arpeggio, open tie before it and articulations, and the last one its fermata, slide, open
    /// tie after it, small notes at its end, breath mark, line break and barline;
    /// repeat signs and endings stay around all of them, and each has its tremolo
    ///
    /// A slur goes over all of them, but where one slur ends and another starts they do not
    /// overlap: the first one ends at the first piece, and the second one starts at the last;
    /// other lines start at the first piece, and those before them end there
    pub(crate) fn pieces(&self, lengths: &[Length]) -> Vec<Event> {
        let has_both = self.starts_slur && self.ends_slur;
        let has_both_phrases = self.starts_phrase && self.ends_phrase;
        let mut pieces: Vec<Event> = Vec::new();
        for (index, &length) in lengths.iter().enumerate() {
            let is_first = index == 0;
            let is_last = index == lengths.len() - 1;
            let starts_here = if has_both { is_last } else { is_first };
            let ends_here = if has_both { is_first } else { is_last };
            let starts_phrase = if has_both_phrases { is_last } else { is_first };
            let ends_phrase = if has_both_phrases { is_first } else { is_last };
            pieces.push(Event {
                pitches: self.pitches.clone(),
                length,
                bar_rest: None,
                is_skip: self.is_skip,
                tempo: if is_first { self.tempo } else { None },
                mark: if is_first { self.mark.clone() } else { None },
                words_before: if is_first {
                    self.words_before.clone()
                } else {
                    None
                },
                tempo_words: if is_first {
                    self.tempo_words.clone()
                } else {
                    None
                },
                key: if is_first { self.key } else { None },
                clef: if is_first { self.clef } else { None },
                staff: if is_first { self.staff } else { None },
                time: if is_first { self.time } else { None },
                numeric_times: if is_first { self.numeric_times } else { None },
                ottava: if is_first { self.ottava } else { None },
                grace: if is_first { self.grace.clone() } else { None },
                other_voices: if is_first {
                    self.other_voices.clone()
                } else {
                    Vec::new()
                },
                is_in_voices: self.is_in_voices,
                partial: if is_first { self.partial } else { None },
                starts_cadenza: self.starts_cadenza && is_first,
                ends_cadenza: self.ends_cadenza && is_last,
                repeat_starts: if is_first { self.repeat_starts } else { 0 },
                repeat_passes: if is_last {
                    self.repeat_passes.clone()
                } else {
                    Vec::new()
                },
                ending: if is_first { self.ending } else { None },
                ending_ends: if is_last { self.ending_ends } else { 0 },
                after_grace: if is_last {
                    self.after_grace.clone()
                } else {
                    None
                },
                breath: if is_last { self.breath } else { None },
                has_line_break: self.has_line_break && is_last,
                has_page_break: self.has_page_break && is_last,
                sign_after: if is_last { self.sign_after } else { None },
                words_after: if is_last {
                    self.words_after.clone()
                } else {
                    None
                },
                barline: if is_last { self.barline } else { None },
                is_tied: self.is_tied || !is_last && !self.is_rest(),
                slides: self.slides && is_last,
                has_arpeggio: self.has_arpeggio && is_first,
                has_open_tie_after: self.has_open_tie_after && is_last,
                has_open_tie_before: self.has_open_tie_before && is_first,
                starts_beam: self.starts_beam && is_first,
                ends_beam: self.ends_beam && is_last,
                has_no_beam: self.has_no_beam,
                starts_slur: self.starts_slur && starts_here,
                ends_slur: self.ends_slur && ends_here,
                starts_phrase: self.starts_phrase && starts_phrase,
                ends_phrase: self.ends_phrase && ends_phrase,
                starts_trill_line: self.starts_trill_line && is_first,
                ends_trill_line: self.ends_trill_line && is_first,
                words_with_line: if is_first {
                    self.words_with_line.clone()
                } else {
                    None
                },
                ends_words_line: self.ends_words_line && is_first,
                dynamic: if is_first { self.dynamic } else { None },
                hairpin: if is_first { self.hairpin } else { None },
                hairpin_word: if is_first { self.hairpin_word } else { None },
                has_hairpin_end: self.has_hairpin_end && is_first,
                lifted_pedals: if is_first {
                    self.lifted_pedals.clone()
                } else {
                    Vec::new()
                },
                pressed_pedals: if is_first {
                    self.pressed_pedals.clone()
                } else {
                    Vec::new()
                },
                fermata: if is_last { self.fermata } else { None },
                bow: if is_first { self.bow } else { None },
                fingers: if is_first {
                    self.fingers.clone()
                } else {
                    Vec::new()
                },
                note_fingers: if is_first {
                    self.note_fingers.clone()
                } else {
                    Vec::new()
                },
                shown_accidentals: if is_first {
                    self.shown_accidentals.clone()
                } else {
                    Vec::new()
                },
                texts_over: if is_first {
                    self.texts_over.clone()
                } else {
                    Vec::new()
                },
                texts_under: if is_first {
                    self.texts_under.clone()
                } else {
                    Vec::new()
                },
                techniques: if is_first {
                    self.techniques.clone()
                } else {
                    Vec::new()
                },
                tremolo: self.tremolo,
                sides: self.sides.clone(),
                articulations: if is_first {
                    self.articulations.clone()
                } else {
                    Vec::new()
                },
            });
        }
        pieces
    }
}
