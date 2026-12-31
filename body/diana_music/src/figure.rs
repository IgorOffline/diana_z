use crate::{Accidental, Length};

/// Figured bass at a staff: numbers that tell a player which chords go with the bass notes; they
/// are only drawn, not played
#[derive(Clone, PartialEq, Eq, Debug)]
pub struct FigureLine {
    /// The place of the staff that it is at, from 0
    pub staff: usize,
    pub is_under: bool,
    /// One after another from the start of the music on
    pub stacks: Vec<FigureStack>,
}

/// The figures that come together, from the top down, such as 6 over 4; none for a silence
#[derive(Clone, PartialEq, Eq, Debug)]
pub struct FigureStack {
    pub length: Length,
    pub figures: Vec<Figure>,
    /// Whether a figure that was in the stack before too is a line here, in the row it had there
    pub has_lines: bool,
}

/// One number of figured bass with its signs, or words, or an accidental alone, or an empty row
#[derive(Clone, PartialEq, Eq, Debug, Default)]
pub struct Figure {
    pub number: Option<u32>,
    /// In place of a number, such as "t.s."; empty without any
    pub words: String,
    /// In front of the number; a natural is drawn too
    pub accidental: Option<Accidental>,
    /// Whether there are brackets around only its accidental
    pub has_bracketed_accidental: bool,
    pub sign: Option<FigureSign>,
    /// Whether a bracket starts here, which goes down to the figure that ends it
    pub starts_bracket: bool,
    pub ends_bracket: bool,
    /// Whether it is written out even where it could be a line
    pub is_written_again: bool,
}

/// What raises or lowers a number of figured bass
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub enum FigureSign {
    /// A line through it, up to the right
    Slash,
    /// Down to the right, or only through the end of a 6, 7 or 9
    Backslash,
    /// In front of it
    Plus,
}

impl Figure {
    pub fn number(number: u32) -> Figure {
        Figure {
            number: Some(number),
            ..Figure::default()
        }
    }

    pub fn words(words: &str) -> Figure {
        Figure {
            words: String::from(words),
            ..Figure::default()
        }
    }

    /// An empty row, or an accidental without a number once it has one
    pub fn empty() -> Figure {
        Figure::default()
    }

    pub fn with_accidental(self, accidental: Accidental) -> Figure {
        Figure {
            accidental: Some(accidental),
            ..self
        }
    }

    pub fn with_bracketed_accidental(self, accidental: Accidental) -> Figure {
        Figure {
            accidental: Some(accidental),
            has_bracketed_accidental: true,
            ..self
        }
    }

    pub fn with_sign(self, sign: FigureSign) -> Figure {
        Figure {
            sign: Some(sign),
            ..self
        }
    }

    pub fn bracket_start(self) -> Figure {
        Figure {
            starts_bracket: true,
            ..self
        }
    }

    pub fn bracket_end(self) -> Figure {
        Figure {
            ends_bracket: true,
            ..self
        }
    }

    pub fn written_again(self) -> Figure {
        Figure {
            is_written_again: true,
            ..self
        }
    }

    /// Whether both look the same, whatever brackets are around them
    pub fn is_like(&self, other: &Figure) -> bool {
        self.number == other.number
            && self.words == other.words
            && self.accidental == other.accidental
            && self.sign == other.sign
    }
}
