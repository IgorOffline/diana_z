use diana_rastral_spi::{Rastral, RastralReader};
use roxmltree::{Document, Node};

/// Reads a staff size from XML with roxmltree
pub struct RoxmlRastralReader;

/// An element of the document, such as <line_count>5</line_count>
struct Element {
    name: &'static str,
    text: String,
    is_in_millimeters: bool,
}

impl Element {
    const MILLIMETERS: &'static str = "mm";

    fn read(root: Node, name: &'static str) -> Result<Element, String> {
        for node in root.children() {
            if node.has_tag_name(name) {
                return Ok(Element {
                    name,
                    text: node.text().unwrap_or("").trim().to_string(),
                    is_in_millimeters: node.attribute("unit") == Some(Element::MILLIMETERS),
                });
            }
        }
        Err(format!("<{name}> is missing"))
    }

    fn whole_number(&self) -> Result<usize, String> {
        match self.text.parse::<usize>() {
            Ok(number) => Ok(number),
            Err(_) => Err(format!(
                "<{}> is not a whole number: {}",
                self.name, self.text
            )),
        }
    }

    fn millimeters(&self) -> Result<f32, String> {
        if !self.is_in_millimeters {
            return Err(format!("<{}> must have unit=\"mm\"", self.name));
        }
        match self.text.parse::<f32>() {
            Ok(number) => Ok(number),
            Err(_) => Err(format!("<{}> is not a number: {}", self.name, self.text)),
        }
    }
}

impl RastralReader for RoxmlRastralReader {
    fn read(&self, document: &str) -> Result<Rastral, String> {
        let document = match Document::parse(document) {
            Ok(document) => document,
            Err(error) => return Err(error.to_string()),
        };
        let root = document.root_element();
        let line_count = Element::read(root, "line_count")?;
        let staff_height = Element::read(root, "staff_height")?.millimeters()?;
        Ok(Rastral {
            staff_height_mm: staff_height,
            line_count: line_count.whole_number()?,
            line_thickness_mm: Element::read(root, "line_thickness")?.millimeters()?,
        })
    }
}
