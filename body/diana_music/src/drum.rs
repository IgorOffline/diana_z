use crate::{Accidental, HeadShape, Letter, Pitch, Side, Technique};

/// A drum or cymbal of a drum set, or another way to strike one
///
/// On a drum staff each has a line or space and a head of its own; it has no pitch, so accidentals,
/// keys and clefs do not move it
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub enum Drum {
    AcousticBassDrum,
    BassDrum,
    /// The stick lies on the drum and strikes its rim
    SideStick,
    AcousticSnare,
    Snare,
    HandClap,
    ElectricSnare,
    LowFloorTom,
    /// The two cymbals are held together, as the + over it says
    ClosedHiHat,
    /// The same without a sign
    HiHat,
    HighFloorTom,
    /// Closed by the foot
    PedalHiHat,
    /// Struck together by the foot, and open again at once: a circle under it
    SplashHiHat,
    LowTom,
    /// A circle over it
    OpenHiHat,
    HalfOpenHiHat,
    LowMidTom,
    HighMidTom,
    CrashCymbalA,
    CrashCymbal,
    HighTom,
    RideCymbalA,
    RideCymbal,
    ChineseCymbal,
    RideBell,
    SplashCymbal,
    Cowbell,
    CrashCymbalB,
    Vibraslap,
    RideCymbalB,
}

impl Drum {
    /// The note that is written where it is, in [`crate::Clef::PERCUSSION`]; several drums may
    /// share one
    pub fn place(self) -> Pitch {
        const MIDDLE_LINE: Pitch = Pitch::new(Letter::C, Accidental::Natural, 4);
        // In steps over the middle line of the staff
        let steps = match self {
            Drum::AcousticBassDrum | Drum::BassDrum => -3,
            Drum::SideStick
            | Drum::AcousticSnare
            | Drum::Snare
            | Drum::HandClap
            | Drum::ElectricSnare => 1,
            Drum::LowFloorTom => -4,
            Drum::ClosedHiHat | Drum::HiHat | Drum::OpenHiHat | Drum::HalfOpenHiHat => 3,
            Drum::HighFloorTom => -2,
            Drum::PedalHiHat | Drum::SplashHiHat => -5,
            Drum::LowTom => -1,
            Drum::LowMidTom => 0,
            Drum::HighMidTom => 2,
            Drum::CrashCymbalA
            | Drum::CrashCymbal
            | Drum::RideCymbalA
            | Drum::RideCymbal
            | Drum::ChineseCymbal
            | Drum::RideBell
            | Drum::SplashCymbal
            | Drum::Cowbell
            | Drum::CrashCymbalB
            | Drum::RideCymbalB => 5,
            Drum::HighTom | Drum::Vibraslap => 4,
        };
        MIDDLE_LINE.natural_step(steps)
    }

    /// The shape of its head; Normal for the drums that have the usual one
    pub fn head(self) -> HeadShape {
        match self {
            Drum::SideStick
            | Drum::ClosedHiHat
            | Drum::HiHat
            | Drum::PedalHiHat
            | Drum::SplashHiHat
            | Drum::OpenHiHat
            | Drum::RideCymbalA
            | Drum::RideCymbal
            | Drum::CrashCymbalB
            | Drum::RideCymbalB => HeadShape::Cross,
            Drum::HandClap | Drum::Cowbell => HeadShape::Triangle,
            Drum::HalfOpenHiHat | Drum::CrashCymbalA | Drum::CrashCymbal => HeadShape::CircledCross,
            Drum::ChineseCymbal => HeadShape::ThinDiamond,
            Drum::SplashCymbal | Drum::Vibraslap => HeadShape::FilledDiamond,
            _ => HeadShape::Normal,
        }
    }

    /// Its number on the drum channel of MIDI, as General MIDI has it
    pub fn midi_note_number(self) -> u8 {
        match self {
            Drum::AcousticBassDrum => 35,
            Drum::BassDrum => 36,
            Drum::SideStick => 37,
            Drum::AcousticSnare | Drum::Snare => 38,
            Drum::HandClap => 39,
            Drum::ElectricSnare => 40,
            Drum::LowFloorTom => 41,
            Drum::ClosedHiHat | Drum::HiHat => 42,
            Drum::HighFloorTom => 43,
            Drum::PedalHiHat | Drum::SplashHiHat => 44,
            Drum::LowTom => 45,
            Drum::OpenHiHat | Drum::HalfOpenHiHat => 46,
            Drum::LowMidTom => 47,
            Drum::HighMidTom => 48,
            Drum::CrashCymbalA | Drum::CrashCymbal => 49,
            Drum::HighTom => 50,
            Drum::RideCymbalA | Drum::RideCymbal => 51,
            Drum::ChineseCymbal => 52,
            Drum::RideBell => 53,
            Drum::SplashCymbal => 55,
            Drum::Cowbell => 56,
            Drum::CrashCymbalB => 57,
            Drum::Vibraslap => 58,
            Drum::RideCymbalB => 59,
        }
    }

    /// The sign that it always has, and the side that the sign has to be on, if any
    pub fn sign(self) -> Option<(Technique, Option<Side>)> {
        match self {
            Drum::ClosedHiHat => Some((Technique::LeftHandPizzicato, None)),
            Drum::OpenHiHat => Some((Technique::Open, Some(Side::Above))),
            Drum::SplashHiHat => Some((Technique::Open, Some(Side::Below))),
            _ => None,
        }
    }
}
