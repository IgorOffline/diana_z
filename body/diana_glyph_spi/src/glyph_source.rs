use crate::Outline;

/// Where the shapes of a font's glyphs come from
pub trait GlyphSource {
    /// None when the font has no glyph for the character
    fn outline(&self, character: char) -> Option<Outline>;

    /// How many font units make one em, which in a SMuFL music font is the height of a staff
    fn units_per_em(&self) -> f32;
}
