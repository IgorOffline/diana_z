//! The arrays of Diana, whose first value is at 0

/// Where the value at the index is, which has to be there
pub fn ara_place(len: usize, index: u32) -> usize {
    let place = index as usize;
    assert!(
        place < len,
        "ara_get {index} is past the end of an array of {len}, whose first value is at 0"
    );
    place
}

pub fn ara_len(len: usize) -> u32 {
    u32::try_from(len).expect("an array in a program is never this long")
}
