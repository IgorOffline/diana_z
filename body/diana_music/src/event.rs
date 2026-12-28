mod addition;
mod piece;

use crate::{
    Articulation, Barline, Bow, BreathMark, ChordName, Clef, Duration, Dynamic, Ending, Fermata,
    Grace, Hairpin, HairpinWord, JumpSign, Key, Length, Mark, NoteFinger, Pedal, Pitch,
    ShownAccidental, Side, Sign, Syllable, Technique, Tempo, Time,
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
    by_segno: bool,
    is_fine: bool,
    barline: Option<Barline>,
    after_grace: Option<Grace>,
    breath: Option<BreathMark>,
    has_line_break: bool,
    has_page_break: bool,
    sign_after: Option<JumpSign>,
    words_after: Option<String>,
    jump_after: Option<String>,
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
    syllables: Vec<Syllable>,
    held_verses: Vec<usize>,
    chord_name: Option<ChordName>,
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
            by_segno: false,
            is_fine: false,
            barline: None,
            after_grace: None,
            breath: None,
            has_line_break: false,
            has_page_break: false,
            sign_after: None,
            words_after: None,
            jump_after: None,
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
            syllables: Vec::new(),
            held_verses: Vec::new(),
            chord_name: None,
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
    pub fn bar_rest(time: Time) -> Event {
        let mut rest = Event::rest(Length::new(Duration::Whole, 0));
        rest.bar_rest = Some(time);
        rest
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

    pub fn tempo_words(&self) -> Option<&str> {
        self.tempo_words.as_deref()
    }

    pub fn words_before(&self) -> Option<&str> {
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

    pub fn ending(&self) -> Option<Ending> {
        self.ending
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

    pub fn sign_after(&self) -> Option<JumpSign> {
        self.sign_after
    }

    pub fn words_after(&self) -> Option<&str> {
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

    pub fn has_open_tie_after(&self) -> bool {
        self.has_open_tie_after
    }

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

    pub fn texts_under(&self) -> &[String] {
        &self.texts_under
    }

    /// The syllables of lyrics that are sung to it, one for each verse that has one here
    pub fn syllables(&self) -> &[Syllable] {
        &self.syllables
    }

    /// The verses whose syllable from a note before is held over this one, under a line
    pub fn held_verses(&self) -> &[usize] {
        &self.held_verses
    }

    /// The name of its chord, or N.C., in a [`crate::ChordLine`]
    pub fn chord_name(&self) -> Option<&ChordName> {
        self.chord_name.as_ref()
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

    pub fn articulations(&self) -> &[Articulation] {
        &self.articulations
    }
}
