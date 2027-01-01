use crate::{TextKind, TextPart};

/// What a rehearsal mark with a number is written in
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub enum MarkFigure {
    /// A to Z without an I, as it looks like a 1; then AA, AB and so on
    Letters,
    /// The same with an I
    Alphabet,
    Numbers,
}

/// What is around it
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub enum MarkFrame {
    None,
    Box,
    Circle,
}

/// How a rehearsal mark with a number is written, always in bold
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub struct MarkFormat {
    figure: MarkFigure,
    frame: MarkFrame,
}

impl MarkFormat {
    pub const fn new(figure: MarkFigure, frame: MarkFrame) -> MarkFormat {
        MarkFormat { figure, frame }
    }

    /// The mark of this number, where 1 is A
    pub fn parts(self, number: u32) -> Vec<TextPart> {
        let text = match self.figure {
            MarkFigure::Letters => letters(number, b"ABCDEFGHJKLMNOPQRSTUVWXYZ"),
            MarkFigure::Alphabet => letters(number, b"ABCDEFGHIJKLMNOPQRSTUVWXYZ"),
            MarkFigure::Numbers => number.to_string(),
        };
        let words = vec![TextPart::new(&text).bold()];
        match self.frame {
            MarkFrame::None => words,
            MarkFrame::Box => vec![TextPart::group(TextKind::Box, words)],
            MarkFrame::Circle => vec![TextPart::group(TextKind::Circle, words)],
        }
    }
}

fn letters(number: u32, alphabet: &[u8]) -> String {
    let mut rest = number as usize;
    let mut text = String::new();
    while rest > 0 {
        text.insert(0, char::from(alphabet[(rest - 1) % alphabet.len()]));
        rest = (rest - 1) / alphabet.len();
    }
    text
}
