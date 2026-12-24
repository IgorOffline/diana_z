use std::cmp::Ordering;

#[derive(Clone, Copy)]
pub enum Amount {
    Whole(Whole),
    /// Never infinite and never NaN
    Decimal(f64),
}

/// Example: an i128 or a u128
#[derive(Clone, Copy)]
pub struct Whole {
    is_negative: bool,
    size: u128,
}

/// The answers are None when they are too large for any type
impl Amount {
    pub(crate) fn plus(self, other: Amount) -> Option<Amount> {
        match (self, other) {
            (Amount::Whole(left), Amount::Whole(right)) => left.plus(right).map(Amount::Whole),
            _ => Some(Amount::Decimal(self.decimal() + other.decimal())),
        }
    }

    pub(crate) fn minus(self, other: Amount) -> Option<Amount> {
        match (self, other) {
            (Amount::Whole(left), Amount::Whole(right)) => left.minus(right).map(Amount::Whole),
            _ => Some(Amount::Decimal(self.decimal() - other.decimal())),
        }
    }

    pub(crate) fn times(self, other: Amount) -> Option<Amount> {
        match (self, other) {
            (Amount::Whole(left), Amount::Whole(right)) => left.times(right).map(Amount::Whole),
            _ => Some(Amount::Decimal(self.decimal() * other.decimal())),
        }
    }

    /// The other one is not zero
    pub(crate) fn over(self, other: Amount) -> Amount {
        match (self, other) {
            (Amount::Whole(left), Amount::Whole(right)) => Amount::Whole(left.over(right)),
            _ => Amount::Decimal(self.decimal() / other.decimal()),
        }
    }

    /// What is left after dividing, by one that is not zero
    pub(crate) fn left_over(self, other: Amount) -> Amount {
        match (self, other) {
            (Amount::Whole(left), Amount::Whole(right)) => Amount::Whole(left.left_over(right)),
            _ => Amount::Decimal(self.decimal() % other.decimal()),
        }
    }

    pub(crate) fn abs(self) -> Amount {
        match self {
            Amount::Whole(whole) => Amount::Whole(Whole::new(false, whole.size)),
            Amount::Decimal(decimal) => Amount::Decimal(decimal.abs()),
        }
    }

    /// Goes around from low up to high, without high itself; low is less than high
    pub(crate) fn around(self, low: Amount, high: Amount) -> Option<Amount> {
        match (self, low, high) {
            (Amount::Whole(whole), Amount::Whole(low), Amount::Whole(high)) => {
                whole.around(low, high).map(Amount::Whole)
            }
            _ => {
                let start = low.decimal();
                let turn = high.decimal() - start;
                let turned = (self.decimal() - start).rem_euclid(turn) + start;
                Some(Amount::Decimal(turned))
            }
        }
    }

    pub(crate) fn compare(self, other: Amount) -> Ordering {
        match (self, other) {
            (Amount::Whole(left), Amount::Whole(right)) => left.compare(right),
            _ => self
                .decimal()
                .partial_cmp(&other.decimal())
                .expect("a number in a program is never NaN"),
        }
    }

    pub(crate) fn is_zero(self) -> bool {
        match self {
            Amount::Whole(whole) => whole.size == 0,
            Amount::Decimal(decimal) => decimal == 0.0,
        }
    }

    pub(crate) fn decimal(self) -> f64 {
        match self {
            Amount::Whole(whole) if whole.is_negative => -(whole.size as f64),
            Amount::Whole(whole) => whole.size as f64,
            Amount::Decimal(decimal) => decimal,
        }
    }

    /// Straight to f32, as a whole number that goes by way of f64 would be rounded twice
    pub(crate) fn small_decimal(self) -> f32 {
        match self {
            Amount::Whole(whole) if whole.is_negative => -(whole.size as f32),
            Amount::Whole(whole) => whole.size as f32,
            Amount::Decimal(decimal) => decimal as f32,
        }
    }

    /// Without what is after the decimal point; None when it is too large for any whole type
    pub(crate) fn whole(self) -> Option<Whole> {
        match self {
            Amount::Whole(whole) => Some(whole),
            Amount::Decimal(decimal) => {
                let size = decimal.abs().trunc();
                let above_u128 = 2_f64.powi(128);
                (size < above_u128).then(|| Whole::new(decimal < 0.0, size as u128))
            }
        }
    }
}

impl Whole {
    /// Zero has no sign
    pub(crate) fn new(is_negative: bool, size: u128) -> Whole {
        Whole {
            is_negative: is_negative && size > 0,
            size,
        }
    }

    /// As an i128 when it is below zero, for the types that have a sign
    pub(crate) fn below_zero(self) -> Option<i128> {
        self.is_negative
            .then(|| 0_i128.checked_sub_unsigned(self.size))
            .flatten()
    }

    /// As a u128 when it is zero or more
    pub(crate) fn zero_or_more(self) -> Option<u128> {
        (!self.is_negative).then_some(self.size)
    }

    fn plus(self, other: Whole) -> Option<Whole> {
        if self.is_negative == other.is_negative {
            let size = self.size.checked_add(other.size)?;
            return Some(Whole::new(self.is_negative, size));
        }
        let larger = if self.size >= other.size { self } else { other };
        let size = self.size.abs_diff(other.size);
        Some(Whole::new(larger.is_negative, size))
    }

    fn minus(self, other: Whole) -> Option<Whole> {
        self.plus(Whole::new(!other.is_negative, other.size))
    }

    fn times(self, other: Whole) -> Option<Whole> {
        let size = self.size.checked_mul(other.size)?;
        Some(Whole::new(self.is_negative != other.is_negative, size))
    }

    fn over(self, other: Whole) -> Whole {
        Whole::new(
            self.is_negative != other.is_negative,
            self.size / other.size,
        )
    }

    fn left_over(self, other: Whole) -> Whole {
        Whole::new(self.is_negative, self.size % other.size)
    }

    fn around(self, low: Whole, high: Whole) -> Option<Whole> {
        let turn = high.minus(low)?;
        let past = self.minus(low)?.left_over(turn);
        let from_low = if past.is_negative {
            past.plus(turn)?
        } else {
            past
        };
        low.plus(from_low)
    }

    fn compare(self, other: Whole) -> Ordering {
        match (self.is_negative, other.is_negative) {
            (false, false) => self.size.cmp(&other.size),
            (true, true) => other.size.cmp(&self.size),
            (true, false) => Ordering::Less,
            (false, true) => Ordering::Greater,
        }
    }
}
