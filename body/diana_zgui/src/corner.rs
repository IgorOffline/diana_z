use std::rc::Rc;

use diana_music::Symbol;
use diana_random_spi::RandomSource;
use diana_ui_spi::other_symbol;
use zgui::prelude::*;

use crate::window::{HEIGHT, WIDTH};

const RECT_WIDTH: f32 = 60.0;
const RECT_HEIGHT: f32 = 40.0;
const MARGIN: f32 = 30.0;

const RED: &str = "#f38ba8";
const GREEN: &str = "#a6e3a1";
const BLUE: &str = "#89b4fa";
const MAUVE: &str = "#cba6f7";

#[derive(Clone, Copy)]
struct Rect2 {
    x: f32,
    y: f32,
    width: f32,
    height: f32,
}

impl Rect2 {
    const fn new(x: f32, y: f32, width: f32, height: f32) -> Self {
        Self {
            x,
            y,
            width,
            height,
        }
    }
}

#[component]
fn ColorRect(
    rect: Rect2,
    color: &'static str,
    symbols: &'static [Symbol],
    shown: RwSignal<Symbol>,
    random: Rc<dyn RandomSource>,
) -> AnyView {
    let px = |value: f32| Some(format!("{value}px"));

    AnyView::new(view! {
        column(
            class = "color-rect",
            style:left = {px(rect.x)},
            style:top = {px(rect.y)},
            style:width = {px(rect.width)},
            style:height = {px(rect.height)},
            style:background-color = color,
            on:click = move |_| shown.update(|symbol| *symbol = other_symbol(&*random, symbols, *symbol))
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
    let right = WIDTH - MARGIN - RECT_WIDTH;
    let bottom = HEIGHT - MARGIN - RECT_HEIGHT;
    let at = |x, y| Rect2::new(x, y, RECT_WIDTH, RECT_HEIGHT);

    AnyView::new(view! {
        ColorRect(rect = at(left, top), color = RED, symbols = top_choices, shown = shown, random = Rc::clone(&random))
        ColorRect(rect = at(right, top), color = GREEN, symbols = top_choices, shown = shown, random = Rc::clone(&random))
        ColorRect(rect = at(left, bottom), color = BLUE, symbols = bottom_choices, shown = shown, random = Rc::clone(&random))
        ColorRect(rect = at(right, bottom), color = MAUVE, symbols = bottom_choices, shown = shown, random = Rc::clone(&random))
    })
}
