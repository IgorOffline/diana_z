use crate::Outline;

pub trait GlyphSource {
    fn outline(&self, character: char) -> Option<Outline>;

    fn units_per_em(&self) -> f32;
}
