//! What articulations do to a note, the same as in LilyPond's MIDI files

use std::time::Duration;

use diana_music::Articulation;

/// Half the note, but never longer than this
const LONGEST_STACCATO: Duration = Duration::from_millis(500);
const STACCATISSIMO: Duration = Duration::from_millis(125);

/// How much harder the note is struck, as a MIDI velocity
pub(crate) fn extra_velocity(articulations: &[Articulation]) -> u8 {
    let mut extra = 0;
    for articulation in articulations {
        extra += match articulation {
            Articulation::Staccato => 4,
            Articulation::Staccatissimo => 6,
            Articulation::Tenuto | Articulation::Portato => 0,
            Articulation::Accent => 20,
            Articulation::Marcato => 40,
        };
    }
    extra
}

/// How long a note sounds that is written `full` long
pub(crate) fn sounding_time(articulations: &[Articulation], full: Duration) -> Duration {
    let mut time = full;
    for articulation in articulations {
        time = match articulation {
            Articulation::Staccato => (time / 2).min(LONGEST_STACCATO),
            Articulation::Staccatissimo => STACCATISSIMO,
            Articulation::Portato => time * 3 / 4,
            Articulation::Tenuto | Articulation::Accent | Articulation::Marcato => time,
        };
    }
    time.min(full)
}
