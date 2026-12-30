/// A note as MIDI plays it: a key of a piano, or halfway between two of them
///
/// It is not on a channel yet: a raised one needs a channel that is bent up
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub struct MidiNote {
    /// 60 for middle C, from 0 to 127
    pub number: u8,
    /// Whether it sounds a quarter tone higher than this number
    pub is_raised: bool,
}

impl MidiNote {
    const HIGHEST_NUMBER: i32 = 127;

    /// 120 for middle C, and 121 for the quarter tone above it; kept within what MIDI has
    pub fn from_quarter_tones(quarter_tones: i32) -> MidiNote {
        let kept = quarter_tones.clamp(0, 2 * MidiNote::HIGHEST_NUMBER);
        MidiNote {
            number: (kept / 2) as u8,
            is_raised: kept % 2 == 1,
        }
    }

    pub fn quarter_tones(self) -> i32 {
        2 * i32::from(self.number) + i32::from(self.is_raised)
    }
}
