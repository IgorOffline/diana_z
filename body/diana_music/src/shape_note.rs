use crate::{HeadShape, Letter};

/// How the heads of notes show their places in the scale, by which singers read them; each one that
/// is minor starts with la, two places under do
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum ShapeNotes {
    /// Seven shapes, one for each place in the scale
    Aiken,
    AikenMinor,
    /// Four shapes: a major scale is fa sol la fa sol la mi
    SacredHarp,
    SacredHarpMinor,
}

/// A place in the scale by its syllable, and with it the shape of a head; sol has a usual one
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum ScaleStep {
    /// A triangle that stands on its edge
    Do,
    /// A bowl
    Re,
    /// A diamond
    Mi,
    /// A triangle with an upright edge at its stem
    Fa,
    /// A rectangle
    La,
    /// A cone with a round top
    Ti,
}

impl ShapeNotes {
    /// The head of this note in a key with this tonic, whatever accidental it has
    pub(crate) fn head(self, letter: Letter, tonic: Letter) -> HeadShape {
        let place = (letter as usize + 7 - tonic as usize) % 7;
        let step = match self {
            ShapeNotes::Aiken => aiken(place),
            ShapeNotes::AikenMinor => aiken((place + 5) % 7),
            ShapeNotes::SacredHarp => sacred_harp(place),
            ShapeNotes::SacredHarpMinor => sacred_harp((place + 5) % 7),
        };
        match step {
            Some(step) => HeadShape::Scale(step),
            None => HeadShape::Normal,
        }
    }
}

/// None for sol
fn aiken(place: usize) -> Option<ScaleStep> {
    match place {
        0 => Some(ScaleStep::Do),
        1 => Some(ScaleStep::Re),
        2 => Some(ScaleStep::Mi),
        3 => Some(ScaleStep::Fa),
        4 => None,
        5 => Some(ScaleStep::La),
        _ => Some(ScaleStep::Ti),
    }
}

/// None for sol
fn sacred_harp(place: usize) -> Option<ScaleStep> {
    match place {
        0 | 3 => Some(ScaleStep::Fa),
        1 | 4 => None,
        2 | 5 => Some(ScaleStep::La),
        _ => Some(ScaleStep::Mi),
    }
}
