use spdx::{Expression, LicenseReq, ParseMode};

use crate::policy::{ALLOWED_EXCEPTIONS, ALLOWED_LICENSES};

/// Whether an SPDX license expression lets diana use the crate under an allowed license
///
/// `A OR B` needs one side allowed, `A AND B` needs both, `A WITH E` needs both A and E
///
/// The old `A/B` spelling counts as `A OR B`
pub fn is_allowed(expression: &str) -> Result<bool, String> {
    Expression::parse_mode(expression, ParseMode::LAX)
        .map(|parsed| parsed.evaluate(is_requirement_allowed))
        .map_err(|error| error.reason.to_string())
}

fn is_requirement_allowed(requirement: &LicenseReq) -> bool {
    let license = requirement
        .license
        .id()
        .is_some_and(|license| ALLOWED_LICENSES.contains(&license.name));
    let exception = requirement.addition.as_ref().is_none_or(|addition| {
        addition
            .id()
            .is_some_and(|exception| ALLOWED_EXCEPTIONS.contains(&exception.name))
    });
    license && exception
}
