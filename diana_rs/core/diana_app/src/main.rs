use std::rc::Rc;

use diana_audio::{Ensemble, MidiPlayer, Musician};
use diana_env_logger::EnvLogger;
use diana_fastrand::FastRandom;
use diana_gfx::{Engraver, LELAND_OTF, RASTRAL_II_XML};
use diana_log_spi::info;
use diana_midir::MidirOut;
use diana_music::{D_MAJOR, D3, D4, Duration, Pitch, Symbol};
use diana_random_spi::RandomSource;
use diana_rastral_spi::{Rastral, RastralReader};
use diana_roxmltree::RoxmlRastralReader;
use diana_skrifa::SkrifaFont;
use diana_std_clock::ThreadScheduler;
use diana_ui_spi::{Screen, Sheet, SymbolPicker, Ui};
use diana_zgui::ZguiUi;

const REPEATS: u32 = 12;

fn main() -> Result<(), String> {
    EnvLogger::install();
    let engraver =
        Engraver::new(SkrifaFont::new(LELAND_OTF).ok_or("Leland.otf is not a valid font")?);
    let random: Rc<dyn RandomSource> = Rc::new(FastRandom);
    let heads = random.coin();
    info!(
        "Coin flip: {}",
        if heads {
            "heads, showing the sheet and playing it with two musicians"
        } else {
            "tails, showing the notes and rests"
        }
    );

    if heads {
        let rastral: Rastral = RoxmlRastralReader.read(RASTRAL_II_XML)?;
        let scale: Vec<Pitch> = diana_music::repeat(&D_MAJOR, REPEATS);
        let octaves: Vec<Pitch> = diana_music::alternate(D3, D4, scale.len());
        let staff = engraver
            .bass_score(&rastral, &[&scale, &octaves], D_MAJOR.len())
            .ok_or("Rastral II and Leland cannot draw the two parts")?;
        let _ensemble: Ensemble =
            Ensemble::perform(two_musicians(scale, octaves), &ThreadScheduler);
        return ZguiUi.show(Screen::Sheet(Sheet {
            svg: staff.svg,
            width_px: staff.width_px,
            height_px: staff.height_px,
        }));
    }

    let svgs = engraver
        .symbol_svgs(&[Symbol::NOTES, Symbol::RESTS].concat())
        .ok_or("Leland is missing a note or rest")?;
    ZguiUi.show(Screen::SymbolPicker(SymbolPicker {
        svgs,
        first: Symbol::Note(Duration::Quarter),
        top_choices: &Symbol::NOTES,
        bottom_choices: &Symbol::RESTS,
        random,
    }))
}

fn two_musicians(scale: Vec<Pitch>, octaves: Vec<Pitch>) -> Vec<Musician> {
    let connect = || MidiPlayer::new(MidirOut::connect("diana"));
    vec![
        Musician::new("Musician 1 (scale)", scale, D_MAJOR.len(), connect()),
        Musician::new("Musician 2 (octaves)", octaves, D_MAJOR.len(), connect()),
    ]
}
