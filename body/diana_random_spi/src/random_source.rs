pub trait RandomSource {
    fn below(&self, bound: usize) -> usize;
}
