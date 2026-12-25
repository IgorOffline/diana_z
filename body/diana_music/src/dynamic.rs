/// How loud to play, from very soft to very loud, named as musicians write it
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub enum Dynamic {
    Ppp,
    Pp,
    P,
    Mp,
    Mf,
    F,
    Ff,
    Fff,
}
