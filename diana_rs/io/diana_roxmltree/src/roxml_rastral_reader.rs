use diana_rastral_spi::{Rastral, RastralReader};
use roxmltree::{Document, Node};

pub struct RoxmlRastralReader;

impl RoxmlRastralReader {
    const MILLIMETRES: &'static str = "mm";

    fn child<'a>(root: Node<'a, 'a>, name: &str) -> Result<Node<'a, 'a>, String> {
        root.children()
            .find(|node| node.has_tag_name(name))
            .ok_or_else(|| format!("<{name}> is missing"))
    }

    fn text<'a>(root: Node<'a, 'a>, name: &str) -> Result<&'a str, String> {
        Ok(RoxmlRastralReader::child(root, name)?
            .text()
            .unwrap_or("")
            .trim())
    }

    fn millimetres(root: Node<'_, '_>, name: &str) -> Result<f32, String> {
        let node = RoxmlRastralReader::child(root, name)?;
        if node.attribute("unit") != Some(RoxmlRastralReader::MILLIMETRES) {
            return Err(format!("<{name}> must have unit=\"mm\""));
        }
        let value = node.text().unwrap_or("").trim();
        value
            .parse()
            .map_err(|_| format!("<{name}> is not a number: {value}"))
    }
}

impl RastralReader for RoxmlRastralReader {
    fn read(&self, document: &str) -> Result<Rastral, String> {
        let document = Document::parse(document).map_err(|error| error.to_string())?;
        let root = document.root_element();
        let line_count = RoxmlRastralReader::text(root, "line_count")?;

        Ok(Rastral {
            staff_height_mm: RoxmlRastralReader::millimetres(root, "staff_height")?,
            line_count: line_count
                .parse()
                .map_err(|_| format!("<line_count> is not a whole number: {line_count}"))?,
            line_thickness_mm: RoxmlRastralReader::millimetres(root, "line_thickness")?,
        })
    }
}
