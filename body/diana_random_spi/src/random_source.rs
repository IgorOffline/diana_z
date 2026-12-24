/// Where random numbers come from
pub trait RandomSource {
    /// A whole number from 0 up to, but not including, `bound`
    fn below(&self, bound: usize) -> usize;
}
