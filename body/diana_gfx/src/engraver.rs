use std::collections::HashMap;

use diana_glyph_spi::{GlyphSource, Outline};
use diana_music::Symbol;

use crate::smufl;

/// Draws music as SVG with the glyphs of a music font
pub struct Engraver {
    glyphs: Box<dyn GlyphSource>,
}

/// The methods give None when the font has no such glyph
impl Engraver {
    pub fn new(glyphs: Box<dyn GlyphSource>) -> Engraver {
        Engraver { glyphs }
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
        self.glyphs.outline(character)
    }

    /// How far the glyph reaches to the right of where it is drawn
    pub(crate) fn width(&self, character: char) -> Option<f32> {
        Some(self.outline(character)?.bounds.x_max)
    }

    pub(crate) fn staff_space(&self) -> f32 {
        self.glyphs.units_per_em() / 4.0
    }
}

/// The glyph in the middle of a square
fn square_svg(outline: &Outline, side: f32) -> String {
    let path = &outline.svg_path;
    let bounds = outline.bounds;
    // Flip: fonts measure y upwards and SVG measures it downwards
    let left = (bounds.x_min + bounds.x_max - side) / 2.0;
    let top = (-bounds.y_min - bounds.y_max - side) / 2.0;
    format!(
        r#"<svg xmlns="http://www.w3.org/2000/svg" viewBox="{left} {top} {side} {side}"><path transform="scale(1 -1)" fill="currentColor" d="{path}"/></svg>"#
    )
}
