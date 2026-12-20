//! Shows and plays diana_lang/luna/modules/rhythms.luna: dots and ties, by eye and by ear

use diana_audio::{Ensemble, MidiPlayer, Musician};
use diana_env_logger::EnvLogger;
use diana_gfx::{Engraver, LELAND_OTF, RASTRAL_II_XML};
use diana_midir::MidirOut;
use diana_music::{Duration, Key, Letter, Mode, Time};
use diana_rastral_spi::{Rastral, RastralReader};
use diana_roxmltree::RoxmlRastralReader;
use diana_skrifa::SkrifaFont;
use diana_std_clock::ThreadScheduler;
use diana_ui_spi::{Screen, Sheet, Ui};
use diana_zgui::ZguiUi;
use luna_generated::rhythms::dotted_and_tied;

/// A music block has no \key or \time of its own, so it defaults to C major in 4/4
const C_MAJOR: Key = Key {
    letter: Letter::C,
    sharp: false,
    mode: Mode::Major,
};
const COMMON_TIME: Time = Time {
    beats: 4,
    beat: Duration::Quarter,
};

fn main() -> Result<(), String> {
    EnvLogger::install();
    let engraver =
        Engraver::new(SkrifaFont::new(LELAND_OTF).ok_or("Leland.otf is not a valid font")?);
    let rastral: Rastral = RoxmlRastralReader.read(RASTRAL_II_XML)?;
    let rhythms = dotted_and_tied();
    let staff = engraver
        .bass_score(&rastral, &[&rhythms], C_MAJOR, COMMON_TIME)
        .ok_or("Rastral II and Leland cannot draw rhythms.luna")?;
    let musician = Musician::new(
        "Musician (rhythms)",
        rhythms,
        COMMON_TIME,
        MidiPlayer::new(MidirOut::connect("diana")),
    );
    // Playing stops when the window is closed
    let _ensemble = Ensemble::perform(vec![musician], &ThreadScheduler);
    ZguiUi.show(Screen::Sheet(Sheet {
        svg: staff.svg,
        width_px: staff.width_px,
        height_px: staff.height_px,
    }))
}
