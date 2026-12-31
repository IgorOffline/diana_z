//! Shows luna/module/visual_demo.luna, whose pages have every sign that Luna can draw; they turn
//! by themselves, and the keys turn them too; after the last one the window closes

use std::time::{Duration, Instant};

use diana_app::{engraver, rastral, ui, window_paper, window_size};
use diana_generated::regina::{
    DEMO_GFX_CLOSE_AFTER, DEMO_OPENING_TIME, DEMO_PAGE_MARGIN_PX, DEMO_PAGE_TIME, WINDOW_SCALE,
};
use diana_music::Score;
use diana_ui_spi::{Screen, Sheet, SheetMusic, TimedTurn, Ui};
use luna_generated::visual_demo;

// The sizes and times are those in regina.dini

/// How much of the window stays empty on each side of a page, at least
const MARGIN_PX: f32 = DEMO_PAGE_MARGIN_PX * WINDOW_SCALE;

/// How long each page but the last is shown
const PAGE_TIME: Duration = Duration::from_millis(DEMO_PAGE_TIME as u64);
/// How long the last page is shown before the window closes
const CLOSE_AFTER: Duration = Duration::from_millis(DEMO_GFX_CLOSE_AFTER as u64);
/// About how long the window takes to open, so that the first page is not shown for a shorter time
const OPENING_TIME: Duration = Duration::from_millis(DEMO_OPENING_TIME as u64);

fn main() -> Result<(), String> {
    let pages = draw(&scores())?;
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

/// In the order they are shown in
fn scores() -> Vec<Score> {
    vec![
        visual_demo::clefs(),
        visual_demo::keys(),
        visual_demo::times(),
        visual_demo::lengths(),
        visual_demo::tuplet_sides(),
        visual_demo::accidentals(),
        visual_demo::beams(),
        visual_demo::uneven(),
        visual_demo::dynamics(),
        visual_demo::articulations(),
        visual_demo::ornaments(),
        visual_demo::graces(),
        visual_demo::slurs(),
        visual_demo::violin(),
        visual_demo::placed_rests(),
        visual_demo::many_rests(),
        visual_demo::parentheses(),
        visual_demo::falls(),
        visual_demo::notes_to_find(),
        visual_demo::rhythm_slashes(),
        visual_demo::accidental_styles(),
        visual_demo::guitar(),
        visual_demo::right_hand(),
        visual_demo::small_mark(),
        visual_demo::rare_sign(),
        visual_demo::small_glissando(),
        visual_demo::small_tie(),
        visual_demo::small_phrase(),
        visual_demo::inner_slur(),
        visual_demo::small_slur(),
        visual_demo::small_arpeggio(),
        visual_demo::small_hairpin(),
        visual_demo::small_dynamic(),
        visual_demo::small_sign(),
        visual_demo::sign(),
        visual_demo::chords(),
        visual_demo::chord_ties(),
        visual_demo::chord_slur(),
        visual_demo::curve_style(),
        visual_demo::slur_label(),
        visual_demo::pitched_trill(),
        visual_demo::length_spelling(),
        visual_demo::hidden_and_small(),
        visual_demo::left_out(),
        visual_demo::later_dynamic(),
        visual_demo::drum_set(),
        visual_demo::chord_open_tie(),
        visual_demo::chord_sign(),
        visual_demo::chord_ornament(),
        visual_demo::pedals(),
        visual_demo::voices(),
        visual_demo::small_directions(),
        visual_demo::few_lines(),
        visual_demo::quarter_tones(),
        visual_demo::instruments(),
        visual_demo::repeats(),
        visual_demo::barlines(),
        visual_demo::words(),
        visual_demo::styles(),
        visual_demo::heading_words(),
        visual_demo::arpeggios(),
        visual_demo::dynamics_over(),
        visual_demo::heads(),
        visual_demo::markup(),
        visual_demo::jazz(),
        visual_demo::passes(),
        visual_demo::segno(),
        visual_demo::fine(),
        visual_demo::song(),
        visual_demo::duet(),
        visual_demo::descant(),
        visual_demo::choir(),
        visual_demo::more_lyrics(),
        visual_demo::orchestra(),
        visual_demo::clarinets(),
        visual_demo::beam_beats(),
        visual_demo::signs_in_words(),
        visual_demo::strings(),
        visual_demo::percent(),
        visual_demo::tremolo(),
        visual_demo::chord_names(),
        visual_demo::turned(),
        visual_demo::tags(),
        visual_demo::colors(),
        visual_demo::shape_notes(),
        visual_demo::shared_heads(),
        visual_demo::two_flutes(),
        visual_demo::figured_bass(),
        visual_demo::figured_repeats(),
        visual_demo::passing_staves(),
        visual_demo::tablature(),
        visual_demo::full_tablature(),
        visual_demo::fret_diagrams(),
        visual_demo::ukulele_diagrams(),
        visual_demo::mandolin_diagrams(),
        visual_demo::own_strings(),
        visual_demo::canon(),
    ]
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
