use std::cell::Cell;
use std::time::Duration;

use diana_program_spi::Program;
use zgui::prelude::*;
use zgui::reactive::RenderEffect;

use crate::key::HeldKeys;
use crate::zgui_painter::ZguiPainter;

/// How often gfx_key_down runs: about once a frame on a 60 Hz display
const FRAME: Duration = Duration::from_micros(16_667);

/// A Diana gfx_main: its slides on a canvas, its key hook every frame,
/// and a timer that runs its on_close and closes the window
pub(crate) fn program_view(program: Program) -> AnyView {
    let Program {
        slides,
        next_slide_after_ms,
        close_after_ms,
        key_down,
        on_close,
        ..
    } = program;
    let held = HeldKeys::default();
    let window = use_window();

    let shown = RwSignal::new(0_usize);
    let turns = u32::try_from(slides.len().saturating_sub(1)).unwrap_or(u32::MAX);
    let next_slide_after = Duration::from_millis(next_slide_after_ms.into());
    let turning = (turns > 0).then(|| {
        set_interval(next_slide_after, move || {
            if shown.get_untracked() + 1 < slides.len() {
                shown.update(|slide| *slide += 1);
            }
        })
    });

    let on_close = Cell::new(Some(on_close));
    let last_slide_after = next_slide_after * turns;
    let close_after = last_slide_after + Duration::from_millis(close_after_ms.into());
    let closing = set_timeout(close_after, move || {
        if let Some(on_close) = on_close.take() {
            on_close();
        }
        window.close();
    });
    let ticking = key_down.map(|key_down| {
        let held = held.clone();
        set_interval(FRAME, move || key_down(&held))
    });
    let unfocused = {
        let held = held.clone();
        use_window().on_focus_change(move |focused| {
            if !focused {
                held.release_all();
            }
        })
    };
    on_cleanup_local(move || drop((turning, closing, ticking, unfocused)));

    // Nothing in the program takes focus, so its root hears the keys of the whole window
    let root = NodeRef::new();
    let shortcut = RenderEffect::new(move |previous: Option<Option<WindowShortcut>>| {
        drop(previous);
        root.get();
        root.window_shortcut()
    });
    on_cleanup_local(move || drop(shortcut));

    let canvas = zgui::elements::canvas()
        .class("program")
        .draw(move |cx| {
            if let Some(slide) = slides.get(shown.get()) {
                slide(&mut ZguiPainter { scene: cx.scene });
            }
        })
        .into_view();
    let (pressed, released) = (held.clone(), held);

    AnyView::new(view! {
        column(
            class = "program-root",
            node_ref = root,
            on:key_down = move |ev| pressed.press(ev.physical),
            on:key_up = move |ev| released.release(ev.physical)
        ) {
            {canvas}
        }
    })
}
