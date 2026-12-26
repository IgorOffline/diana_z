use std::collections::HashMap;

use diana_glyph_spi::{GlyphSource, Outline};
use diana_music::Symbol;

use crate::smufl;

/// What an engraver draws with
pub struct FontGroup {
    /// The music font
    pub music: Box<dyn GlyphSource>,
    /// The letters of words at notes, such as pizz.
    pub text: Box<dyn GlyphSource>,
    /// Those of a tempo, such as Allegro
    pub bold_text: Box<dyn GlyphSource>,
    /// Those of a word in place of a hairpin, such as cresc.
    pub italic_text: Box<dyn GlyphSource>,
}

/// Draws music as SVG
pub struct Engraver {
    pub(crate) fonts: FontGroup,
}

/// The methods give None when the font has no such glyph
impl Engraver {
    pub fn new(fonts: FontGroup) -> Engraver {
        Engraver { fonts }
    }

    /// Each symbol in a square of its own, all drawn at the same scale
    pub fn symbol_svgs(&self, symbols: &[Symbol]) -> Option<HashMap<Symbol, String>> {
        let mut side = 0.0_f32;
        for &symbol in symbols {
            let bounds = self.outline(smufl::code_point(symbol))?.bounds;
            side = side
                .max(bounds.x_max - bounds.x_min)
                .max(bounds.y_max - bounds.y_min);
        }

        let mut svgs: HashMap<Symbol, String> = HashMap::new();
        for &symbol in symbols {
            let outline = self.outline(smufl::code_point(symbol))?;
            svgs.insert(symbol, square_svg(&outline, side));
        }
        Some(svgs)
    }

    pub(crate) fn outline(&self, character: char) -> Option<Outline> {
        self.fonts.music.outline(character)
    }

    /// How far the glyph reaches to the right of where it is drawn
    pub(crate) fn width(&self, character: char) -> Option<f32> {
        Some(self.outline(character)?.bounds.x_max)
    }

    /// How far to the right of the glyph the next one goes, when several make one line
    pub(crate) fn advance(&self, character: char) -> Option<f32> {
        self.fonts.music.advance(character)
    }

    pub(crate) fn staff_space(&self) -> f32 {
        self.fonts.music.units_per_em() / 4.0
    }
}

/// The glyph in the middle of a square
fn square_svg(outline: &Outline, side: f32) -> String {
    let path = &outline.svg_path;
    let bounds = outline.bounds;
    // Flip: fonts measure y up and SVG measures it down
    let left = (bounds.x_min + bounds.x_max - side) / 2.0;
    let top = (-bounds.y_min - bounds.y_max - side) / 2.0;
    format!(
        r#"<svg xmlns="http://www.w3.org/2000/svg" viewBox="{left} {top} {side} {side}"><path transform="scale(1 -1)" fill="currentColor" d="{path}"/></svg>"#
    )
}
