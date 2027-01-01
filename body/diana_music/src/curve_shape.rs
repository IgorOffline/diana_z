use crate::SignOffset;

/// How far the four points that give a slur or a tie its shape are from where they would be
/// otherwise: its start, the two points that pull it away from its notes, and its end
#[derive(Clone, Copy, PartialEq, Eq, PartialOrd, Ord, Debug, Default)]
pub struct CurveShape {
    pub points: [SignOffset; 4],
}

impl CurveShape {
    /// Each as far to the right and up as given here, in hundredths of the space between two staff
    /// lines
    pub fn of(points: [(i32, i32); 4]) -> CurveShape {
        CurveShape {
            points: points.map(|(right, up)| SignOffset { right, up }),
        }
    }
}
