//! Shows and plays luna/module/rhythm.luna: dots and ties, by eye and by ear

use diana_audio::{Ensemble, MidiPlayer, Musician};
use diana_env_logger::EnvLogger;
use diana_gfx::{
    EDWIN_BOLD_OTF, EDWIN_ITALIC_OTF, EDWIN_ROMAN_OTF, Engraver, Fonts, LELAND_OTF, RASTRAL_II_XML,
};
use diana_midir::MidirOut;
use diana_music::{
    Accidental, Clef, Duration, Event, InstrumentName, Key, Letter, Mode, Score, Staff, Time,
    pedal_changes,
};
use diana_rastral_spi::{Rastral, RastralReader};
use diana_roxmltree::RoxmlRastralReader;
use diana_skrifa::SkrifaFont;
use diana_std_clock::ThreadScheduler;
use diana_ui_spi::{Screen, Sheet, Ui};
use diana_zgui::ZguiUi;
use luna_generated::rhythm::dotted_and_tied;

fn main() -> Result<(), String> {
    EnvLogger::install();
    let music = SkrifaFont::load(LELAND_OTF).ok_or("Leland.otf is not a valid font")?;
    let text = SkrifaFont::load(EDWIN_ROMAN_OTF).ok_or("Edwin-Roman.otf is not a valid font")?;
    let bold_text = SkrifaFont::load(EDWIN_BOLD_OTF).ok_or("Edwin-Bold.otf is not a valid font")?;
    let italic_text =
        SkrifaFont::load(EDWIN_ITALIC_OTF).ok_or("Edwin-Italic.otf is not a valid font")?;
    let engraver = Engraver::new(Fonts {
        music,
        text,
        bold_text,
        italic_text,
    });
    let rastral: Rastral = RoxmlRastralReader.read(RASTRAL_II_XML)?;
    let score = Score {
        title: None,
        composer: None,
        staves: vec![bass_staff(dotted_and_tied())],
        pianos: Vec::new(),
    };
    let played = score.unfolded();
    let staff = &played.staves[0];
    let musician = Musician::new(
        "Musician (rhythm)",
        staff.events.clone(),
        staff.meter(),
        played.tempo_changes(),
        pedal_changes(&staff.events),
        MidiPlayer::new(MidirOut::connect("diana")),
    );
    let drawing = engraver
        .score(&rastral, &score)
        .ok_or("Rastral II and Leland cannot draw rhythm.luna")?;
    // Playing stops when the window is closed
    let _ensemble = Ensemble::perform(vec![musician], &ThreadScheduler);
    ZguiUi.show(Screen::Sheet(Sheet {
        svg: drawing.svg,
        width_px: drawing.width_px,
        height_px: drawing.height_px,
    }))
}

/// A music block gives only its events: they are low, so the staff starts in the bass clef,
/// and in 4/4 and C major, as Luna takes them when nothing else is said
fn bass_staff(events: Vec<Event>) -> Staff {
    Staff {
        name: InstrumentName::default(),
        clef: Clef::BASS,
        key: Key {
            letter: Letter::C,
            accidental: Accidental::Natural,
            mode: Mode::Major,
        },
        time: Time {
            beats: 4,
            beat: Duration::Quarter,
        },
        pickup: None,
        events,
    }
}
