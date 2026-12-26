use std::cell::RefCell;
use std::collections::HashSet;
use std::rc::Rc;

use diana_program_spi::{Key, Keyboard};
use diana_ui_spi::PageTurn;
use zgui::prelude::*;
use zgui::reactive::RenderEffect;

/// The keys held down in a window, kept up to date by its key listeners
///
/// A clone shares the same keys, so each listener can have one
#[derive(Clone, Default)]
pub(crate) struct KeyboardState {
    keys: Rc<RefCell<HashSet<Key>>>,
}

impl KeyboardState {
    pub(crate) fn press(&self, physical: PhysicalKey) {
        if let Some(key) = diana_key(physical) {
            self.keys.borrow_mut().insert(key);
        }
    }

    pub(crate) fn release(&self, physical: PhysicalKey) {
        if let Some(key) = diana_key(physical) {
            self.keys.borrow_mut().remove(&key);
        }
    }

    /// A window that loses focus hears no more key releases, so it forgets every held key
    pub(crate) fn release_all(&self) {
        self.keys.borrow_mut().clear();
    }
}

impl Keyboard for KeyboardState {
    fn is_down(&self, key: Key) -> bool {
        self.keys.borrow().contains(&key)
    }
}

/// Nothing in these windows takes focus, so their root hears the keys of the whole window
pub(crate) fn hear_all_keys(root: NodeRef) {
    let shortcut = RenderEffect::new(move |previous: Option<Option<WindowShortcut>>| {
        drop(previous);
        root.get();
        root.window_shortcut()
    });
    on_cleanup_local(move || drop(shortcut));
}

/// How a key turns the pages of music; None for all other keys
pub(crate) fn page_turn(physical: PhysicalKey) -> Option<PageTurn> {
    let PhysicalKey::Code(code) = physical else {
        return None;
    };
    match code {
        KeyCode::ArrowRight | KeyCode::ArrowDown | KeyCode::PageDown | KeyCode::Space => {
            Some(PageTurn::Next)
        }
        KeyCode::ArrowLeft | KeyCode::ArrowUp | KeyCode::PageUp => Some(PageTurn::Previous),
        KeyCode::Home => Some(PageTurn::First),
        KeyCode::End => Some(PageTurn::Last),
        _ => None,
    }
}

/// Where the key sits, so key_w is the same key on every layout
fn diana_key(physical: PhysicalKey) -> Option<Key> {
    let PhysicalKey::Code(code) = physical else {
        return None;
    };
    Some(match code {
        KeyCode::KeyA => Key::A,
        KeyCode::KeyB => Key::B,
        KeyCode::KeyC => Key::C,
        KeyCode::KeyD => Key::D,
        KeyCode::KeyE => Key::E,
        KeyCode::KeyF => Key::F,
        KeyCode::KeyG => Key::G,
        KeyCode::KeyH => Key::H,
        KeyCode::KeyI => Key::I,
        KeyCode::KeyJ => Key::J,
        KeyCode::KeyK => Key::K,
        KeyCode::KeyL => Key::L,
        KeyCode::KeyM => Key::M,
        KeyCode::KeyN => Key::N,
        KeyCode::KeyO => Key::O,
        KeyCode::KeyP => Key::P,
        KeyCode::KeyQ => Key::Q,
        KeyCode::KeyR => Key::R,
        KeyCode::KeyS => Key::S,
        KeyCode::KeyT => Key::T,
        KeyCode::KeyU => Key::U,
        KeyCode::KeyV => Key::V,
        KeyCode::KeyW => Key::W,
        KeyCode::KeyX => Key::X,
        KeyCode::KeyY => Key::Y,
        KeyCode::KeyZ => Key::Z,
        KeyCode::Digit0 => Key::Digit0,
        KeyCode::Digit1 => Key::Digit1,
        KeyCode::Digit2 => Key::Digit2,
        KeyCode::Digit3 => Key::Digit3,
        KeyCode::Digit4 => Key::Digit4,
        KeyCode::Digit5 => Key::Digit5,
        KeyCode::Digit6 => Key::Digit6,
        KeyCode::Digit7 => Key::Digit7,
        KeyCode::Digit8 => Key::Digit8,
        KeyCode::Digit9 => Key::Digit9,
        KeyCode::Space => Key::Space,
        KeyCode::Enter => Key::Enter,
        KeyCode::Escape => Key::Escape,
        KeyCode::Tab => Key::Tab,
        KeyCode::ArrowUp => Key::Up,
        KeyCode::ArrowDown => Key::Down,
        KeyCode::ArrowLeft => Key::Left,
        KeyCode::ArrowRight => Key::Right,
        _ => return None,
    })
}
