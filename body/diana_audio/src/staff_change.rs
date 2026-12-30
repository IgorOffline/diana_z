use diana_music::{
    Instrument, InstrumentChange, KeyChange, PedalChange, Pitch, Staff, TranspositionChange,
    pedal_changes,
};

/// What changes on a staff while it is played, for the musicians of all its voices
#[derive(Clone, Default, Debug)]
pub struct StaffChanges {
    pub pedals: Vec<PedalChange>,
    pub keys: Vec<KeyChange>,
    /// In order; a grand piano without any
    pub instruments: Vec<InstrumentChange>,
    /// In order; everything sounds as it is written without any
    pub transpositions: Vec<TranspositionChange>,
}

impl StaffChanges {
    /// Repeats must be written out already, as [`Score::unfolded`] does it
    ///
    /// [`Score::unfolded`]: diana_music::Score::unfolded
    pub fn of(staff: &Staff) -> StaffChanges {
        StaffChanges {
            pedals: pedal_changes(&staff.events),
            keys: staff.key_changes(),
            instruments: staff.instrument_changes(),
            transpositions: staff.transposition_changes(),
        }
    }

    /// Those of a line of chord names over this staff, which a grand piano plays without pedals
    pub fn of_chords(staff: &Staff) -> StaffChanges {
        StaffChanges {
            keys: staff.key_changes(),
            ..StaffChanges::default()
        }
    }
}

/// The instrument that plays at this tick, by the changes in order
pub(crate) fn instrument_at(changes: &[InstrumentChange], tick: u32) -> Instrument {
    let mut instrument = Instrument::default();
    for change in changes {
        if change.at <= tick {
            instrument = change.instrument;
        }
    }
    instrument
}

/// What a written middle C sounds like at this tick, by the changes in order
pub(crate) fn middle_c_at(changes: &[TranspositionChange], tick: u32) -> Pitch {
    let mut middle_c = Pitch::MIDDLE_C;
    for change in changes {
        if change.at <= tick {
            middle_c = change.middle_c;
        }
    }
    middle_c
}
