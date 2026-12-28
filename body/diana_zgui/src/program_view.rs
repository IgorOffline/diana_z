use std::time::Duration;

use diana_program_spi::{Keyboard, Painter, Program};
use diana_ui_spi::WindowSize;
use zgui::prelude::*;

use crate::key::{KeyboardState, hear_all_keys};
use crate::window::pixels;
use crate::zgui_painter::ZguiPainter;

/// How often gfx_key_down runs: about once a frame on a 60 Hz display
const FRAME: Duration = Duration::from_micros(16_667);

/// A Diana gfx_main: its slides on a canvas, its key hook every frame,
/// and a timer that runs its on_close and closes the window
///
/// What it draws is `scale` times as large as its numbers say
pub(crate) fn program_view(program: Program, window: WindowSize, scale: f32) -> AnyView {
    let held = KeyboardState::default();
    let shown: RwSignal<usize> = RwSignal::new(0);

    let next_slide_after = Duration::from_millis(program.next_slide_after_ms.into());
    turn_slides(shown, program.slides.len(), next_slide_after);
    close_later(time_open(&program), program.on_close);
    if let Some(key_down) = program.key_down {
        run_every_frame(key_down, held.clone());
    }
    release_when_unfocused(held.clone());

    let root = NodeRef::new();
    hear_all_keys(root);
    let canvas = slide_canvas(program.slides, shown, window, scale);
    let pressed = held.clone();
    let released = held;
    AnyView::new(view! {
        column(
            class = "program-root",
            node_ref = root,
            style:width = {pixels(window.width_px)},
            style:height = {pixels(window.height_px)},
            on:key_down = move |event| pressed.press(event.physical),
            on:key_up = move |event| released.release(event.physical)
        ) {
            {canvas}
        }
    })
}

/// How long the window stays open: until the last slide is shown, and then close_after_ms more
fn time_open(program: &Program) -> Duration {
    let next_slide_after = Duration::from_millis(program.next_slide_after_ms.into());
    let turns = program.slides.len().saturating_sub(1) as u32;
    next_slide_after * turns + Duration::from_millis(program.close_after_ms.into())
}

/// Shows one slide after another, and stays on the last
fn turn_slides(shown: RwSignal<usize>, count: usize, after: Duration) {
    if count < 2 {
        return;
    }
    let timer = set_interval(after, move || {
        let next = shown.get_untracked() + 1;
        if next < count {
            shown.set(next);
        }
    });
    on_cleanup_local(move || drop(timer));
}

fn close_later(after: Duration, on_close: Box<dyn FnOnce()>) {
    let window = use_window();
    let timer = set_timeout(after, move || {
        on_close();
        window.close();
    });
    on_cleanup_local(move || drop(timer));
}

fn run_every_frame(key_down: fn(&dyn Keyboard), held: KeyboardState) {
    let timer = set_interval(FRAME, move || key_down(&held));
    on_cleanup_local(move || drop(timer));
}

fn release_when_unfocused(held: KeyboardState) {
    let listener = use_window().on_focus_change(move |focused| {
        if !focused {
            held.release_all();
        }
    });
    on_cleanup_local(move || drop(listener));
}

fn slide_canvas(
    slides: &'static [fn(&mut dyn Painter)],
    shown: RwSignal<usize>,
    window: WindowSize,
    scale: f32,
) -> AnyView {
    let canvas = zgui::elements::canvas()
        .class("program")
        .style_property("width", pixels(window.width_px))
        .style_property("height", pixels(window.height_px))
        .draw(move |cx| {
            if let Some(slide) = slides.get(shown.get()) {
                slide(&mut ZguiPainter {
                    scene: cx.scene,
                    scale,
                });
            }
        });
    AnyView::new(canvas.into_view())
}
