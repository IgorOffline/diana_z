/// Which way the bow of a string instrument moves for a note
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub enum Bow {
    /// Away from where the hand holds it, the stronger way
    Down,
    /// Back toward the hand
    Up,
}
