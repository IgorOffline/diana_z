//! Shows luna/module/visual_demo.luna, whose pages have every sign that Luna can draw; they turn
//! by themselves, and the keys turn them too; after the last one the window closes

use std::time::{Duration, Instant};

use diana_app::{engraver, rastral, ui, window_paper, window_size};
use diana_generated::regina::{
    DEMO_GFX_CLOSE_AFTER, DEMO_OPENING_TIME, DEMO_PAGE_MARGIN_PX, DEMO_PAGE_TIME,
    VISUAL_DEMO_SCORE_ARA, WINDOW_SCALE,
};
use diana_music::Score;
use diana_ui_spi::{Screen, Sheet, SheetMusic, TimedTurn, Ui};
use luna_generated::visual_demo;

// The sizes, the times and the list of scores are those in regina.dini

/// How much of the window stays empty on each side of a page, at least
const MARGIN_PX: f32 = DEMO_PAGE_MARGIN_PX * WINDOW_SCALE;

/// How long each page but the last is shown
const PAGE_TIME: Duration = Duration::from_millis(DEMO_PAGE_TIME as u64);
/// How long the last page is shown before the window closes
const CLOSE_AFTER: Duration = Duration::from_millis(DEMO_GFX_CLOSE_AFTER as u64);
/// About how long the window takes to open, so that the first page is not shown for a shorter time
const OPENING_TIME: Duration = Duration::from_millis(DEMO_OPENING_TIME as u64);

fn main() -> Result<(), String> {
    let pages = draw(&scores()?)?;
    let start = Instant::now() + OPENING_TIME;
    let turns = turns(pages.len(), start);
    let last_shown = match turns.last() {
        Some(turn) => turn.at,
        None => start,
    };
    ui().show(Screen::SheetMusic(SheetMusic {
        pages,
        turns,
        close_at: Some(last_shown + CLOSE_AFTER),
    }))
}

/// The scores of score_ara in regina.dini, in the order they are shown in
fn scores() -> Result<Vec<Score>, String> {
    let mut scores: Vec<Score> = Vec::new();
    for name in VISUAL_DEMO_SCORE_ARA {
        scores.push(score(name)?);
    }
    Ok(scores)
}

/// The score with this name in visual_demo.luna
fn score(name: &str) -> Result<Score, String> {
    for &(title, score) in visual_demo::SCORES {
        if title == name {
            return Ok(score());
        }
    }
    Err(format!(
        "regina.dini: there is no score '{name}' in visual_demo.luna"
    ))
}

/// Each score on a page of its own, or on more when it does not fit
fn draw(scores: &[Score]) -> Result<Vec<Sheet>, String> {
    let engraver = engraver()?;
    let rastral = rastral();
    let mut pages: Vec<Sheet> = Vec::new();
    for score in scores {
        let drawings = engraver
            .window_pages(&rastral, score, window_paper())
            .ok_or_else(|| {
                format!(
                    "Rastral II and Leland cannot draw {:?}",
                    score.heading.title
                )
            })?;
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
    let window = window_size();
    let wider = (window.width_px - 2.0 * MARGIN_PX) / page.width_px;
    let higher = (window.height_px - 2.0 * MARGIN_PX) / page.height_px;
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
