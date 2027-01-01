/// How far a sign is drawn from where it would be otherwise, without any effect on the others, in
/// hundredths of the space between two staff lines; below 0 to the left or down
#[derive(Clone, Copy, PartialEq, Eq, PartialOrd, Ord, Debug, Default)]
pub struct SignOffset {
    pub right: i32,
    pub up: i32,
}
