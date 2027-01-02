/// How the line after words such as rit. or cresc. is drawn
#[derive(Clone, Copy, PartialEq, Eq, Debug, Default)]
pub enum LineStyle {
    #[default]
    Dashed,
    Solid,
    /// Only the words
    Hidden,
}

/// How words such as rit. and the line after them are drawn, when that is not as usual; all but the
/// size are in staff spaces, and all in hundredths
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub struct LineLook {
    /// About how far it is from the start of one dash to that of the next; 0 or less draws no line
    pub period: i32,
    /// How much of that is the dash, where 100 is all of it
    pub fraction: u32,
    /// How many steps of size larger the words are, six of which are twice as large
    pub size: i32,
    /// How far the words are to the right of their note, and how far to the left of the middle of
    /// its last note the line ends
    pub start_padding: i32,
    pub end_padding: i32,
    /// How far the line is from the staff at least; None for the usual room
    pub staff_padding: Option<u32>,
    /// Whether the line is at the middle of the words, and not where they stand
    pub is_centered: bool,
}

impl Default for LineLook {
    fn default() -> LineLook {
        LineLook {
            period: 300,
            fraction: 20,
            size: 0,
            start_padding: 25,
            end_padding: 25,
            staff_padding: None,
            is_centered: false,
        }
    }
}
