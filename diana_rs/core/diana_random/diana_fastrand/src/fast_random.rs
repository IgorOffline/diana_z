use diana_random_spi::RandomSource;

pub struct FastRandom;

impl RandomSource for FastRandom {
    fn coin(&self) -> bool {
        fastrand::bool()
    }

    fn below(&self, bound: usize) -> usize {
        fastrand::usize(..bound)
    }
}
