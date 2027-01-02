//! How large notes and rests are next to others, as after a \\tiny

use diana_music::{AgainSign, Event};

/// How many steps of size make something twice as large
const STEPS_TO_DOUBLE: f32 = 6.0;
/// The size of a finger over a note, in hundredths of a step
const USUAL_FINGER: i32 = -500;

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

/// The same for a size in hundredths of a step
pub(super) fn hundredth_scale(size: i32) -> f32 {
    if size == 0 {
        return 1.0;
    }
    (size as f32 / 100.0 / STEPS_TO_DOUBLE).exp2()
}

/// How large the fingers of this event are next to its other signs
pub(super) fn finger_scale(event: &Event) -> f32 {
    match event.finger_size() {
        Some(size) => hundredth_scale(size - USUAL_FINGER),
        None => 1.0,
    }
}

/// The same for a rest or a sign in place of one: slashes are always as large as others
pub(super) fn rest_scale(rest: &Event) -> f32 {
    match rest.again_sign() {
        Some(again) if matches!(again.sign, AgainSign::Slashes(_)) => 1.0,
        _ => scale_of(rest),
    }
}
