//! Small grids that show where the fingers of a chord go on a guitar, for example

/// A grid with a line for each string, the lowest one at the left, and one for each fret
///
/// String 1 is the highest one, and fret 1 the one nearest to the nut.
#[derive(Clone, PartialEq, Eq, Debug)]
pub struct FretDiagram {
    pub strings: u8,
    /// How many frets it shows, unless its dots need more
    pub least_frets: u8,
    /// How large it is: 100 has its strings one staff space apart
    pub percent: u16,
    pub fingers: DiagramFingers,
    pub dots: Vec<DiagramDot>,
    pub open: Vec<u8>,
    /// The strings that are not played
    pub muted: Vec<u8>,
    pub barres: Vec<Barre>,
}

/// Where the fingers that are written at the dots are to be seen
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub enum DiagramFingers {
    Hidden,
    InDot,
    UnderString,
}

/// A place where a string is pressed down
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub struct DiagramDot {
    pub string: u8,
    pub fret: u8,
    /// 1 to 4, or T for the thumb
    pub finger: Option<char>,
}

/// One finger over several strings
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub struct Barre {
    /// The lowest string, whose number is the higher one
    pub from: u8,
    pub to: u8,
    pub fret: u8,
}

impl FretDiagram {
    /// One without anything on its strings
    pub const fn new(strings: u8) -> FretDiagram {
        FretDiagram {
            strings,
            least_frets: 4,
            percent: 100,
            fingers: DiagramFingers::Hidden,
            dots: Vec::new(),
            open: Vec::new(),
            muted: Vec::new(),
            barres: Vec::new(),
        }
    }

    pub const fn with_frets(mut self, least: u8) -> FretDiagram {
        self.least_frets = least;
        self
    }

    pub const fn with_percent(mut self, percent: u16) -> FretDiagram {
        self.percent = percent;
        self
    }

    pub const fn with_fingers(mut self, fingers: DiagramFingers) -> FretDiagram {
        self.fingers = fingers;
        self
    }

    pub fn with_dot(mut self, string: u8, fret: u8) -> FretDiagram {
        self.dots.push(DiagramDot {
            string,
            fret,
            finger: None,
        });
        self
    }

    pub fn with_finger(mut self, string: u8, fret: u8, finger: char) -> FretDiagram {
        self.dots.push(DiagramDot {
            string,
            fret,
            finger: Some(finger),
        });
        self
    }

    pub fn with_open(mut self, string: u8) -> FretDiagram {
        self.open.push(string);
        self
    }

    pub fn with_muted(mut self, string: u8) -> FretDiagram {
        self.muted.push(string);
        self
    }

    pub fn with_barre(mut self, from: u8, to: u8, fret: u8) -> FretDiagram {
        self.barres.push(Barre { from, to, fret });
        self
    }

    /// The first and the last fret that it shows: from the nut on when all dots are near it, and
    /// else from the lowest one that is used
    pub fn frets(&self) -> (u8, u8) {
        let highest = self.dots.iter().map(|dot| dot.fret).max().unwrap_or(0);
        if highest <= self.least_frets {
            return (1, self.least_frets);
        }
        let dots = self.dots.iter().map(|dot| dot.fret);
        let barres = self.barres.iter().map(|barre| barre.fret);
        let lowest = dots.chain(barres).min().unwrap_or(1);
        (lowest, highest.max(lowest + self.least_frets - 1))
    }
}
