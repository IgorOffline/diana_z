use std::rc::Rc;

use diana_music::Symbol;
use diana_random_spi::RandomSource;
use diana_ui_spi::{WINDOW_HEIGHT_PX, WINDOW_WIDTH_PX, other_symbol};
use zgui::prelude::*;

use crate::window::pixels;

const RECT_WIDTH: f32 = 60.0;
const RECT_HEIGHT: f32 = 40.0;
const MARGIN: f32 = 30.0;

const RED: &str = "#f38ba8";
const GREEN: &str = "#a6e3a1";
const BLUE: &str = "#89b4fa";
const MAUVE: &str = "#cba6f7";

/// Pressing it shows another one of its symbols
#[component]
fn ColorRect(
    x: f32,
    y: f32,
    color: &'static str,
    symbols: &'static [Symbol],
    shown: RwSignal<Symbol>,
    random: Rc<dyn RandomSource>,
) -> AnyView {
    AnyView::new(view! {
        column(
            class = "color-rect",
            style:left = {pixels(x)},
            style:top = {pixels(y)},
            style:width = {pixels(RECT_WIDTH)},
            style:height = {pixels(RECT_HEIGHT)},
            style:background-color = color,
            on:click = move |_| shown.set(other_symbol(&*random, symbols, shown.get_untracked()))
        )
    })
}

#[component]
pub(crate) fn Corners(
    shown: RwSignal<Symbol>,
    top_choices: &'static [Symbol],
    bottom_choices: &'static [Symbol],
    random: Rc<dyn RandomSource>,
) -> AnyView {
    let left = MARGIN;
    let top = MARGIN;
    let right = WINDOW_WIDTH_PX - MARGIN - RECT_WIDTH;
    let bottom = WINDOW_HEIGHT_PX - MARGIN - RECT_HEIGHT;

    AnyView::new(view! {
        ColorRect(x = left, y = top, color = RED, symbols = top_choices, shown = shown, random = Rc::clone(&random))
        ColorRect(x = right, y = top, color = GREEN, symbols = top_choices, shown = shown, random = Rc::clone(&random))
        ColorRect(x = left, y = bottom, color = BLUE, symbols = bottom_choices, shown = shown, random = Rc::clone(&random))
        ColorRect(x = right, y = bottom, color = MAUVE, symbols = bottom_choices, shown = shown, random = Rc::clone(&random))
    })
}
