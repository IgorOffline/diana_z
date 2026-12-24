use crate::{Clef, Event, Key, Time};

/// One musician's part, as written on one staff
#[derive(Clone, PartialEq, Eq, Debug)]
pub struct Staff {
    pub clef: Clef,
    pub key: Key,
    pub time: Time,
    pub events: Vec<Event>,
}
