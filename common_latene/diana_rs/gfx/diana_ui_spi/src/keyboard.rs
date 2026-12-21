use crate::Key;

/// What a Diana gfx_key_down reads: which keys are held down right now
pub trait Keyboard {
    fn is_down(&self, key: Key) -> bool;
}
