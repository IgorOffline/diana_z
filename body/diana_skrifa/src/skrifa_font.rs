use diana_glyph_spi::{Bounds, GlyphSource, Outline};
use skrifa::{
    FontRef, MetadataProvider,
    instance::{LocationRef, Size},
    outline::{DrawSettings, pen::SvgPen},
};

/// The glyphs of an OpenType font, read with skrifa
pub struct SkrifaFont {
    font: FontRef<'static>,
}

impl SkrifaFont {
    /// The factory of a glyph source; None when the bytes are not a font
    pub fn load(bytes: &'static [u8]) -> Option<Box<dyn GlyphSource>> {
        match FontRef::new(bytes) {
            Ok(font) => Some(Box::new(SkrifaFont { font })),
            Err(_) => None,
        }
    }
}

impl GlyphSource for SkrifaFont {
    fn outline(&self, character: char) -> Option<Outline> {
        let size = Size::unscaled();
        let location = LocationRef::default();
        let glyph = self.font.charmap().map(character)?;
        let bounds = self.font.glyph_metrics(size, location).bounds(glyph)?;

        let mut pen = SvgPen::new();
        let settings = DrawSettings::unhinted(size, location);
        let drawing = self.font.outline_glyphs().get(glyph)?;
        if drawing.draw(settings, &mut pen).is_err() {
            return None;
        }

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

    fn advance(&self, character: char) -> Option<f32> {
        let glyph = self.font.charmap().map(character)?;
        self.font
            .glyph_metrics(Size::unscaled(), LocationRef::default())
            .advance_width(glyph)
    }

    fn units_per_em(&self) -> f32 {
        self.font
            .metrics(Size::unscaled(), LocationRef::default())
            .units_per_em as f32
    }
}
