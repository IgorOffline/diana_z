use diana_gfx::{
    EDWIN_BOLD_ITALIC_OTF, EDWIN_BOLD_OTF, EDWIN_ITALIC_OTF, EDWIN_ROMAN_OTF, Engraver, FontGroup,
    LELAND_OTF,
};
use diana_skrifa::SkrifaFont;

use crate::px_per_inch;

/// Draws with the fonts and symbols that Diana brings along, as large as regina.dini says
pub fn engraver() -> Result<Engraver, String> {
    let fonts = FontGroup {
        music: SkrifaFont::load(LELAND_OTF).ok_or("Leland.otf is not a valid font")?,
        text: SkrifaFont::load(EDWIN_ROMAN_OTF).ok_or("Edwin-Roman.otf is not a valid font")?,
        bold_text: SkrifaFont::load(EDWIN_BOLD_OTF).ok_or("Edwin-Bold.otf is not a valid font")?,
        italic_text: SkrifaFont::load(EDWIN_ITALIC_OTF)
            .ok_or("Edwin-Italic.otf is not a valid font")?,
        bold_italic_text: SkrifaFont::load(EDWIN_BOLD_ITALIC_OTF)
            .ok_or("Edwin-BdIta.otf is not a valid font")?,
    };
    Ok(Engraver::new(fonts, px_per_inch()))
}
