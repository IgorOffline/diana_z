//! Shows luna/module/visual_demo.luna, whose pages have every sign that Luna can draw; they turn
//! by themselves, and the keys turn them too; after the last one the window closes

use std::time::{Duration, Instant};

use diana_app::engraver;
use diana_generated::regina::DEMO_GFX_CLOSE_AFTER;
use diana_gfx::RASTRAL_II_XML;
use diana_music::Score;
use diana_rastral_spi::RastralReader;
use diana_roxmltree::RoxmlRastralReader;
use diana_ui_spi::{Screen, Sheet, SheetMusic, TimedTurn, Ui, WINDOW_HEIGHT_PX, WINDOW_WIDTH_PX};
use diana_zgui::ZguiUi;
use luna_generated::visual_demo;

/// How much of the window stays empty on each side of a page, at least
const MARGIN_PX: f32 = 16.0;

/// How long each page but the last is shown
const PAGE_TIME: Duration = Duration::from_millis(1750);
/// How long the last page is shown before the window closes, as regina.dini says
const CLOSE_AFTER: Duration = Duration::from_millis(DEMO_GFX_CLOSE_AFTER as u64);
/// About how long the window takes to open, so that the first page is not shown for a shorter time
const OPENING_TIME: Duration = Duration::from_millis(900);

fn main() -> Result<(), String> {
    let pages = draw(&scores())?;
    let start = Instant::now() + OPENING_TIME;
    let turns = turns(pages.len(), start);
    let last_shown = match turns.last() {
        Some(turn) => turn.at,
        None => start,
    };
    ZguiUi.show(Screen::SheetMusic(SheetMusic {
        pages,
        turns,
        close_at: Some(last_shown + CLOSE_AFTER),
    }))
}

/// In the order they are shown in
fn scores() -> Vec<Score> {
    vec![
        visual_demo::clefs(),
        visual_demo::keys(),
        visual_demo::times(),
        visual_demo::lengths(),
        visual_demo::accidentals(),
        visual_demo::beams(),
        visual_demo::dynamics(),
        visual_demo::articulations(),
        visual_demo::ornaments(),
        visual_demo::graces(),
        visual_demo::slurs(),
        visual_demo::violin(),
        visual_demo::chords(),
        visual_demo::pedals(),
        visual_demo::voices(),
        visual_demo::repeats(),
        visual_demo::barlines(),
        visual_demo::words(),
        visual_demo::segno(),
        visual_demo::fine(),
        visual_demo::song(),
        visual_demo::chord_names(),
        visual_demo::canon(),
    ]
}

/// Each score on a page of its own, or on more when it does not fit
fn draw(scores: &[Score]) -> Result<Vec<Sheet>, String> {
    let engraver = engraver()?;
    let rastral = RoxmlRastralReader.read(RASTRAL_II_XML)?;
    let mut pages: Vec<Sheet> = Vec::new();
    for score in scores {
        let drawings = engraver
            .window_pages(&rastral, score, WINDOW_WIDTH_PX, WINDOW_HEIGHT_PX)
            .ok_or_else(|| format!("Rastral II and Leland cannot draw {:?}", score.title))?;
        for drawing in drawings {
            pages.push(enlarge(Sheet {
                svg: drawing.svg,
                width_px: drawing.width_px,
                height_px: drawing.height_px,
            }));
        }
    }
    Ok(pages)
}

/// The same page as large as the window lets it be, with some room around it
fn enlarge(page: Sheet) -> Sheet {
    let wider = (WINDOW_WIDTH_PX - 2.0 * MARGIN_PX) / page.width_px;
    let higher = (WINDOW_HEIGHT_PX - 2.0 * MARGIN_PX) / page.height_px;
    let scale = wider.min(higher);
    Sheet {
        svg: page.svg,
        width_px: page.width_px * scale,
        height_px: page.height_px * scale,
    }
}

/// When each page after the first one is shown, which is there from `start` on
fn turns(count: usize, start: Instant) -> Vec<TimedTurn> {
    let mut turns: Vec<TimedTurn> = Vec::new();
    let mut at = start;
    for page in 1..count {
        at += PAGE_TIME;
        turns.push(TimedTurn { at, page });
    }
    turns
}
