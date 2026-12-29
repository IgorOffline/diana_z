/// How long a note is held at a fermata; the musicians choose the time themselves
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub enum Fermata {
    VeryShort,
    Short,
    Normal,
    Long,
    VeryLong,
    /// Short and long as Hans Werner Henze wrote them: half an arc, and an arc with two dots
    HenzeShort,
    HenzeLong,
}
