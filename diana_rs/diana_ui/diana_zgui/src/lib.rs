use std::rc::Rc;

use diana_music::Symbol;
use diana_random_spi::{RandomSource, pick_other};
use diana_ui_spi::{Screen, Sheet, SymbolPicker, Ui};
use zgui::prelude::*;

const WIDTH: f32 = 1152.0;
const HEIGHT: f32 = 648.0;

const RECT_WIDTH: f32 = 60.0;
const RECT_HEIGHT: f32 = 40.0;
const MARGIN: f32 = 30.0;

const RED: &str = "#f38ba8";
const GREEN: &str = "#a6e3a1";
const BLUE: &str = "#89b4fa";
const MAUVE: &str = "#cba6f7";

const STYLE: &str = css!(
    ":root {
        background-color: #585b70;
        display: flex;
        align-items: center;
        justify-content: center;
    }

    .note { width: 400px; height: 400px; color: #cdd6f4; }

    .staff { color: #cdd6f4; }

    .color-rect { position: absolute; }"
);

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
) -> impl IntoView {
    let px = |value: f32| Some(format!("{value}px"));

    view! {
        column(
            class = "color-rect",
            style:left = {px(rect.x)},
            style:top = {px(rect.y)},
            style:width = {px(rect.width)},
            style:height = {px(rect.height)},
            style:background-color = color,
            on:click = move |_| shown.update(|symbol| *symbol = pick_other(&*random, symbols, *symbol))
        )
    }
}

#[component]
fn Corners(
    shown: RwSignal<Symbol>,
    top_choices: &'static [Symbol],
    bottom_choices: &'static [Symbol],
    random: Rc<dyn RandomSource>,
) -> impl IntoView {
    let left = MARGIN;
    let top = MARGIN;
    let right = WIDTH - MARGIN - RECT_WIDTH;
    let bottom = HEIGHT - MARGIN - RECT_HEIGHT;
    let at = |x, y| Rect2::new(x, y, RECT_WIDTH, RECT_HEIGHT);

    view! {
        ColorRect(rect = at(left, top), color = RED, symbols = top_choices, shown = shown, random = Rc::clone(&random))
        ColorRect(rect = at(right, top), color = GREEN, symbols = top_choices, shown = shown, random = Rc::clone(&random))
        ColorRect(rect = at(left, bottom), color = BLUE, symbols = bottom_choices, shown = shown, random = Rc::clone(&random))
        ColorRect(rect = at(right, bottom), color = MAUVE, symbols = bottom_choices, shown = shown, random = Rc::clone(&random))
    }
}

pub struct ZguiUi;

impl Ui for ZguiUi {
    fn show(&self, screen: Screen) -> Result<(), String> {
        let window = app()
            .with_title("hello_zgui_svg_note")
            .with_size(WIDTH, HEIGHT)
            .with_resizable(false)
            // winit ignores `with_resizable(false)` on Xfce, so pin the size there too.
            .with_min_size(WIDTH, HEIGHT)
            .with_max_size(WIDTH, HEIGHT)
            .with_stylesheet(STYLE);

        let shown = match screen {
            Screen::Sheet(sheet) => window.run(move || sheet_view(&sheet)),
            Screen::SymbolPicker(picker) => window.run(move || picker_view(&picker)),
        };
        shown.map_err(|error| error.to_string())
    }
}

fn sheet_view(sheet: &Sheet) -> impl IntoView + use<> {
    let px = |value: f32| Some(format!("{value}px"));
    let svg = sheet.svg.clone();
    view! {
        vector(
            class = "staff",
            prop:svg = svg.as_str(),
            style:width = {px(sheet.width_px)},
            style:height = {px(sheet.height_px)}
        )
    }
}

fn picker_view(picker: &SymbolPicker) -> impl IntoView + use<> {
    let shown = RwSignal::new(picker.first);
    let svgs = picker.svgs.clone();
    let (top, bottom) = (picker.top_choices, picker.bottom_choices);
    let random = Rc::clone(&picker.random);

    view! {
        vector(class = "note", prop:svg = move || PropValue::from(svgs[&shown.get()].as_str()))
        Corners(shown = shown, top_choices = top, bottom_choices = bottom, random = random)
    }
}
