use crate::{Accidental, Color, Duration, FretDiagram, Technique};

/// Words of one style over or under a note, with a space before the next ones; or a group of such
/// parts, for example in a box
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct TextPart {
    pub kind: TextKind,
    /// Empty for a group, a sign and a note
    pub words: String,
    /// Those of a group; empty for all others
    pub parts: Vec<TextPart>,
    pub is_bold: bool,
    pub is_italic: bool,
    /// Whether it is a dynamic such as f, in the letters of dynamics: f, m, n, p, r, s and z
    pub is_dynamic: bool,
    /// Whether its digits are those of fingers over a note, as large as there at size -5
    pub is_finger: bool,
    /// Each step is about an eighth larger, and six are twice as large; 0 is that of plain words.
    /// For a line or column it is how far its words or lines are apart, and for other groups the
    /// size of the letters around them
    pub size: i8,
    /// The grid of a [`TextKind::Diagram`]; None for all others
    pub diagram: Option<FretDiagram>,
    /// None for that of what is around it
    pub color: Option<Color>,
}

/// What a [`TextPart`] is: words, or how the parts of a group are together
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum TextKind {
    Words,
    /// After each other, with a space between them
    Line,
    /// After each other without a space
    Joined,
    /// Under each other, all starting at the same place
    Column,
    /// The same, also when they have a part that is [`TextKind::Centered`]
    LeftColumn,
    CenterColumn,
    RightColumn,
    Box,
    RoundedBox,
    Circle,
    /// On white, over whatever is there already
    Whiteout,
    Underline,
    /// Higher than the words around them, such as a 2 for a square; their own size is smaller
    Raised,
    Lowered,
    /// Their middle is where other words start; after others in a line they are as usual
    Centered,
    /// The same for another place in them: -100 is their start, 0 their middle and 100 their end
    Aligned(i32),
    /// To the right and up from where they would be, in hundredths of a staff space
    Moved {
        right: i32,
        up: i32,
    },
    /// Nothing but some room, in hundredths of a staff space; below 0 it goes back to the left
    Space(i32),
    /// Between parentheses that are as high as they are
    Parentheses,
    Sign(TextSign),
    /// Where the fingers go: its nut is on the line that the words stand on
    Diagram,
    /// A note such as the dotted quarter of a tempo
    Note {
        duration: Duration,
        dots: u8,
        is_stem_up: bool,
    },
}

/// A sign of the music font among words
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum TextSign {
    Accidental(Accidental),
    Technique(Technique),
    Fermata,
    TrebleClef,
    AltoClef,
    BassClef,
    CommonTime,
    CutTime,
    PedalDown,
    PedalUp,
}

impl TextPart {
    pub fn new(words: &str) -> TextPart {
        TextPart {
            kind: TextKind::Words,
            words: words.to_string(),
            parts: Vec::new(),
            is_bold: false,
            is_italic: false,
            is_dynamic: false,
            is_finger: false,
            size: 0,
            diagram: None,
            color: None,
        }
    }

    pub fn group(kind: TextKind, parts: Vec<TextPart>) -> TextPart {
        TextPart {
            kind,
            parts,
            ..TextPart::new("")
        }
    }

    pub fn sign(sign: TextSign) -> TextPart {
        TextPart::group(TextKind::Sign(sign), Vec::new())
    }

    pub fn diagram(diagram: FretDiagram) -> TextPart {
        TextPart {
            diagram: Some(diagram),
            ..TextPart::group(TextKind::Diagram, Vec::new())
        }
    }

    pub fn note(duration: Duration, dots: u8, is_stem_up: bool) -> TextPart {
        let kind = TextKind::Note {
            duration,
            dots,
            is_stem_up,
        };
        TextPart::group(kind, Vec::new())
    }

    pub fn bold(mut self) -> TextPart {
        self.is_bold = true;
        self
    }

    pub fn italic(mut self) -> TextPart {
        self.is_italic = true;
        self
    }

    pub fn dynamic(mut self) -> TextPart {
        self.is_dynamic = true;
        self
    }

    pub fn finger(mut self) -> TextPart {
        self.is_finger = true;
        self
    }

    pub fn with_color(mut self, color: Color) -> TextPart {
        self.color = Some(color);
        self
    }

    pub fn with_size(mut self, size: i8) -> TextPart {
        self.size = size;
        self
    }
}
