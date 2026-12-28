use std::rc::Rc;

use diana_music::Symbol;
use diana_random_spi::RandomSource;
use diana_ui_spi::{WindowSize, other_symbol};
use zgui::prelude::*;

use crate::window::pixels;

/// How large each of the four rectangles is, and how far it is from the sides of the window
#[derive(Clone, Copy, PartialEq, Debug)]
pub struct CornerSize {
    pub width_px: f32,
    pub height_px: f32,
    pub margin_px: f32,
}

const RED: &str = "#f38ba8";
const GREEN: &str = "#a6e3a1";
const BLUE: &str = "#89b4fa";
const MAUVE: &str = "#cba6f7";

/// Pressing it shows another one of its symbols
#[component]
fn ColorRect(
    x: f32,
    y: f32,
    size: CornerSize,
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
            style:width = {pixels(size.width_px)},
            style:height = {pixels(size.height_px)},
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
    window: WindowSize,
    size: CornerSize,
) -> AnyView {
    let left = size.margin_px;
    let top = size.margin_px;
    let right = window.width_px - size.margin_px - size.width_px;
    let bottom = window.height_px - size.margin_px - size.height_px;

    AnyView::new(view! {
        ColorRect(x = left, y = top, size = size, color = RED, symbols = top_choices, shown = shown, random = Rc::clone(&random))
        ColorRect(x = right, y = top, size = size, color = GREEN, symbols = top_choices, shown = shown, random = Rc::clone(&random))
        ColorRect(x = left, y = bottom, size = size, color = BLUE, symbols = bottom_choices, shown = shown, random = Rc::clone(&random))
        ColorRect(x = right, y = bottom, size = size, color = MAUVE, symbols = bottom_choices, shown = shown, random = Rc::clone(&random))
    })
}
