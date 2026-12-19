use crate::Staff;

/// Staves played at the same time
#[derive(Clone, PartialEq, Eq, Debug)]
pub struct Score {
    pub staves: Vec<Staff>,
}
