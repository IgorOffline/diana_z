mod smufl;
mod staff;

use std::collections::HashMap;

use diana_glyph_spi::{Bounds, GlyphSource};
use diana_music::Symbol;

pub use staff::Staff;

pub const LELAND_OTF: &[u8] = include_bytes!("../../../asset/font/Leland-0.80/Leland.otf");
pub const RASTRAL_II_XML: &str = include_str!("../../../asset/rastral/II.xml");

pub struct Engraver {
    glyphs: Box<dyn GlyphSource>,
}

impl Engraver {
    pub fn new<G: GlyphSource + 'static>(glyphs: G) -> Self {
        Self {
            glyphs: Box::new(glyphs),
        }
    }

    pub fn symbol_svgs(&self, symbols: &[Symbol]) -> Option<HashMap<Symbol, String>> {
        let glyphs = symbols
            .iter()
            .map(|&symbol| Some((symbol, self.outline(smufl::code_point(symbol))?)))
            .collect::<Option<Vec<_>>>()?;

        let side = glyphs
            .iter()
            .map(|(_, (_, bounds))| (bounds.x_max - bounds.x_min).max(bounds.y_max - bounds.y_min))
            .fold(0.0, f32::max);

        let svgs = glyphs.into_iter().map(|(symbol, (path, bounds))| {
            // Flip: fonts measure y upwards and SVG measures it downwards
            let svg = format!(
                r#"<svg xmlns="http://www.w3.org/2000/svg" viewBox="{} {} {side} {side}"><path transform="scale(1 -1)" fill="currentColor" d="{path}"/></svg>"#,
                (bounds.x_min + bounds.x_max - side) / 2.0,
                (-bounds.y_min - bounds.y_max - side) / 2.0,
            );
            (symbol, svg)
        });
        Some(svgs.collect())
    }

    fn outline(&self, character: char) -> Option<(String, Bounds)> {
        let outline = self.glyphs.outline(character)?;
        Some((outline.svg_path, outline.bounds))
    }

    fn staff_space(&self) -> f32 {
        self.glyphs.units_per_em() / 4.0
    }
}
