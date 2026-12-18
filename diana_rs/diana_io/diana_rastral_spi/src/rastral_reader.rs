use crate::Rastral;

pub trait RastralReader {
    fn read(&self, document: &str) -> Result<Rastral, String>;
}
