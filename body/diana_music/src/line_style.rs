/// How the line after words such as rit. or cresc. is drawn
#[derive(Clone, Copy, PartialEq, Eq, Debug, Default)]
pub enum LineStyle {
    #[default]
    Dashed,
    Solid,
    /// Only the words
    Hidden,
}
