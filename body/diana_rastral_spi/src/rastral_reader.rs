use crate::Rastral;

/// Reads a staff size from a document, such as rastral_ii.xml
pub trait RastralReader {
    fn read(&self, document: &str) -> Result<Rastral, String>;
}
