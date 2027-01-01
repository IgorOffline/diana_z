use crate::TextPart;

/// One syllable of lyrics, which is sung to a note, or comes while one goes on
#[derive(Clone, PartialEq, Eq, Debug)]
pub struct Syllable {
    /// Which verse it is in, counted from 0; each verse is a line under the one before it, and the
    /// first ones may be over the staff: see [`crate::Staff::verses_over`]
    pub verse: usize,
    /// Its letters, whose parts may have styles of their own
    pub parts: Vec<TextPart>,
    pub end: SyllableEnd,
    /// Which part of it is at its note: -100 is its start, 0 its middle and 100 its end
    pub place: i32,
}

/// The number of a verse, such as 1., or other words in front of the syllable that it starts with
#[derive(Clone, PartialEq, Eq, Debug)]
pub struct VerseNumber {
    /// The verse it is in, as in [`Syllable::verse`]
    pub verse: usize,
    pub text: String,
}

/// What comes after a syllable
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub enum SyllableEnd {
    /// Nothing: the word ends there
    Plain,
    /// A hyphen to the next syllable of the same word
    Hyphen,
    /// A line under the notes that it is held for, which are marked with
    /// [`crate::Event::held_in_verse`]; a short one without any
    Extender,
}
