mod smufl;
mod staff;

use std::collections::HashMap;

use diana_audio::Symbol;
use skrifa::{
    FontRef, MetadataProvider,
    instance::{LocationRef, Size},
    metrics::BoundingBox,
    outline::{DrawSettings, pen::SvgPen},
};

pub use staff::Staff;

const LELAND: &[u8] = include_bytes!("../../asset/font/Leland-0.80/Leland.otf");

pub struct Engraver {
    font: FontRef<'static>,
}

impl Engraver {
    pub fn leland() -> Self {
        Self {
            font: FontRef::new(LELAND).expect("Leland.otf is a valid font"),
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

    fn outline(&self, character: char) -> Option<(String, BoundingBox)> {
        let (size, location) = (Size::unscaled(), LocationRef::default());
        let glyph = self.font.charmap().map(character)?;
        let bounds = self.font.glyph_metrics(size, location).bounds(glyph)?;

        let mut pen = SvgPen::new();
        self.font
            .outline_glyphs()
            .get(glyph)?
            .draw(DrawSettings::unhinted(size, location), &mut pen)
            .ok()?;

        Some((pen.to_string(), bounds))
    }

    fn staff_space(&self) -> f32 {
        self.font
            .metrics(Size::unscaled(), LocationRef::default())
            .units_per_em as f32
            / 4.0
    }
}
