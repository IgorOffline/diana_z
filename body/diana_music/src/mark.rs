use crate::{MarkLook, MarkSide, SignOffset, TextPart};

/// A rehearsal mark: the players find their place by it
#[derive(Clone, PartialEq, Eq, Debug)]
pub enum Mark {
    /// 1 is A
    Number(u32),
    /// Words of its own, such as Solo
    Words(Vec<TextPart>),
}

/// No I, as it looks like a 1
const LETTERS: &[u8] = b"ABCDEFGHJKLMNOPQRSTUVWXYZ";

impl Mark {
    /// As it is written: A to Z in bold, then AA, AB and so on, or its words
    pub fn parts(&self) -> Vec<TextPart> {
        let mut rest = match self {
            Mark::Number(number) => *number as usize,
            Mark::Words(words) => return words.clone(),
        };
        let mut text = String::new();
        while rest > 0 {
            let letter = LETTERS[(rest - 1) % LETTERS.len()];
            text.insert(0, char::from(letter));
            rest = (rest - 1) / LETTERS.len();
        }
        vec![TextPart::new(&text).bold()]
    }
}

/// A rehearsal mark after the last note, at the end of the music
#[derive(Clone, PartialEq, Eq, Debug)]
pub struct EndMark {
    pub mark: Mark,
    pub look: MarkLook,
}

impl EndMark {
    pub fn new(mark: Mark) -> EndMark {
        EndMark {
            mark,
            look: MarkLook::default(),
        }
    }

    /// The same, with this part of it at the last barline instead of its middle
    pub fn at_side(mut self, side: MarkSide) -> EndMark {
        self.look.side = Some(side);
        self
    }

    /// The same under all staves, and not over them
    pub fn under(mut self) -> EndMark {
        self.look.is_under = true;
        self
    }

    pub fn with_offset(mut self, offset: SignOffset) -> EndMark {
        self.look.offset = offset;
        self
    }
}
