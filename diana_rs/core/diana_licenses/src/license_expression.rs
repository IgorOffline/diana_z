use crate::policy::{ALLOWED_EXCEPTIONS, ALLOWED_LICENSES};

/// Whether an SPDX license expression lets diana use the crate under an allowed license
///
/// `A OR B` needs one side allowed, `A AND B` needs both, `A WITH E` needs both A and E
///
/// The old `A/B` spelling counts as `A OR B`
pub fn is_allowed(expression: &str) -> Result<bool, String> {
    let spaced: String = expression
        .replace('/', " OR ")
        .replace('(', " ( ")
        .replace(')', " ) ");
    let tokens: Vec<&str> = spaced.split_whitespace().collect();
    let mut parser: Parser = Parser { tokens, next: 0 };
    let allowed: bool = parser.or_expression()?;
    match parser.peek() {
        None => Ok(allowed),
        Some(token) => Err(format!("unexpected '{token}' in '{expression}'")),
    }
}

struct Parser<'a> {
    tokens: Vec<&'a str>,
    next: usize,
}

impl<'a> Parser<'a> {
    fn peek(&self) -> Option<&'a str> {
        self.tokens.get(self.next).copied()
    }

    fn take(&mut self) -> Result<&'a str, String> {
        let token: &str = self.peek().ok_or("the expression ends too early")?;
        self.next += 1;
        Ok(token)
    }

    fn or_expression(&mut self) -> Result<bool, String> {
        let mut allowed: bool = self.and_expression()?;
        while self.peek() == Some("OR") {
            self.next += 1;
            allowed |= self.and_expression()?;
        }
        Ok(allowed)
    }

    fn and_expression(&mut self) -> Result<bool, String> {
        let mut allowed: bool = self.with_expression()?;
        while self.peek() == Some("AND") {
            self.next += 1;
            allowed &= self.with_expression()?;
        }
        Ok(allowed)
    }

    fn with_expression(&mut self) -> Result<bool, String> {
        let license: bool = self.license()?;
        if self.peek() != Some("WITH") {
            return Ok(license);
        }
        self.next += 1;
        let exception: &str = self.take()?;
        Ok(license && ALLOWED_EXCEPTIONS.contains(&exception))
    }

    fn license(&mut self) -> Result<bool, String> {
        match self.take()? {
            "(" => {
                let allowed: bool = self.or_expression()?;
                match self.take()? {
                    ")" => Ok(allowed),
                    token => Err(format!("expected ')' but found '{token}'")),
                }
            }
            token @ (")" | "OR" | "AND" | "WITH") => Err(format!("unexpected '{token}'")),
            identifier => Ok(ALLOWED_LICENSES.contains(&identifier)),
        }
    }
}
