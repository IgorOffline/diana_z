/// Words of one style over or under a note, with a space before the next ones
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct TextPart {
    pub words: String,
    pub is_bold: bool,
    pub is_italic: bool,
    /// Whether it is a dynamic such as f, in the letters of dynamics: f, m, n, p, r, s and z
    pub is_dynamic: bool,
    /// Each step is about an eighth larger, and six are twice as large; 0 is that of plain words
    pub size: i8,
}

impl TextPart {
    pub fn new(words: &str) -> TextPart {
        TextPart {
            words: words.to_string(),
            is_bold: false,
            is_italic: false,
            is_dynamic: false,
            size: 0,
        }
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

    pub fn with_size(mut self, size: i8) -> TextPart {
        self.size = size;
        self
    }
}
