//! How a hairpin is drawn: as a wedge, or as a word such as cresc. with a line after it

use diana_music::{Event, Hairpin, HairpinWord, LineStyle};

#[derive(Clone, Copy)]
pub(super) enum HairpinStyle {
    Wedge {
        hairpin: Hairpin,
        /// Whether it goes on to the note that ends it when a barline is right before that note
        goes_over_barline: bool,
    },
    Word {
        word: HairpinWord,
        line: LineStyle,
    },
}

impl HairpinStyle {
    pub(super) fn of(event: &Event) -> Option<HairpinStyle> {
        match event.hairpin_word() {
            Some(word) => Some(HairpinStyle::Word {
                word,
                line: event.hairpin_line_style(),
            }),
            None => event.hairpin().map(|hairpin| HairpinStyle::Wedge {
                hairpin,
                goes_over_barline: event.has_hairpin_over_barline(),
            }),
        }
    }
}
