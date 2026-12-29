/// How the curve of a slur or tie is drawn; it sounds the same in each of these
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum CurveStyle {
    Solid,
    /// As for a slur that only some verses or editions have
    Dashed,
    Dotted,
    /// Dashed up to its middle, and solid from there on
    HalfDashed,
    /// Solid up to its middle, and dashed from there on
    HalfSolid,
}
