use crate::{Accidental, Articulation, DrumStyle, HeadShape, Letter, Pitch, Side, Technique};

/// A drum, a cymbal or another instrument that is struck or shaken, or another way to strike one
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
    /// The stick on the rim of the higher one of two drums, such as timbales
    HighSideStick,
    LowSideStick,
    Tambourine,
    MuteHighBongo,
    HighBongo,
    OpenHighBongo,
    MuteLowBongo,
    LowBongo,
    OpenLowBongo,
    MuteHighConga,
    HighConga,
    OpenHighConga,
    MuteLowConga,
    LowConga,
    OpenLowConga,
    HighTimbale,
    LowTimbale,
    HighAgogo,
    LowAgogo,
    Cabasa,
    Maracas,
    ShortWhistle,
    LongWhistle,
    ShortGuiro,
    LongGuiro,
    Guiro,
    Claves,
    HighWoodblock,
    LowWoodblock,
    MuteCuica,
    OpenCuica,
    MuteTriangle,
    Triangle,
    OpenTriangle,
}

impl Drum {
    /// The note that is written where it is, in [`crate::Clef::PERCUSSION`]; several drums may
    /// share one
    pub fn place(self, style: DrumStyle) -> Pitch {
        const MIDDLE_LINE: Pitch = Pitch::new(Letter::C, Accidental::Natural, 4);
        let steps = match style {
            DrumStyle::Set => self.steps_in_set(),
            DrumStyle::Timbales => self.steps_of_timbales(),
            DrumStyle::Congas => self.steps_of_congas(),
            DrumStyle::Bongos => self.steps_of_bongos(),
            DrumStyle::Percussion => 0,
        };
        MIDDLE_LINE.natural_step(steps)
    }

    /// In steps over the middle line of the staff
    fn steps_in_set(self) -> i32 {
        match self {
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
            _ => 0,
        }
    }

    fn steps_of_timbales(self) -> i32 {
        match self {
            Drum::LowSideStick | Drum::LowTimbale => -1,
            Drum::HighSideStick | Drum::HighTimbale => 1,
            Drum::Cowbell => 2,
            _ => 0,
        }
    }

    fn steps_of_congas(self) -> i32 {
        match self {
            Drum::LowSideStick | Drum::LowConga | Drum::OpenLowConga | Drum::MuteLowConga => -1,
            Drum::HighSideStick | Drum::HighConga | Drum::OpenHighConga | Drum::MuteHighConga => 1,
            _ => 0,
        }
    }

    fn steps_of_bongos(self) -> i32 {
        match self {
            Drum::LowSideStick | Drum::LowBongo | Drum::OpenLowBongo | Drum::MuteLowBongo => -1,
            Drum::HighSideStick | Drum::HighBongo | Drum::OpenHighBongo | Drum::MuteHighBongo => 1,
            _ => 0,
        }
    }

    /// The shape of its head; Normal for the drums that have the usual one, and for those that the
    /// style does not know
    pub fn head(self, style: DrumStyle) -> HeadShape {
        match style {
            DrumStyle::Set => self.head_in_set(),
            DrumStyle::Timbales if self == Drum::Cowbell => HeadShape::Triangle,
            DrumStyle::Timbales | DrumStyle::Congas | DrumStyle::Bongos => match self {
                Drum::LowSideStick | Drum::HighSideStick => HeadShape::Cross,
                _ => HeadShape::Normal,
            },
            DrumStyle::Percussion => match self {
                Drum::OpenTriangle | Drum::MuteTriangle | Drum::Triangle | Drum::Cabasa => {
                    HeadShape::Cross
                }
                Drum::Cowbell => HeadShape::Triangle,
                _ => HeadShape::Normal,
            },
        }
    }

    fn head_in_set(self) -> HeadShape {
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
            Drum::HighSideStick | Drum::LowSideStick => 37,
            Drum::Tambourine => 54,
            Drum::MuteHighBongo | Drum::HighBongo | Drum::OpenHighBongo => 60,
            Drum::MuteLowBongo | Drum::LowBongo | Drum::OpenLowBongo => 61,
            Drum::MuteHighConga | Drum::MuteLowConga => 62,
            Drum::HighConga | Drum::OpenHighConga => 63,
            Drum::LowConga | Drum::OpenLowConga => 64,
            Drum::HighTimbale => 65,
            Drum::LowTimbale => 66,
            Drum::HighAgogo => 67,
            Drum::LowAgogo => 68,
            Drum::Cabasa => 69,
            Drum::Maracas => 70,
            Drum::ShortWhistle => 71,
            Drum::LongWhistle => 72,
            Drum::ShortGuiro => 73,
            Drum::LongGuiro | Drum::Guiro => 74,
            Drum::Claves => 75,
            Drum::HighWoodblock => 76,
            Drum::LowWoodblock => 77,
            Drum::MuteCuica => 78,
            Drum::OpenCuica => 79,
            Drum::MuteTriangle => 80,
            Drum::Triangle | Drum::OpenTriangle => 81,
        }
    }

    /// The sign that it always has in this style, and the side that the sign has to be on, if any
    pub fn sign(self, style: DrumStyle) -> Option<(Technique, Option<Side>)> {
        const STOPPED: Option<(Technique, Option<Side>)> =
            Some((Technique::LeftHandPizzicato, None));
        const OPEN: Option<(Technique, Option<Side>)> = Some((Technique::Open, None));
        match (style, self) {
            (DrumStyle::Set, Drum::ClosedHiHat) => STOPPED,
            (DrumStyle::Set, Drum::OpenHiHat) => Some((Technique::Open, Some(Side::Above))),
            (DrumStyle::Set, Drum::SplashHiHat) => Some((Technique::Open, Some(Side::Below))),
            (DrumStyle::Congas, Drum::OpenLowConga | Drum::OpenHighConga) => OPEN,
            (DrumStyle::Congas, Drum::MuteLowConga | Drum::MuteHighConga) => STOPPED,
            (DrumStyle::Bongos, Drum::OpenLowBongo | Drum::OpenHighBongo) => OPEN,
            (DrumStyle::Bongos, Drum::MuteLowBongo | Drum::MuteHighBongo) => STOPPED,
            (DrumStyle::Percussion, Drum::OpenTriangle) => OPEN,
            (DrumStyle::Percussion, Drum::MuteTriangle) => STOPPED,
            _ => None,
        }
    }

    /// The same for the dot of a short guiro and the line of a long one, which only tell them
    /// apart: they do not change how long the note sounds
    pub fn articulation(self, style: DrumStyle) -> Option<Articulation> {
        match (style, self) {
            (DrumStyle::Percussion, Drum::ShortGuiro) => Some(Articulation::Staccato),
            (DrumStyle::Percussion, Drum::LongGuiro) => Some(Articulation::Tenuto),
            _ => None,
        }
    }
}
