use crate::{Articulation, Clef, Dynamic, Ending, Hairpin, Key, Length, Pitch, Tempo, Time};

/// One thing a musician plays: a note, a chord or a rest, with its length
#[derive(Clone, PartialEq, Eq, Debug)]
pub struct Event {
    /// One for a note, more for a chord in the order they are written, and none for a rest
    pitches: Vec<Pitch>,
    length: Length,
    tempo: Option<Tempo>,
    key: Option<Key>,
    clef: Option<Clef>,
    time: Option<Time>,
    starts_repeat: bool,
    repeat_passes: Option<u32>,
    ending: Option<Ending>,
    ends_ending: bool,
    is_tied: bool,
    starts_slur: bool,
    ends_slur: bool,
    dynamic: Option<Dynamic>,
    hairpin: Option<Hairpin>,
    has_hairpin_end: bool,
    has_fermata: bool,
    articulations: Vec<Articulation>,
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
            tempo: None,
            key: None,
            clef: None,
            time: None,
            starts_repeat: false,
            repeat_passes: None,
            ending: None,
            ends_ending: false,
            is_tied: false,
            starts_slur: false,
            ends_slur: false,
            dynamic: None,
            hairpin: None,
            has_hairpin_end: false,
            has_fermata: false,
            articulations: Vec::new(),
        }
    }

    pub fn rest(length: Length) -> Event {
        Event::chord(Vec::new(), length)
    }

    /// The same, with a new tempo from here on
    pub fn with_tempo(mut self, tempo: Tempo) -> Event {
        self.tempo = Some(tempo);
        self
    }

    /// The same, with a new key from here on
    pub fn with_key(mut self, key: Key) -> Event {
        self.key = Some(key);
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

    /// The same, with a repeat sign before it, which the next one after an event goes back to
    pub fn repeat_start(mut self) -> Event {
        self.starts_repeat = true;
        self
    }

    /// The same, with a repeat sign after it: what is between the two signs is played this many
    /// times in all
    pub fn repeat_end(mut self, passes: u32) -> Event {
        self.repeat_passes = Some(passes);
        self
    }

    /// The same, as the first event of an ending: the repeat it belongs to started before it, and
    /// all of its endings follow each other
    ///
    /// Each of them starts a bar, even when the one before it is shorter than its bars
    pub fn ending_start(mut self, ending: Ending) -> Event {
        self.ending = Some(ending);
        self
    }

    /// The same, as the last event of an ending
    pub fn ending_end(mut self) -> Event {
        self.ends_ending = true;
        self
    }

    /// The same, without repeat signs around it and in no ending
    pub(crate) fn without_repeat(&self) -> Event {
        let mut plain = self.clone();
        plain.starts_repeat = false;
        plain.repeat_passes = None;
        plain.ending = None;
        plain.ends_ending = false;
        plain
    }

    /// The same, held on into the next note or chord: each pitch that the next one has too
    pub fn tied(mut self) -> Event {
        self.is_tied = true;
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

    /// The same, this loud, and so is what follows until the next dynamic
    pub fn with_dynamic(mut self, dynamic: Dynamic) -> Event {
        self.dynamic = Some(dynamic);
        self
    }

    /// The same, getting louder or softer until the next event that ends a hairpin
    pub fn hairpin_start(mut self, hairpin: Hairpin) -> Event {
        self.hairpin = Some(hairpin);
        self
    }

    /// The same, with the hairpin before it ending here; it may start the next one too
    pub fn hairpin_end(mut self) -> Event {
        self.has_hairpin_end = true;
        self
    }

    /// The same, held for as long as the musicians like; it is only drawn: when played it is not
    /// longer, as in LilyPond's MIDI files
    pub fn with_fermata(mut self) -> Event {
        self.has_fermata = true;
        self
    }

    /// The same, played this way too
    pub fn articulated(mut self, articulation: Articulation) -> Event {
        self.articulations.push(articulation);
        self
    }

    pub fn pitches(&self) -> &[Pitch] {
        &self.pitches
    }

    pub fn length(&self) -> Length {
        self.length
    }

    /// None when it is as fast as what comes before it
    pub fn tempo(&self) -> Option<Tempo> {
        self.tempo
    }

    /// None when it is in the same key as what comes before it
    pub fn key(&self) -> Option<Key> {
        self.key
    }

    /// None when it is in the same clef as what comes before it
    pub fn clef(&self) -> Option<Clef> {
        self.clef
    }

    /// None when it has the same time signature as what comes before it
    pub fn time(&self) -> Option<Time> {
        self.time
    }

    pub fn starts_repeat(&self) -> bool {
        self.starts_repeat
    }

    /// How many times the repeat that ends after it is played; None when none does
    pub fn repeat_passes(&self) -> Option<u32> {
        self.repeat_passes
    }

    /// The ending that starts here
    pub fn ending(&self) -> Option<Ending> {
        self.ending
    }

    pub fn ends_ending(&self) -> bool {
        self.ends_ending
    }

    pub fn is_rest(&self) -> bool {
        self.pitches.is_empty()
    }

    pub fn is_tied(&self) -> bool {
        self.is_tied
    }

    pub fn starts_slur(&self) -> bool {
        self.starts_slur
    }

    pub fn ends_slur(&self) -> bool {
        self.ends_slur
    }

    /// None when it is as loud as what comes before it
    pub fn dynamic(&self) -> Option<Dynamic> {
        self.dynamic
    }

    /// The hairpin that starts here
    pub fn hairpin(&self) -> Option<Hairpin> {
        self.hairpin
    }

    /// Whether a hairpin that is still open ends here: a dynamic and the next hairpin end it too
    pub fn ends_hairpin(&self) -> bool {
        self.has_hairpin_end || self.dynamic.is_some() || self.hairpin.is_some()
    }

    pub fn has_fermata(&self) -> bool {
        self.has_fermata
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
    /// has its tempo, key, clef, time signature, dynamic, hairpins and articulations, and the last
    /// one its fermata; repeat signs and endings stay around all of them
    ///
    /// A slur goes over all of them, but where one slur ends and another starts they do not
    /// overlap: the first one ends at the first piece, and the second one starts at the last
    pub(crate) fn pieces(&self, lengths: &[Length]) -> Vec<Event> {
        let has_both = self.starts_slur && self.ends_slur;
        let mut pieces: Vec<Event> = Vec::new();
        for (index, &length) in lengths.iter().enumerate() {
            let is_first = index == 0;
            let is_last = index == lengths.len() - 1;
            let starts_here = if has_both { is_last } else { is_first };
            let ends_here = if has_both { is_first } else { is_last };
            pieces.push(Event {
                pitches: self.pitches.clone(),
                length,
                tempo: if is_first { self.tempo } else { None },
                key: if is_first { self.key } else { None },
                clef: if is_first { self.clef } else { None },
                time: if is_first { self.time } else { None },
                starts_repeat: self.starts_repeat && is_first,
                repeat_passes: if is_last { self.repeat_passes } else { None },
                ending: if is_first { self.ending } else { None },
                ends_ending: self.ends_ending && is_last,
                is_tied: self.is_tied || !is_last && !self.is_rest(),
                starts_slur: self.starts_slur && starts_here,
                ends_slur: self.ends_slur && ends_here,
                dynamic: if is_first { self.dynamic } else { None },
                hairpin: if is_first { self.hairpin } else { None },
                has_hairpin_end: self.has_hairpin_end && is_first,
                has_fermata: self.has_fermata && is_last,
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
