/// One syllable of lyrics, which is sung to a note
#[derive(Clone, PartialEq, Eq, Debug)]
pub struct Syllable {
    /// Which verse it is in, counted from 0; each verse is a line under the one before it
    pub verse: usize,
    pub text: String,
    pub end: SyllableEnd,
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
    /// [`crate::Event::held_in_verse`]
    Extender,
}
