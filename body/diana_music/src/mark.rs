/// A rehearsal mark: the players find their place by it
#[derive(Clone, PartialEq, Eq, Debug)]
pub enum Mark {
    /// 1 is A
    Number(u32),
    /// Words of its own, such as Solo
    Words(String),
}

/// No I, as it looks like a 1
const LETTERS: &[u8] = b"ABCDEFGHJKLMNOPQRSTUVWXYZ";

impl Mark {
    /// As it is written: A to Z, then AA, AB and so on, or its words
    pub fn text(&self) -> String {
        let mut rest = match self {
            Mark::Number(number) => *number as usize,
            Mark::Words(words) => return words.clone(),
        };
        let mut text = String::new();
        // From the last letter to the first
        while rest > 0 {
            let letter = LETTERS[(rest - 1) % LETTERS.len()];
            text.insert(0, char::from(letter));
            rest = (rest - 1) / LETTERS.len();
        }
        text
    }
}
