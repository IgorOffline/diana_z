use std::collections::HashMap;

use diana_glyph_spi::{GlyphSource, Outline};
use diana_music::Symbol;

use crate::smufl;

/// What an engraver draws with
pub struct FontGroup {
    pub music: Box<dyn GlyphSource>,
    /// The letters of words at notes, such as pizz.
    pub text: Box<dyn GlyphSource>,
    /// Those of a tempo, such as Allegro
    pub bold_text: Box<dyn GlyphSource>,
    /// Those of a word in place of a hairpin, such as cresc.
    pub italic_text: Box<dyn GlyphSource>,
    pub bold_italic_text: Box<dyn GlyphSource>,
}

/// How long an inch is
const MM_PER_INCH: f32 = 25.4;

/// Draws music with these fonts, at this size on screen
pub struct Engraver {
    pub(crate) fonts: FontGroup,
    /// How large what is drawn is on screen
    pub(crate) px_per_mm: f32,
}

/// The methods give None when the font has no such glyph
impl Engraver {
    pub fn new(fonts: FontGroup, px_per_inch: f32) -> Engraver {
        Engraver {
            fonts,
            px_per_mm: px_per_inch / MM_PER_INCH,
        }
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
        self.fonts.music.units_per_em() / smufl::EM_SPACES
    }
}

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
