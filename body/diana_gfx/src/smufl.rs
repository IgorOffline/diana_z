use diana_music::{Articulation, Duration, Dynamic, Symbol};

pub const G_CLEF: char = '\u{E050}';
pub const C_CLEF: char = '\u{E05C}';
pub const F_CLEF: char = '\u{E062}';
/// The same three clefs, smaller, for where the clef changes
pub const SMALL_G_CLEF: char = '\u{E07A}';
pub const SMALL_C_CLEF: char = '\u{E07B}';
pub const SMALL_F_CLEF: char = '\u{E07C}';
pub const FLAT: char = '\u{E260}';
pub const NATURAL: char = '\u{E261}';
pub const SHARP: char = '\u{E262}';
pub const DOUBLE_SHARP: char = '\u{E263}';
pub const DOUBLE_FLAT: char = '\u{E264}';
/// A natural and then a flat, and below a natural and then a sharp: after a double flat or
/// double sharp, only one of its two is left
pub const NATURAL_FLAT: char = '\u{E267}';
pub const NATURAL_SHARP: char = '\u{E268}';
pub const AUGMENTATION_DOT: char = '\u{E1E7}';
/// The 3 over or under a triplet, one of [`SMALL_DIGITS`]
pub const TRIPLET_DIGIT: char = '\u{E883}';
/// After the note of a tempo mark
pub const TEMPO_DOT: char = '\u{ECB7}';

/// One of the two at a repeat sign
pub const REPEAT_DOT: char = '\u{E044}';

/// Over a note or rest
pub const FERMATA: char = '\u{E4C0}';

/// timeSig0 to timeSig9
const TIME_SIGNATURE_DIGITS: [char; 10] = [
    '\u{E080}', '\u{E081}', '\u{E082}', '\u{E083}', '\u{E084}', '\u{E085}', '\u{E086}', '\u{E087}',
    '\u{E088}', '\u{E089}',
];

/// Instead of the digits of 4/4 and of 2/2: a C, and one with a line through it
pub const COMMON_TIME: char = '\u{E08A}';
pub const CUT_TIME: char = '\u{E08B}';

/// tuplet0 to tuplet9, which are also the numbers of tempo marks
const SMALL_DIGITS: [char; 10] = [
    '\u{E880}', '\u{E881}', '\u{E882}', '\u{E883}', '\u{E884}', '\u{E885}', '\u{E886}', '\u{E887}',
    '\u{E888}', '\u{E889}',
];

/// Notes on the staff with their stems down, and the bare noteheads that beamed notes are drawn
/// with; notes with their stems up are the same glyphs as in the picker, below
const HALF_DOWN: char = '\u{E1D4}';
const QUARTER_DOWN: char = '\u{E1D6}';
const EIGHTH_DOWN: char = '\u{E1D8}';
const SIXTEENTH_DOWN: char = '\u{E1DA}';
const THIRTY_SECOND_DOWN: char = '\u{E1DC}';
const SIXTY_FOURTH_DOWN: char = '\u{E1DE}';
const NOTEHEAD_WHOLE: char = '\u{E0A2}';
const NOTEHEAD_HALF: char = '\u{E0A3}';
const NOTEHEAD_BLACK: char = '\u{E0A4}';

/// What hangs from the end of a chord's stem; a single note's glyph has its own
const EIGHTH_FLAG_UP: char = '\u{E240}';
const EIGHTH_FLAG_DOWN: char = '\u{E241}';
const SIXTEENTH_FLAG_UP: char = '\u{E242}';
const SIXTEENTH_FLAG_DOWN: char = '\u{E243}';
const THIRTY_SECOND_FLAG_UP: char = '\u{E244}';
const THIRTY_SECOND_FLAG_DOWN: char = '\u{E245}';
const SIXTY_FOURTH_FLAG_UP: char = '\u{E246}';
const SIXTY_FOURTH_FLAG_DOWN: char = '\u{E247}';

/// Rests on the staff; the picker's whole and half rests, below, carry a ledger line and these
/// do not
const STAFF_WHOLE_REST: char = '\u{E4E3}';
const STAFF_HALF_REST: char = '\u{E4E4}';

/// Notes and rests shown without a staff, as in the picker
const WHOLE: char = '\u{E1D2}';
const HALF: char = '\u{E1D3}';
const QUARTER: char = '\u{E1D5}';
const EIGHTH: char = '\u{E1D7}';
const SIXTEENTH: char = '\u{E1D9}';
const THIRTY_SECOND: char = '\u{E1DB}';
const SIXTY_FOURTH: char = '\u{E1DD}';

const WHOLE_REST: char = '\u{E4F4}';
const HALF_REST: char = '\u{E4F5}';
const QUARTER_REST: char = '\u{E4E5}';
const EIGHTH_REST: char = '\u{E4E6}';
const SIXTEENTH_REST: char = '\u{E4E7}';
const THIRTY_SECOND_REST: char = '\u{E4E8}';
const SIXTY_FOURTH_REST: char = '\u{E4E9}';

pub const fn code_point(symbol: Symbol) -> char {
    match symbol {
        Symbol::Note(Duration::Whole) => WHOLE,
        Symbol::Note(Duration::Half) => HALF,
        Symbol::Note(Duration::Quarter) => QUARTER,
        Symbol::Note(Duration::Eighth) => EIGHTH,
        Symbol::Note(Duration::Sixteenth) => SIXTEENTH,
        Symbol::Note(Duration::ThirtySecond) => THIRTY_SECOND,
        Symbol::Note(Duration::SixtyFourth) => SIXTY_FOURTH,
        Symbol::Rest(Duration::Whole) => WHOLE_REST,
        Symbol::Rest(Duration::Half) => HALF_REST,
        Symbol::Rest(Duration::Quarter) => QUARTER_REST,
        Symbol::Rest(Duration::Eighth) => EIGHTH_REST,
        Symbol::Rest(Duration::Sixteenth) => SIXTEENTH_REST,
        Symbol::Rest(Duration::ThirtySecond) => THIRTY_SECOND_REST,
        Symbol::Rest(Duration::SixtyFourth) => SIXTY_FOURTH_REST,
    }
}

/// The articulation over a note, or under it
pub const fn articulation(articulation: Articulation, above: bool) -> char {
    match (articulation, above) {
        (Articulation::Accent, true) => '\u{E4A0}',
        (Articulation::Accent, false) => '\u{E4A1}',
        (Articulation::Staccato, true) => '\u{E4A2}',
        (Articulation::Staccato, false) => '\u{E4A3}',
        (Articulation::Tenuto, true) => '\u{E4A4}',
        (Articulation::Tenuto, false) => '\u{E4A5}',
        (Articulation::Staccatissimo, true) => '\u{E4A6}',
        (Articulation::Staccatissimo, false) => '\u{E4A7}',
        (Articulation::Marcato, true) => '\u{E4AC}',
        (Articulation::Marcato, false) => '\u{E4AD}',
        (Articulation::Portato, true) => '\u{E4B2}',
        (Articulation::Portato, false) => '\u{E4B3}',
    }
}

/// Each dynamic is one glyph, however many letters it has
pub const fn dynamic(dynamic: Dynamic) -> char {
    match dynamic {
        Dynamic::Ppp => '\u{E52A}',
        Dynamic::Pp => '\u{E52B}',
        Dynamic::P => '\u{E520}',
        Dynamic::Mp => '\u{E52C}',
        Dynamic::Mf => '\u{E52D}',
        Dynamic::F => '\u{E522}',
        Dynamic::Ff => '\u{E52F}',
        Dynamic::Fff => '\u{E530}',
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
        Duration::ThirtySecond => THIRTY_SECOND_DOWN,
        Duration::SixtyFourth => SIXTY_FOURTH_DOWN,
    }
}

/// The bare notehead that the note is built on
pub const fn notehead(duration: Duration) -> char {
    match duration {
        Duration::Whole => NOTEHEAD_WHOLE,
        Duration::Half => NOTEHEAD_HALF,
        _ => NOTEHEAD_BLACK,
    }
}

/// The flag at the end of a stem that goes up or down; None for notes without one
pub const fn flag(duration: Duration, stem_up: bool) -> Option<char> {
    match duration {
        Duration::Whole | Duration::Half | Duration::Quarter => None,
        Duration::Eighth if stem_up => Some(EIGHTH_FLAG_UP),
        Duration::Eighth => Some(EIGHTH_FLAG_DOWN),
        Duration::Sixteenth if stem_up => Some(SIXTEENTH_FLAG_UP),
        Duration::Sixteenth => Some(SIXTEENTH_FLAG_DOWN),
        Duration::ThirtySecond if stem_up => Some(THIRTY_SECOND_FLAG_UP),
        Duration::ThirtySecond => Some(THIRTY_SECOND_FLAG_DOWN),
        Duration::SixtyFourth if stem_up => Some(SIXTY_FOURTH_FLAG_UP),
        Duration::SixtyFourth => Some(SIXTY_FOURTH_FLAG_DOWN),
    }
}

pub const fn staff_rest(duration: Duration) -> char {
    match duration {
        Duration::Whole => STAFF_WHOLE_REST,
        Duration::Half => STAFF_HALF_REST,
        Duration::Quarter => QUARTER_REST,
        Duration::Eighth => EIGHTH_REST,
        Duration::Sixteenth => SIXTEENTH_REST,
        Duration::ThirtySecond => THIRTY_SECOND_REST,
        Duration::SixtyFourth => SIXTY_FOURTH_REST,
    }
}

/// The note of a tempo mark; Leland does not have that of a 64th, so Luna refuses it
pub const fn tempo_note(duration: Duration) -> char {
    match duration {
        Duration::Whole => '\u{ECA2}',
        Duration::Half => '\u{ECA3}',
        Duration::Quarter => '\u{ECA5}',
        Duration::Eighth => '\u{ECA7}',
        Duration::Sixteenth => '\u{ECA9}',
        Duration::ThirtySecond => '\u{ECAB}',
        Duration::SixtyFourth => '\u{ECAD}',
    }
}

/// The time signature glyphs for the digits of `number`: 12 -> timeSig1, timeSig2
pub fn time_signature_digits(number: u32) -> Vec<char> {
    digits(number, &TIME_SIGNATURE_DIGITS)
}

/// The number of a tempo mark: 90 -> tuplet9, tuplet0
pub fn small_digits(number: u32) -> Vec<char> {
    digits(number, &SMALL_DIGITS)
}

fn digits(number: u32, from_zero: &[char; 10]) -> Vec<char> {
    let mut glyphs: Vec<char> = Vec::new();
    for digit in number.to_string().bytes() {
        glyphs.push(from_zero[usize::from(digit - b'0')]);
    }
    glyphs
}
