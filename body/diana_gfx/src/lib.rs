//! How music looks: scores drawn as SVG, on one page or many, with the fonts that Diana brings
//! along

mod asset;
mod engraver;
mod smufl;
mod staff;

pub use asset::{
    EDWIN_BOLD_ITALIC_OTF, EDWIN_BOLD_OTF, EDWIN_ITALIC_OTF, EDWIN_ROMAN_OTF, LELAND_OTF,
};
pub use engraver::{Engraver, FontGroup};
pub use staff::{Paper, Staff};
