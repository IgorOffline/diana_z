use diana_music::{Clef, Event, Key, Score, Time};

/// What Diana can play and draw of a score so far: each staff's events, in one key and time
pub struct BassParts {
    pub events: Vec<Vec<Event>>,
    pub key: Key,
    pub time: Time,
}

/// The staves of `score` in the bass clef, sharing one key and one time signature
pub fn bass_parts(score: &Score) -> Result<BassParts, String> {
    if score.staves.is_empty() {
        return Err("the score has no staves".to_string());
    }
    let key = score.staves[0].key;
    let time = score.staves[0].time;
    let mut events: Vec<Vec<Event>> = Vec::new();
    for (index, staff) in score.staves.iter().enumerate() {
        let number = index + 1;
        if staff.clef != Clef::Bass {
            return Err(format!(
                "staff {number} is in the {:?} clef: diana can only draw the bass clef so far",
                staff.clef
            ));
        }
        if staff.time != time {
            return Err(format!(
                "staff {number} is in {}/{:?}: all staves must share one time signature",
                staff.time.beats, staff.time.beat
            ));
        }
        if staff.key != key {
            return Err(format!(
                "staff {number} is in another key: all staves must share one"
            ));
        }
        if staff.key.fifths().abs() > 7 {
            return Err(format!(
                "staff {number} is in {:?}: its signature would need double sharps or flats",
                staff.key
            ));
        }
        events.push(staff.events.clone());
    }
    Ok(BassParts { events, key, time })
}
