use diana_gfx::{
    EDWIN_BOLD_OTF, EDWIN_ITALIC_OTF, EDWIN_ROMAN_OTF, Engraver, FontGroup, LELAND_OTF,
};
use diana_skrifa::SkrifaFont;

/// Draws with the fonts and symbols that Diana brings along
pub fn engraver() -> Result<Engraver, String> {
    Ok(Engraver::new(FontGroup {
        music: SkrifaFont::load(LELAND_OTF).ok_or("Leland.otf is not a valid font")?,
        text: SkrifaFont::load(EDWIN_ROMAN_OTF).ok_or("Edwin-Roman.otf is not a valid font")?,
        bold_text: SkrifaFont::load(EDWIN_BOLD_OTF).ok_or("Edwin-Bold.otf is not a valid font")?,
        italic_text: SkrifaFont::load(EDWIN_ITALIC_OTF)
            .ok_or("Edwin-Italic.otf is not a valid font")?,
    }))
}
