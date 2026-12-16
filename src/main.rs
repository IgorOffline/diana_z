use skrifa::{
    FontRef, MetadataProvider,
    instance::{LocationRef, Size},
    outline::{DrawSettings, pen::SvgPen},
};
use zgui::prelude::*;

const LELAND: &[u8] = include_bytes!("../asset/font/Leland-0.80/Leland.otf");

const QUARTER_NOTE: char = '\u{E1D5}';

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
fn ColorRect(rect: Rect2, color: &'static str) -> impl IntoView {
    let px = |value: f32| Some(format!("{value}px"));

    view! {
        column(
            class = "color-rect",
            style:left = {px(rect.x)},
            style:top = {px(rect.y)},
            style:width = {px(rect.width)},
            style:height = {px(rect.height)},
            style:background-color = color
        )
    }
}

#[component]
fn Corners() -> impl IntoView {
    let left = MARGIN;
    let top = MARGIN;
    let right = WIDTH - MARGIN - RECT_WIDTH;
    let bottom = HEIGHT - MARGIN - RECT_HEIGHT;
    let at = |x, y| Rect2::new(x, y, RECT_WIDTH, RECT_HEIGHT);

    view! {
        ColorRect(rect = at(left, top), color = RED)
        ColorRect(rect = at(right, top), color = GREEN)
        ColorRect(rect = at(left, bottom), color = BLUE)
        ColorRect(rect = at(right, bottom), color = MAUVE)
    }
}

fn glyph_svg(font: &FontRef, character: char) -> Option<String> {
    let (size, location) = (Size::unscaled(), LocationRef::default());
    let glyph = font.charmap().map(character)?;
    let bounds = font.glyph_metrics(size, location).bounds(glyph)?;

    let mut pen = SvgPen::new();
    font.outline_glyphs()
        .get(glyph)?
        .draw(DrawSettings::unhinted(size, location), &mut pen)
        .ok()?;

    // Flip: Fonts measure y upwards and SVG measures it downwards
    Some(format!(
        r#"<svg xmlns="http://www.w3.org/2000/svg" viewBox="{} {} {} {}"><path transform="scale(1 -1)" fill="currentColor" d="{}"/></svg>"#,
        bounds.x_min,
        -bounds.y_max,
        bounds.x_max - bounds.x_min,
        bounds.y_max - bounds.y_min,
        pen.to_string(),
    ))
}

fn main() -> Result<(), zgui::Error> {
    let font = FontRef::new(LELAND).expect("Leland.otf is a valid font");
    let note = glyph_svg(&font, QUARTER_NOTE).expect("Leland has a quarter note");

    app()
        .with_title("hello_zgui_svg_note")
        .with_size(WIDTH, HEIGHT)
        .with_resizable(false)
        // winit ignores `with_resizable(false)` on Xfce, so pin the size there too.
        .with_min_size(WIDTH, HEIGHT)
        .with_max_size(WIDTH, HEIGHT)
        .with_stylesheet(STYLE)
        .run(move || {
            view! {
                vector(class = "note", prop:svg = note.as_str())
                Corners()
            }
        })
}
