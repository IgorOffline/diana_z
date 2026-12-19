use diana_music::{Duration, Symbol};

pub const F_CLEF: char = '\u{E062}';
pub const FLAT: char = '\u{E260}';
pub const NATURAL: char = '\u{E261}';
pub const SHARP: char = '\u{E262}';
pub const AUGMENTATION_DOT: char = '\u{E1E7}';

/// timeSig0 to timeSig9
const TIME_SIGNATURE_ZERO: u32 = 0xE080;

/// Notes on the staff with stems down (stems up are the picker's notes above),
/// and the bare notehead each one is built on
const HALF_DOWN: char = '\u{E1D4}';
const QUARTER_DOWN: char = '\u{E1D6}';
const EIGHTH_DOWN: char = '\u{E1D8}';
const SIXTEENTH_DOWN: char = '\u{E1DA}';
const NOTEHEAD_WHOLE: char = '\u{E0A2}';
const NOTEHEAD_HALF: char = '\u{E0A3}';
const NOTEHEAD_BLACK: char = '\u{E0A4}';

/// Rests on the staff: the picker's whole and half rests below carry a ledger line, these do not
const STAFF_WHOLE_REST: char = '\u{E4E3}';
const STAFF_HALF_REST: char = '\u{E4E4}';

const WHOLE: char = '\u{E1D2}';
const HALF: char = '\u{E1D3}';
const QUARTER: char = '\u{E1D5}';
const EIGHTH: char = '\u{E1D7}';
const SIXTEENTH: char = '\u{E1D9}';

const WHOLE_REST: char = '\u{E4F4}';
const HALF_REST: char = '\u{E4F5}';
const QUARTER_REST: char = '\u{E4E5}';
const EIGHTH_REST: char = '\u{E4E6}';
const SIXTEENTH_REST: char = '\u{E4E7}';

pub const fn code_point(symbol: Symbol) -> char {
    match symbol {
        Symbol::Note(Duration::Whole) => WHOLE,
        Symbol::Note(Duration::Half) => HALF,
        Symbol::Note(Duration::Quarter) => QUARTER,
        Symbol::Note(Duration::Eighth) => EIGHTH,
        Symbol::Note(Duration::Sixteenth) => SIXTEENTH,
        Symbol::Rest(Duration::Whole) => WHOLE_REST,
        Symbol::Rest(Duration::Half) => HALF_REST,
        Symbol::Rest(Duration::Quarter) => QUARTER_REST,
        Symbol::Rest(Duration::Eighth) => EIGHTH_REST,
        Symbol::Rest(Duration::Sixteenth) => SIXTEENTH_REST,
    }
}

/// The note drawn on the staff for `duration`, stem up or down, and its notehead
pub const fn staff_note(duration: Duration, stem_up: bool) -> (char, char) {
    match (duration, stem_up) {
        (Duration::Whole, _) => (WHOLE, NOTEHEAD_WHOLE),
        (Duration::Half, true) => (HALF, NOTEHEAD_HALF),
        (Duration::Half, false) => (HALF_DOWN, NOTEHEAD_HALF),
        (Duration::Quarter, true) => (QUARTER, NOTEHEAD_BLACK),
        (Duration::Quarter, false) => (QUARTER_DOWN, NOTEHEAD_BLACK),
        (Duration::Eighth, true) => (EIGHTH, NOTEHEAD_BLACK),
        (Duration::Eighth, false) => (EIGHTH_DOWN, NOTEHEAD_BLACK),
        (Duration::Sixteenth, true) => (SIXTEENTH, NOTEHEAD_BLACK),
        (Duration::Sixteenth, false) => (SIXTEENTH_DOWN, NOTEHEAD_BLACK),
    }
}

pub const fn staff_rest(duration: Duration) -> char {
    match duration {
        Duration::Whole => STAFF_WHOLE_REST,
        Duration::Half => STAFF_HALF_REST,
        Duration::Quarter => QUARTER_REST,
        Duration::Eighth => EIGHTH_REST,
        Duration::Sixteenth => SIXTEENTH_REST,
    }
}

/// The time signature glyphs for the digits of `number`: 12 -> timeSig1, timeSig2
pub fn time_signature_digits(number: u32) -> Vec<char> {
    number
        .to_string()
        .chars()
        .filter_map(|digit| char::from_u32(TIME_SIGNATURE_ZERO + digit.to_digit(10)?))
        .collect()
}
