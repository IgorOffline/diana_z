/// The words around the music of a score, which are None where it has none
#[derive(Clone, PartialEq, Eq, Default, Debug)]
pub struct Heading {
    /// Over the title, such as To Clara
    pub dedication: Option<String>,
    pub title: Option<String>,
    pub subtitle: Option<String>,
    /// One more line, in small letters
    pub subsubtitle: Option<String>,
    /// At the left, where the composer is at the right
    pub poet: Option<String>,
    /// Between the two, and at the top of every later page
    pub instrument: Option<String>,
    pub composer: Option<String>,
    /// At the left, where the arranger is at the right
    pub meter: Option<String>,
    pub arranger: Option<String>,
    /// Right over the music: the name of a movement at the left, and an opus at the right
    pub piece: Option<String>,
    pub opus: Option<String>,
    /// At the foot of the first page
    pub copyright: Option<String>,
    /// At the foot of the last page
    pub tagline: Option<String>,
}
