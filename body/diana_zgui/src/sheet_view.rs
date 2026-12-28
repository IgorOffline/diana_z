use std::time::Instant;

use diana_ui_spi::{PageTurn, SheetMusic, TimedTurn, WindowSize};
use zgui::prelude::*;

use crate::key::{hear_all_keys, page_turn};
use crate::window::pixels;

/// One page of music at a time, in the middle of the window; keys turn it, and so does the music
///
/// A page that a key turned to stays until the music gets to the next page
pub(crate) fn sheet_view(music: SheetMusic, window: WindowSize) -> AnyView {
    let count = music.pages.len();
    let sheets = StoredValue::new(music.pages);
    let shown: RwSignal<usize> = RwSignal::new(0);

    for turn in music.turns {
        turn_later(shown, turn);
    }
    if let Some(at) = music.close_at {
        close_later(at);
    }

    let svg = move || {
        let page = shown.get();
        sheets.with_value(|all| PropValue::from(all[page].svg.as_str()))
    };

    let root = NodeRef::new();
    hear_all_keys(root);
    AnyView::new(view! {
        column(
            class = "sheet-root",
            node_ref = root,
            style:width = {pixels(window.width_px)},
            style:height = {pixels(window.height_px)},
            on:key_down = move |event| {
                if let Some(turn) = page_turn(event.physical) {
                    turn_page(shown, turn, count);
                }
            }
        ) {
            vector(
                class = "staff",
                prop:svg = svg,
                style:width = move || sheets.with_value(|all| pixels(all[shown.get()].width_px)),
                style:height = move || sheets.with_value(|all| pixels(all[shown.get()].height_px))
            )
        }
    })
}

/// Shows the page at its moment, or right away when that has passed already
fn turn_later(shown: RwSignal<usize>, turn: TimedTurn) {
    let after = turn.at.saturating_duration_since(Instant::now());
    let timer = set_timeout(after, move || show(shown, turn.page));
    on_cleanup_local(move || drop(timer));
}

/// Closes the window at its moment, whichever page is shown then
fn close_later(at: Instant) {
    let window = use_window();
    let after = at.saturating_duration_since(Instant::now());
    let timer = set_timeout(after, move || window.close());
    on_cleanup_local(move || drop(timer));
}

fn turn_page(shown: RwSignal<usize>, turn: PageTurn, count: usize) {
    show(shown, turn.from(shown.get_untracked(), count));
}

/// Shows this page; nothing is drawn again when it is shown already
fn show(shown: RwSignal<usize>, page: usize) {
    if shown.get_untracked() != page {
        shown.set(page);
    }
}
