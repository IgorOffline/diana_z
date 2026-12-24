use diana_glyph_spi::{Bounds, GlyphSource, Outline};
use skrifa::{
    FontRef, MetadataProvider,
    instance::{LocationRef, Size},
    outline::{DrawSettings, pen::SvgPen},
};

pub struct SkrifaFont {
    font: FontRef<'static>,
}

impl SkrifaFont {
    /// The factory of a glyph source; None when the bytes are not a font
    pub fn load(bytes: &'static [u8]) -> Option<Box<dyn GlyphSource>> {
        let font = FontRef::new(bytes).ok()?;
        Some(Box::new(SkrifaFont { font }))
    }
}

impl GlyphSource for SkrifaFont {
    fn outline(&self, character: char) -> Option<Outline> {
        let (size, location) = (Size::unscaled(), LocationRef::default());
        let glyph = self.font.charmap().map(character)?;
        let bounds = self.font.glyph_metrics(size, location).bounds(glyph)?;

        let mut pen = SvgPen::new();
        self.font
            .outline_glyphs()
            .get(glyph)?
            .draw(DrawSettings::unhinted(size, location), &mut pen)
            .ok()?;

        Some(Outline {
            svg_path: pen.to_string(),
            bounds: Bounds {
                x_min: bounds.x_min,
                y_min: bounds.y_min,
                x_max: bounds.x_max,
                y_max: bounds.y_max,
            },
        })
    }

    fn units_per_em(&self) -> f32 {
        self.font
            .metrics(Size::unscaled(), LocationRef::default())
            .units_per_em as f32
    }
}
