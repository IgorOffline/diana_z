//! How large notes and rests are next to others, as after a \\tiny

use diana_music::{AgainSign, Event};

/// How many steps of size make something twice as large
const STEPS_TO_DOUBLE: f32 = 6.0;

/// How large the heads or the rest of this event and its signs are, where 1 is as large as others
pub(super) fn scale_of(event: &Event) -> f32 {
    scale(event.size())
}

pub(super) fn scale(size: i8) -> f32 {
    if size == 0 {
        return 1.0;
    }
    (f32::from(size) / STEPS_TO_DOUBLE).exp2()
}

/// The same for a rest or a sign in place of one: slashes are always as large as others
pub(super) fn rest_scale(rest: &Event) -> f32 {
    match rest.again_sign() {
        Some(again) if matches!(again.sign, AgainSign::Slashes(_)) => 1.0,
        _ => scale_of(rest),
    }
}
