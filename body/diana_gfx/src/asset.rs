//! The fonts that Diana brings along, built into the program: Edwin for words, in its four
//! styles, and Leland for music

pub const EDWIN_BOLD_OTF: &[u8] = include_bytes!("../../asset/font/Edwin-0.54/Edwin-Bold.otf");
pub const EDWIN_BOLD_ITALIC_OTF: &[u8] =
    include_bytes!("../../asset/font/Edwin-0.54/Edwin-BdIta.otf");
pub const EDWIN_ITALIC_OTF: &[u8] = include_bytes!("../../asset/font/Edwin-0.54/Edwin-Italic.otf");
pub const EDWIN_ROMAN_OTF: &[u8] = include_bytes!("../../asset/font/Edwin-0.54/Edwin-Roman.otf");
pub const LELAND_OTF: &[u8] = include_bytes!("../../asset/font/Leland-0.80/Leland.otf");
