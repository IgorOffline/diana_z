pub trait RandomSource {
    fn coin(&self) -> bool;

    fn below(&self, bound: usize) -> usize;
}
