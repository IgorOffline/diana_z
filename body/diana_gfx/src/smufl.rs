use diana_music::{Duration, Symbol};

pub const F_CLEF: char = '\u{E062}';
pub const FLAT: char = '\u{E260}';
pub const NATURAL: char = '\u{E261}';
pub const SHARP: char = '\u{E262}';
pub const AUGMENTATION_DOT: char = '\u{E1E7}';

/// timeSig0 to timeSig9
const TIME_SIGNATURE_DIGITS: [char; 10] = [
    '\u{E080}', '\u{E081}', '\u{E082}', '\u{E083}', '\u{E084}', '\u{E085}', '\u{E086}', '\u{E087}',
    '\u{E088}', '\u{E089}',
];

/// Notes on the staff with their stems down, and the bare noteheads that beamed notes are drawn
/// with; notes with their stems up are the same glyphs as in the picker, below
const HALF_DOWN: char = '\u{E1D4}';
const QUARTER_DOWN: char = '\u{E1D6}';
const EIGHTH_DOWN: char = '\u{E1D8}';
const SIXTEENTH_DOWN: char = '\u{E1DA}';
const NOTEHEAD_WHOLE: char = '\u{E0A2}';
const NOTEHEAD_HALF: char = '\u{E0A3}';
const NOTEHEAD_BLACK: char = '\u{E0A4}';

/// Rests on the staff; the picker's whole and half rests, below, carry a ledger line and these
/// do not
const STAFF_WHOLE_REST: char = '\u{E4E3}';
const STAFF_HALF_REST: char = '\u{E4E4}';

/// The notes and rests of the picker, shown without a staff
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

/// The note drawn on the staff for `duration`, with its stem up or down
pub const fn staff_note(duration: Duration, stem_up: bool) -> char {
    if stem_up {
        return code_point(Symbol::Note(duration));
    }
    match duration {
        // It has no stem
        Duration::Whole => WHOLE,
        Duration::Half => HALF_DOWN,
        Duration::Quarter => QUARTER_DOWN,
        Duration::Eighth => EIGHTH_DOWN,
        Duration::Sixteenth => SIXTEENTH_DOWN,
    }
}

/// The bare notehead that the note is built on
pub const fn notehead(duration: Duration) -> char {
    match duration {
        Duration::Whole => NOTEHEAD_WHOLE,
        Duration::Half => NOTEHEAD_HALF,
        Duration::Quarter | Duration::Eighth | Duration::Sixteenth => NOTEHEAD_BLACK,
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
    let mut glyphs: Vec<char> = Vec::new();
    for digit in number.to_string().bytes() {
        glyphs.push(TIME_SIGNATURE_DIGITS[usize::from(digit - b'0')]);
    }
    glyphs
}
