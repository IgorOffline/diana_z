//! Shows and plays luna/module/rhythm.luna: dots and ties, by eye and by ear

use diana_audio::{Ensemble, MidiPlayer, Musician};
use diana_env_logger::EnvLogger;
use diana_gfx::{Engraver, LELAND_OTF, RASTRAL_II_XML};
use diana_midir::MidirOut;
use diana_music::{Accidental, Clef, Duration, Event, Key, Letter, Mode, Score, Staff, Time};
use diana_rastral_spi::{Rastral, RastralReader};
use diana_roxmltree::RoxmlRastralReader;
use diana_skrifa::SkrifaFont;
use diana_std_clock::ThreadScheduler;
use diana_ui_spi::{Screen, Sheet, Ui};
use diana_zgui::ZguiUi;
use luna_generated::rhythm::dotted_and_tied;

fn main() -> Result<(), String> {
    EnvLogger::install();
    let engraver =
        Engraver::new(SkrifaFont::load(LELAND_OTF).ok_or("Leland.otf is not a valid font")?);
    let rastral: Rastral = RoxmlRastralReader.read(RASTRAL_II_XML)?;
    let score = Score {
        staves: vec![bass_staff(dotted_and_tied())],
    };
    let played = score.unfolded();
    let staff = &played.staves[0];
    let musician = Musician::new(
        "Musician (rhythm)",
        staff.events.clone(),
        staff.meter(),
        played.tempo_changes(),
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
        clef: Clef::Bass,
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
