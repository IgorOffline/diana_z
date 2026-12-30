/// What a staff sounds like: one of the 128 instruments of General MIDI, in the order of their
/// numbers
#[derive(Clone, Copy, Default, PartialEq, Eq, Debug)]
pub enum Instrument {
    // Pianos
    #[default]
    AcousticGrand,
    BrightAcoustic,
    ElectricGrand,
    HonkyTonk,
    ElectricPiano1,
    ElectricPiano2,
    Harpsichord,
    Clav,
    // Chromatic percussion
    Celesta,
    Glockenspiel,
    MusicBox,
    Vibraphone,
    Marimba,
    Xylophone,
    TubularBells,
    Dulcimer,
    // Organs
    DrawbarOrgan,
    PercussiveOrgan,
    RockOrgan,
    ChurchOrgan,
    ReedOrgan,
    Accordion,
    Harmonica,
    Concertina,
    // Guitars
    AcousticGuitarNylon,
    AcousticGuitarSteel,
    ElectricGuitarJazz,
    ElectricGuitarClean,
    ElectricGuitarMuted,
    OverdrivenGuitar,
    DistortedGuitar,
    GuitarHarmonics,
    // Basses
    AcousticBass,
    ElectricBassFinger,
    ElectricBassPick,
    FretlessBass,
    SlapBass1,
    SlapBass2,
    SynthBass1,
    SynthBass2,
    // Strings
    Violin,
    Viola,
    Cello,
    Contrabass,
    TremoloStrings,
    PizzicatoStrings,
    OrchestralHarp,
    Timpani,
    // Ensembles
    StringEnsemble1,
    StringEnsemble2,
    Synthstrings1,
    Synthstrings2,
    ChoirAahs,
    VoiceOohs,
    SynthVoice,
    OrchestraHit,
    // Brass
    Trumpet,
    Trombone,
    Tuba,
    MutedTrumpet,
    FrenchHorn,
    BrassSection,
    Synthbrass1,
    Synthbrass2,
    // Reeds
    SopranoSax,
    AltoSax,
    TenorSax,
    BaritoneSax,
    Oboe,
    EnglishHorn,
    Bassoon,
    Clarinet,
    // Pipes
    Piccolo,
    Flute,
    Recorder,
    PanFlute,
    BlownBottle,
    Shakuhachi,
    Whistle,
    Ocarina,
    // Synthesizer leads
    Lead1Square,
    Lead2Sawtooth,
    Lead3Calliope,
    Lead4Chiff,
    Lead5Charang,
    Lead6Voice,
    Lead7Fifths,
    Lead8BassLead,
    // Synthesizer pads
    Pad1NewAge,
    Pad2Warm,
    Pad3Polysynth,
    Pad4Choir,
    Pad5Bowed,
    Pad6Metallic,
    Pad7Halo,
    Pad8Sweep,
    // Synthesizer effects
    Fx1Rain,
    Fx2Soundtrack,
    Fx3Crystal,
    Fx4Atmosphere,
    Fx5Brightness,
    Fx6Goblins,
    Fx7Echoes,
    Fx8SciFi,
    // From around the world
    Sitar,
    Banjo,
    Shamisen,
    Koto,
    Kalimba,
    Bagpipe,
    Fiddle,
    Shanai,
    // Percussion
    TinkleBell,
    Agogo,
    SteelDrums,
    Woodblock,
    TaikoDrum,
    MelodicTom,
    SynthDrum,
    ReverseCymbal,
    // Sounds
    GuitarFretNoise,
    BreathNoise,
    Seashore,
    BirdTweet,
    TelephoneRing,
    Helicopter,
    Applause,
    Gunshot,
}

impl Instrument {
    /// Its number in a MIDI message, from 0 for a grand piano to 127
    pub const fn program(self) -> u8 {
        self as u8
    }

    /// The part of all loudness that it has, from its softest to its loudest: some instruments are
    /// softer than others at the same dynamic, so that they suit each other
    pub const fn loudness(self) -> (f64, f64) {
        match self {
            Instrument::Flute | Instrument::Oboe | Instrument::Clarinet => (0.0, 0.7),
            Instrument::Bassoon => (0.0, 0.6),
            Instrument::FrenchHorn | Instrument::Viola => (0.1, 0.7),
            Instrument::Trumpet => (0.1, 0.8),
            Instrument::Timpani => (0.2, 0.9),
            Instrument::Violin => (0.2, 1.0),
            Instrument::Cello | Instrument::Contrabass => (0.2, 0.8),
            _ => (0.0, 1.0),
        }
    }
}
