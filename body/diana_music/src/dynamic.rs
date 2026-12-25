/// How loud to play, from very soft to very loud, named as musicians write it; or how to strike one
/// note suddenly louder
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub enum Dynamic {
    Ppppp,
    Pppp,
    Ppp,
    Pp,
    P,
    Mp,
    Mf,
    F,
    Ff,
    Fff,
    Ffff,
    Fffff,
    /// Sforzando: only this note is louder
    Sf,
    /// Another way to write it
    Sfz,
    /// Forzando, which is much the same
    Fz,
    /// Rinforzando, which is much the same too
    Rfz,
    /// Loud, and soft right after it
    Fp,
    /// The same, with a sforzando
    Sfp,
}

impl Dynamic {
    /// Whether only the note that has it is louder; what follows it is as loud as before, or soft
    /// after [`Dynamic::Fp`] and [`Dynamic::Sfp`]
    pub const fn is_sudden(self) -> bool {
        matches!(
            self,
            Dynamic::Sf | Dynamic::Sfz | Dynamic::Fz | Dynamic::Rfz | Dynamic::Fp | Dynamic::Sfp
        )
    }
}
