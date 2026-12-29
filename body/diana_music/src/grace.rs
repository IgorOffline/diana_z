use crate::{BeamGroup, Event};

/// Small notes that are played just before the note they belong to, or at its end, and take no time
/// of their own in the bar: their lengths only say how they look, and how fast they are
#[derive(Clone, PartialEq, Eq, Debug)]
pub struct Grace {
    /// Notes and chords, at least one
    pub notes: Vec<Event>,
    /// With a line through the flag, if it has one
    pub is_slashed: bool,
    /// With a slur from the first of them to the note they belong to; the notes have the starts and
    /// ends of all other slurs themselves
    pub is_slurred: bool,
}

impl Grace {
    /// Whether a hairpin that is still open ends at one of its notes
    pub fn ends_hairpin(&self) -> bool {
        self.notes.iter().any(Event::ends_hairpin)
    }

    /// Which of its notes are beamed together: all neighbors that are short enough, unless they
    /// say themselves where a beam starts and ends
    pub fn beams(&self) -> Vec<BeamGroup> {
        let mut groups: Vec<BeamGroup> = Vec::new();
        let mut start = 0;
        for (index, note) in self.notes.iter().enumerate() {
            let is_alone = note.has_no_beam() || note.length().duration.beams() == 0;
            if note.starts_beam() || is_alone {
                add(&mut groups, start, index);
                start = index;
            }
            if note.ends_beam() || is_alone {
                add(&mut groups, start, index + 1);
                start = index + 1;
            }
        }
        add(&mut groups, start, self.notes.len());
        groups
    }
}

/// One note alone is no group
fn add(groups: &mut Vec<BeamGroup>, start: usize, end: usize) {
    if end > start + 1 {
        groups.push(BeamGroup { start, end });
    }
}
