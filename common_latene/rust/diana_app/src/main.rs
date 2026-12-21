mod bass_parts;

use std::rc::Rc;

use diana_audio::{Ensemble, MidiPlayer, Musician};
use diana_env_logger::EnvLogger;
use diana_fastrand::FastRandom;
use diana_gfx::{Engraver, LELAND_OTF, RASTRAL_II_XML};
use diana_log_spi::info;
use diana_midir::MidirOut;
use diana_music::{Duration, Event, Symbol, Time};
use diana_random_spi::RandomSource;
use diana_rastral_spi::{Rastral, RastralReader};
use diana_roxmltree::RoxmlRastralReader;
use diana_skrifa::SkrifaFont;
use diana_std_clock::ThreadScheduler;
use diana_ui_spi::{Screen, Sheet, SymbolPicker, Ui};
use diana_zgui::ZguiUi;
use luna_generated::practice::practice;

use crate::bass_parts::{BassParts, bass_parts};

/// Flips a coin to pick what to show, unless its argument, heads or tails, has picked already
fn main() -> Result<(), String> {
    EnvLogger::install();
    let engraver =
        Engraver::new(SkrifaFont::new(LELAND_OTF).ok_or("Leland.otf is not a valid font")?);
    let random: Rc<dyn RandomSource> = Rc::new(FastRandom);
    let heads = match std::env::args().nth(1).as_deref() {
        None => random.coin(),
        Some("heads") => true,
        Some("tails") => false,
        Some(other) => return Err(format!("expected heads, tails or nothing, not {other}")),
    };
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
        let BassParts { events, key, time } = bass_parts(&practice())?;
        let [melody, octaves]: [Vec<Event>; 2] = events
            .try_into()
            .map_err(|_| "practice.luna must have exactly two staves")?;
        let staff = engraver
            .bass_score(&rastral, &[&melody, &octaves], key, time)
            .ok_or("Rastral II and Leland cannot draw the two parts")?;
        let _ensemble: Ensemble =
            Ensemble::perform(two_musicians(melody, octaves, time), &ThreadScheduler);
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

/// One musician per staff: they play its events, dots and ties included
fn two_musicians(melody: Vec<Event>, octaves: Vec<Event>, time: Time) -> Vec<Musician> {
    let connect = || MidiPlayer::new(MidirOut::connect("diana"));
    vec![
        Musician::new("Musician 1 (melody)", melody, time, connect()),
        Musician::new("Musician 2 (octaves)", octaves, time, connect()),
    ]
}
