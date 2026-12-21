/// An opaque color, as Diana writes it: "CBA6F7"_hex
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub struct Color {
    pub red: u8,
    pub green: u8,
    pub blue: u8,
}

impl Color {
    /// 0xCBA6F7 -> red 0xCB, green 0xA6, blue 0xF7; anything above the low 24 bits is ignored
    pub const fn from_hex(rgb: u32) -> Color {
        Color {
            red: (rgb >> 16) as u8,
            green: (rgb >> 8) as u8,
            blue: rgb as u8,
        }
    }
}
