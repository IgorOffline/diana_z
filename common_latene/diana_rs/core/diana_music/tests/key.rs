use diana_music::{Key, Letter, Mode};

fn key(letter: Letter, sharp: bool, mode: Mode) -> Key {
    Key {
        letter,
        sharp,
        mode,
    }
}

#[test]
fn fifths_follow_the_circle_of_fifths() {
    assert_eq!(key(Letter::C, false, Mode::Major).fifths(), 0);
    assert_eq!(key(Letter::D, false, Mode::Major).fifths(), 2);
    assert_eq!(key(Letter::F, false, Mode::Major).fifths(), -1);
    assert_eq!(key(Letter::C, true, Mode::Major).fifths(), 7);
    assert_eq!(key(Letter::A, false, Mode::Minor).fifths(), 0);
    assert_eq!(key(Letter::D, false, Mode::Minor).fifths(), -1);
    assert_eq!(key(Letter::F, true, Mode::Minor).fifths(), 3);
    assert_eq!(key(Letter::G, true, Mode::Minor).fifths(), 5);
}

#[test]
fn alterations_come_from_the_signature() {
    let d_major = key(Letter::D, false, Mode::Major);
    assert_eq!(d_major.alteration(Letter::F), 1);
    assert_eq!(d_major.alteration(Letter::C), 1);
    assert_eq!(d_major.alteration(Letter::G), 0);

    let f_major = key(Letter::F, false, Mode::Major);
    assert_eq!(f_major.alteration(Letter::B), -1);
    assert_eq!(f_major.alteration(Letter::E), 0);
}
