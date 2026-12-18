use std::collections::HashMap;

use diana_audio::{D_MAJOR, Duration, Symbol};
use diana_gfx::Engraver;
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
            on:click = move |_| shown.update(|symbol| *symbol = random_other(symbols, *symbol))
        )
    }
}

#[component]
fn Corners(shown: RwSignal<Symbol>) -> impl IntoView {
    let left = MARGIN;
    let top = MARGIN;
    let right = WIDTH - MARGIN - RECT_WIDTH;
    let bottom = HEIGHT - MARGIN - RECT_HEIGHT;
    let at = |x, y| Rect2::new(x, y, RECT_WIDTH, RECT_HEIGHT);

    view! {
        ColorRect(rect = at(left, top), color = RED, symbols = &Symbol::NOTES, shown = shown)
        ColorRect(rect = at(right, top), color = GREEN, symbols = &Symbol::NOTES, shown = shown)
        ColorRect(rect = at(left, bottom), color = BLUE, symbols = &Symbol::RESTS, shown = shown)
        ColorRect(rect = at(right, bottom), color = MAUVE, symbols = &Symbol::RESTS, shown = shown)
    }
}

fn random_other(symbols: &[Symbol], current: Symbol) -> Symbol {
    let others: Vec<Symbol> = symbols
        .iter()
        .copied()
        .filter(|&symbol| symbol != current)
        .collect();
    fastrand::choice(others).unwrap_or(current)
}

fn main() -> Result<(), zgui::Error> {
    let engraver = Engraver::leland();
    let svgs: HashMap<Symbol, String> = engraver
        .symbol_svgs(&[Symbol::NOTES, Symbol::RESTS].concat())
        .expect("Leland has every note and rest");
    let staff = engraver
        .bass_staff(&D_MAJOR)
        .expect("Rastral II and Leland draw the D major scale");
    let heads = fastrand::bool();

    app()
        .with_title("hello_zgui_svg_note")
        .with_size(WIDTH, HEIGHT)
        .with_resizable(false)
        // winit ignores `with_resizable(false)` on Xfce, so pin the size there too.
        .with_min_size(WIDTH, HEIGHT)
        .with_max_size(WIDTH, HEIGHT)
        .with_stylesheet(STYLE)
        .run(move || {
            if heads {
                let px = |value: f32| Some(format!("{value}px"));
                return Either::Left(view! {
                    vector(
                        class = "staff",
                        prop:svg = staff.svg.as_str(),
                        style:width = {px(staff.width_px)},
                        style:height = {px(staff.height_px)}
                    )
                });
            }

            let shown = RwSignal::new(Symbol::Note(Duration::Quarter));
            let svgs = svgs.clone();

            Either::Right(view! {
                vector(class = "note", prop:svg = move || PropValue::from(svgs[&shown.get()].as_str()))
                Corners(shown = shown)
            })
        })
}
