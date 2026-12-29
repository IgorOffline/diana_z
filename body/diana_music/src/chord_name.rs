use crate::{Accidental, Duration, Event, Length, Letter, Passage};

/// How a chord is named over the staff, such as Dm⁷ or C/E; one without a root is N.C., for no
/// chord
#[derive(Clone, PartialEq, Eq, Debug)]
pub struct ChordName {
    pub root: Option<(Letter, Accidental)>,
    /// Right after the root: m for minor, + for augmented, or nothing
    pub quality: String,
    /// Smaller and higher after that, one after another
    pub raised: Vec<ChordRaised>,
    /// The note in the bass, after a slash
    pub bass: Option<(Letter, Accidental)>,
}

/// What is written smaller and higher after the root of a chord name
#[derive(Clone, PartialEq, Eq, Debug)]
pub enum ChordRaised {
    Words(String),
    Sign(ChordSign),
}

#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub enum ChordSign {
    /// A small circle
    Diminished,
    /// A circle with a slash through it
    HalfDiminished,
    /// A triangle
    MajorSeventh,
}

impl ChordName {
    pub fn of(letter: Letter, accidental: Accidental) -> ChordName {
        ChordName {
            root: Some((letter, accidental)),
            quality: String::new(),
            raised: Vec::new(),
            bass: None,
        }
    }

    pub fn no_chord() -> ChordName {
        ChordName {
            root: None,
            quality: String::new(),
            raised: Vec::new(),
            bass: None,
        }
    }

    pub fn with_quality(mut self, quality: &str) -> ChordName {
        self.quality = quality.to_string();
        self
    }

    pub fn with_raised_words(mut self, words: &str) -> ChordName {
        self.raised.push(ChordRaised::Words(words.to_string()));
        self
    }

    pub fn with_raised(mut self, sign: ChordSign) -> ChordName {
        self.raised.push(ChordRaised::Sign(sign));
        self
    }

    pub fn over(mut self, letter: Letter, accidental: Accidental) -> ChordName {
        self.bass = Some((letter, accidental));
        self
    }
}

/// The chords as they are played, one passage after another: a chord that a passage ends in is
/// cut there, and where a passage starts in a chord, it is not struck again
pub(crate) fn played_chords(events: &[Event], passages: &[Passage]) -> Vec<Event> {
    let mut played: Vec<Event> = Vec::new();
    for passage in passages {
        let end = passage.start + passage.ticks;
        let mut start = 0;
        for event in events {
            let from = start.max(passage.start);
            let to = (start + event.ticks()).min(end);
            if from < to {
                let lengths = lengths_of(to - from);
                if from > start {
                    for length in lengths {
                        played.push(Event::skip(length));
                    }
                } else if to < start + event.ticks() {
                    played.extend(event.pieces(&lengths));
                } else {
                    played.push(event.clone());
                }
            }
            start += event.ticks();
        }
    }
    played
}

/// Lengths that are as long together, from the longest down
fn lengths_of(ticks: u32) -> Vec<Length> {
    let durations = [
        Duration::DoubleWhole,
        Duration::Whole,
        Duration::Half,
        Duration::Quarter,
        Duration::Eighth,
        Duration::Sixteenth,
        Duration::ThirtySecond,
        Duration::SixtyFourth,
        Duration::HundredTwentyEighth,
        Duration::TwoHundredFiftySixth,
    ];
    let mut lengths: Vec<Length> = Vec::new();
    let mut left = ticks;
    for duration in durations {
        while left >= duration.ticks() {
            lengths.push(Length::new(duration, 0));
            left -= duration.ticks();
        }
    }
    lengths
}
