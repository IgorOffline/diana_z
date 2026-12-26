use diana_music::{
    Articulation, Bow, BreathMark, Duration, Dynamic, Fermata, Symbol, Technique, Time,
};

/// In front of the staves of a piano, and as high as they are
pub const BRACE: char = '\u{E000}';
pub const G_CLEF: char = '\u{E050}';
pub const C_CLEF: char = '\u{E05C}';
pub const F_CLEF: char = '\u{E062}';
/// The same three clefs, smaller, for where the clef changes
pub const SMALL_G_CLEF: char = '\u{E07A}';
pub const SMALL_C_CLEF: char = '\u{E07B}';
pub const SMALL_F_CLEF: char = '\u{E07C}';
/// Under or over a clef whose notes are one or two octaves lower or higher
pub const CLEF_8: char = '\u{E07D}';
pub const CLEF_15: char = '\u{E07E}';
pub const FLAT: char = '\u{E260}';
pub const NATURAL: char = '\u{E261}';
pub const SHARP: char = '\u{E262}';
pub const DOUBLE_SHARP: char = '\u{E263}';
pub const DOUBLE_FLAT: char = '\u{E264}';
/// A natural and then a flat, and below a natural and then a sharp: after a double flat or
/// double sharp, only one of its two is left
pub const NATURAL_FLAT: char = '\u{E267}';
pub const NATURAL_SHARP: char = '\u{E268}';
/// Where players jump to, or from
pub const SEGNO: char = '\u{E047}';
pub const CODA: char = '\u{E048}';
/// The pedal of a piano goes down: Ped.
pub const PEDAL_DOWN: char = '\u{E650}';
/// It goes up again: a star
pub const PEDAL_UP: char = '\u{E655}';
/// Around an accidental that is only a reminder
pub const LEFT_PARENTHESIS: char = '\u{E26A}';
pub const RIGHT_PARENTHESIS: char = '\u{E26B}';
/// One line through a stem to five of them
const TREMOLO_LINES: [char; 5] = ['\u{E220}', '\u{E221}', '\u{E222}', '\u{E223}', '\u{E224}'];
pub const AUGMENTATION_DOT: char = '\u{E1E7}';
/// After the note of a tempo mark
pub const TEMPO_DOT: char = '\u{ECB7}';

/// Through the flag of a small note, whose stem goes up or down
pub const fn grace_slash(up: bool) -> char {
    if up { '\u{E564}' } else { '\u{E565}' }
}

/// One of the two at a repeat sign
pub const REPEAT_DOT: char = '\u{E044}';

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
const HUNDRED_TWENTY_EIGHTH_DOWN: char = '\u{E1E0}';
const NOTEHEAD_DOUBLE_WHOLE: char = '\u{E0A0}';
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
const HUNDRED_TWENTY_EIGHTH_FLAG_UP: char = '\u{E248}';
const HUNDRED_TWENTY_EIGHTH_FLAG_DOWN: char = '\u{E249}';

/// Rests on the staff; the picker's whole and half rests, below, carry a ledger line and these
/// do not
const MAXIMA_REST: char = '\u{E4E0}';
const LONGA_REST: char = '\u{E4E1}';
const DOUBLE_WHOLE_REST: char = '\u{E4E2}';
const STAFF_WHOLE_REST: char = '\u{E4E3}';
const STAFF_HALF_REST: char = '\u{E4E4}';

/// Notes and rests shown without a staff, as in the picker
const DOUBLE_WHOLE: char = '\u{E1D0}';
const WHOLE: char = '\u{E1D2}';
const HALF: char = '\u{E1D3}';
const QUARTER: char = '\u{E1D5}';
const EIGHTH: char = '\u{E1D7}';
const SIXTEENTH: char = '\u{E1D9}';
const THIRTY_SECOND: char = '\u{E1DB}';
const SIXTY_FOURTH: char = '\u{E1DD}';
const HUNDRED_TWENTY_EIGHTH: char = '\u{E1DF}';

const LEDGER_DOUBLE_WHOLE_REST: char = '\u{E4F3}';
const WHOLE_REST: char = '\u{E4F4}';
const HALF_REST: char = '\u{E4F5}';
const QUARTER_REST: char = '\u{E4E5}';
const EIGHTH_REST: char = '\u{E4E6}';
const SIXTEENTH_REST: char = '\u{E4E7}';
const THIRTY_SECOND_REST: char = '\u{E4E8}';
const SIXTY_FOURTH_REST: char = '\u{E4E9}';
const HUNDRED_TWENTY_EIGHTH_REST: char = '\u{E4EA}';

pub const fn code_point(symbol: Symbol) -> char {
    match symbol {
        Symbol::Note(Duration::DoubleWhole) => DOUBLE_WHOLE,
        Symbol::Note(Duration::Whole) => WHOLE,
        Symbol::Note(Duration::Half) => HALF,
        Symbol::Note(Duration::Quarter) => QUARTER,
        Symbol::Note(Duration::Eighth) => EIGHTH,
        Symbol::Note(Duration::Sixteenth) => SIXTEENTH,
        Symbol::Note(Duration::ThirtySecond) => THIRTY_SECOND,
        Symbol::Note(Duration::SixtyFourth) => SIXTY_FOURTH,
        Symbol::Note(Duration::HundredTwentyEighth) => HUNDRED_TWENTY_EIGHTH,
        Symbol::Rest(Duration::DoubleWhole) => LEDGER_DOUBLE_WHOLE_REST,
        Symbol::Rest(Duration::Whole) => WHOLE_REST,
        Symbol::Rest(Duration::Half) => HALF_REST,
        Symbol::Rest(Duration::Quarter) => QUARTER_REST,
        Symbol::Rest(Duration::Eighth) => EIGHTH_REST,
        Symbol::Rest(Duration::Sixteenth) => SIXTEENTH_REST,
        Symbol::Rest(Duration::ThirtySecond) => THIRTY_SECOND_REST,
        Symbol::Rest(Duration::SixtyFourth) => SIXTY_FOURTH_REST,
        Symbol::Rest(Duration::HundredTwentyEighth) => HUNDRED_TWENTY_EIGHTH_REST,
    }
}

/// fingering0 to fingering5
const FINGERS: [char; 6] = [
    '\u{ED10}', '\u{ED11}', '\u{ED12}', '\u{ED13}', '\u{ED14}', '\u{ED15}',
];

/// The number of a finger, from 0 to 5
pub const fn finger(number: u8) -> char {
    FINGERS[number as usize]
}

/// Over a note or under it, whichever way its stem goes
pub const fn technique(technique: Technique) -> char {
    match technique {
        Technique::Trill => '\u{E566}',
        Technique::ShortTrill => '\u{E56C}',
        Technique::Mordent => '\u{E56D}',
        Technique::Turn => '\u{E567}',
        Technique::InvertedTurn => '\u{E568}',
        Technique::LongerTrill => '\u{E56E}',
        Technique::TrillAndMordent => '\u{E5BD}',
        Technique::TrillFromBelow => '\u{E5B5}',
        Technique::TrillFromAbove => '\u{E5C6}',
        Technique::TrillThenUp => '\u{E5BB}',
        Technique::TrillThenDown => '\u{E5C8}',
        Technique::TrillAfterLongNote => '\u{E5B2}',
        Technique::MordentFromBelow => '\u{E5B8}',
        Technique::MordentFromAbove => '\u{E5C7}',
        Technique::SlashedTurn => '\u{E569}',
        Technique::HaydnTurn => '\u{E56F}',
        Technique::Harmonic => '\u{E614}',
        Technique::Open => '\u{E5E7}',
        Technique::LeftHandPizzicato => '\u{E5E5}',
        Technique::SnapPizzicato => '\u{E631}',
    }
}

/// The stroke over a note, or upside down under it
pub const fn bow(bow: Bow, above: bool) -> char {
    match (bow, above) {
        (Bow::Down, true) => '\u{E610}',
        (Bow::Down, false) => '\u{E611}',
        (Bow::Up, true) => '\u{E612}',
        (Bow::Up, false) => '\u{E613}',
    }
}

/// The number for notes that are written one, two or three octaves lower or higher than they sound:
/// 8, 15 or 22; None for more of them
pub const fn ottava(octaves: i32) -> Option<char> {
    match octaves {
        -1 | 1 => Some('\u{E510}'),
        -2 | 2 => Some('\u{E514}'),
        -3 | 3 => Some('\u{E517}'),
        _ => None,
    }
}

/// One wave of the line after a trill
pub const TRILL_WAVE: char = '\u{EAA4}';

/// Between a note and the next one
pub const fn breath_mark(breath: BreathMark) -> char {
    match breath {
        BreathMark::Comma => '\u{E4CE}',
        BreathMark::Caesura => '\u{E4D1}',
    }
}

/// Over a note or rest, or under it
pub const fn fermata(fermata: Fermata, above: bool) -> char {
    match (fermata, above) {
        (Fermata::Normal, true) => '\u{E4C0}',
        (Fermata::Normal, false) => '\u{E4C1}',
        (Fermata::Short, true) => '\u{E4C4}',
        (Fermata::Short, false) => '\u{E4C5}',
        (Fermata::Long, true) => '\u{E4C6}',
        (Fermata::Long, false) => '\u{E4C7}',
        (Fermata::VeryLong, true) => '\u{E4C8}',
        (Fermata::VeryLong, false) => '\u{E4C9}',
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
        Dynamic::Ppppp => '\u{E528}',
        Dynamic::Pppp => '\u{E529}',
        Dynamic::Ppp => '\u{E52A}',
        Dynamic::Pp => '\u{E52B}',
        Dynamic::P => '\u{E520}',
        Dynamic::Mp => '\u{E52C}',
        Dynamic::Mf => '\u{E52D}',
        Dynamic::F => '\u{E522}',
        Dynamic::Ff => '\u{E52F}',
        Dynamic::Fff => '\u{E530}',
        Dynamic::Ffff => '\u{E531}',
        Dynamic::Fffff => '\u{E532}',
        Dynamic::Sf => '\u{E536}',
        Dynamic::Sfz => '\u{E539}',
        Dynamic::Fz => '\u{E535}',
        Dynamic::Rfz => '\u{E53D}',
        Dynamic::Fp => '\u{E534}',
        Dynamic::Sfp => '\u{E537}',
    }
}

/// The note drawn on the staff for `duration`, with its stem up or down
pub const fn staff_note(duration: Duration, stem_up: bool) -> char {
    if stem_up {
        return code_point(Symbol::Note(duration));
    }
    match duration {
        // These two have no stem
        Duration::DoubleWhole => DOUBLE_WHOLE,
        Duration::Whole => WHOLE,
        Duration::Half => HALF_DOWN,
        Duration::Quarter => QUARTER_DOWN,
        Duration::Eighth => EIGHTH_DOWN,
        Duration::Sixteenth => SIXTEENTH_DOWN,
        Duration::ThirtySecond => THIRTY_SECOND_DOWN,
        Duration::SixtyFourth => SIXTY_FOURTH_DOWN,
        Duration::HundredTwentyEighth => HUNDRED_TWENTY_EIGHTH_DOWN,
    }
}

/// The bare notehead that the note is built on
pub const fn notehead(duration: Duration) -> char {
    match duration {
        Duration::DoubleWhole => NOTEHEAD_DOUBLE_WHOLE,
        Duration::Whole => NOTEHEAD_WHOLE,
        Duration::Half => NOTEHEAD_HALF,
        _ => NOTEHEAD_BLACK,
    }
}

/// The flag at the end of a stem that goes up or down; None for notes without one
pub const fn flag(duration: Duration, stem_up: bool) -> Option<char> {
    match duration {
        Duration::DoubleWhole | Duration::Whole | Duration::Half | Duration::Quarter => None,
        Duration::Eighth if stem_up => Some(EIGHTH_FLAG_UP),
        Duration::Eighth => Some(EIGHTH_FLAG_DOWN),
        Duration::Sixteenth if stem_up => Some(SIXTEENTH_FLAG_UP),
        Duration::Sixteenth => Some(SIXTEENTH_FLAG_DOWN),
        Duration::ThirtySecond if stem_up => Some(THIRTY_SECOND_FLAG_UP),
        Duration::ThirtySecond => Some(THIRTY_SECOND_FLAG_DOWN),
        Duration::SixtyFourth if stem_up => Some(SIXTY_FOURTH_FLAG_UP),
        Duration::SixtyFourth => Some(SIXTY_FOURTH_FLAG_DOWN),
        Duration::HundredTwentyEighth if stem_up => Some(HUNDRED_TWENTY_EIGHTH_FLAG_UP),
        Duration::HundredTwentyEighth => Some(HUNDRED_TWENTY_EIGHTH_FLAG_DOWN),
    }
}

pub const fn staff_rest(duration: Duration) -> char {
    match duration {
        Duration::DoubleWhole => DOUBLE_WHOLE_REST,
        Duration::Whole => STAFF_WHOLE_REST,
        Duration::Half => STAFF_HALF_REST,
        Duration::Quarter => QUARTER_REST,
        Duration::Eighth => EIGHTH_REST,
        Duration::Sixteenth => SIXTEENTH_REST,
        Duration::ThirtySecond => THIRTY_SECOND_REST,
        Duration::SixtyFourth => SIXTY_FOURTH_REST,
        Duration::HundredTwentyEighth => HUNDRED_TWENTY_EIGHTH_REST,
    }
}

/// The rest for a whole bar: the longest one that fits, but never one shorter than a whole rest
pub const fn bar_rest(time: Time) -> char {
    match time.bar_ticks() / Duration::Whole.ticks() {
        0 | 1 => STAFF_WHOLE_REST,
        2 | 3 => DOUBLE_WHOLE_REST,
        4..=7 => LONGA_REST,
        _ => MAXIMA_REST,
    }
}

/// The note of a tempo mark; Leland does not have those of a 64th and a 128th, so Luna
/// refuses them
pub const fn tempo_note(duration: Duration) -> char {
    match duration {
        Duration::DoubleWhole => '\u{ECA0}',
        Duration::Whole => '\u{ECA2}',
        Duration::Half => '\u{ECA3}',
        Duration::Quarter => '\u{ECA5}',
        Duration::Eighth => '\u{ECA7}',
        Duration::Sixteenth => '\u{ECA9}',
        Duration::ThirtySecond => '\u{ECAB}',
        Duration::SixtyFourth => '\u{ECAD}',
        Duration::HundredTwentyEighth => '\u{ECAF}',
    }
}

/// The time signature glyphs for the digits of `number`: 12 -> timeSig1, timeSig2
pub fn time_signature_digits(number: u32) -> Vec<char> {
    digits(number, &TIME_SIGNATURE_DIGITS)
}

/// So many lines through a stem, for a tremolo: 1 to 5, or fewer when there are none
pub fn tremolo(lines: u32) -> Option<char> {
    TREMOLO_LINES.get(lines.checked_sub(1)? as usize).copied()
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
