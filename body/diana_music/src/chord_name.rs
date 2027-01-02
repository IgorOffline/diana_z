use crate::{Accidental, Duration, Event, FretDiagram, Length, Passage};

/// What a line of chords has at one of them: its name, or a grid that shows where the fingers go
#[derive(Clone, PartialEq, Eq, Debug)]
pub enum ChordLabel {
    Name(ChordName),
    Diagram(FretDiagram),
}

/// How a chord is named over or under a staff, such as Dm⁷ or C/E; one without a root is N.C., for
/// no chord
#[derive(Clone, PartialEq, Eq, Debug)]
pub struct ChordName {
    /// Its name, such as D or Re, and what is after that
    pub root: Option<(String, Accidental)>,
    /// Right after the root: m for minor, + for augmented, or nothing
    pub quality: String,
    /// Smaller and higher after that, one after another
    pub raised: Vec<ChordRaised>,
    /// The note in the bass, after a slash
    pub bass: Option<(String, Accidental)>,
    /// How many steps of size larger it is than usual, in hundredths; six steps are twice as large
    pub size: i32,
}

/// What is written smaller and higher after the root of a chord name
#[derive(Clone, PartialEq, Eq, Debug)]
pub enum ChordRaised {
    Words(String),
    Sign(ChordSign),
    /// A step with an accidental between its words and its number, such as add♭9
    Step {
        words: String,
        accidental: Accidental,
        number: String,
    },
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
    pub fn of(root: &str, accidental: Accidental) -> ChordName {
        ChordName {
            root: Some((root.to_string(), accidental)),
            quality: String::new(),
            raised: Vec::new(),
            bass: None,
            size: 0,
        }
    }

    pub fn no_chord() -> ChordName {
        ChordName {
            root: None,
            quality: String::new(),
            raised: Vec::new(),
            bass: None,
            size: 0,
        }
    }

    pub fn with_size(mut self, size: i32) -> ChordName {
        self.size = size;
        self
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

    pub fn with_raised_step(
        mut self,
        words: &str,
        accidental: Accidental,
        number: &str,
    ) -> ChordName {
        self.raised.push(ChordRaised::Step {
            words: words.to_string(),
            accidental,
            number: number.to_string(),
        });
        self
    }

    pub fn over(mut self, bass: &str, accidental: Accidental) -> ChordName {
        self.bass = Some((bass.to_string(), accidental));
        self
    }
}

/// The chords, or the notes of a staff for a part of the music, as they are played, one passage
/// after another: a chord that a passage ends in is cut there, and where a passage starts in a
/// chord, it is not struck again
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
