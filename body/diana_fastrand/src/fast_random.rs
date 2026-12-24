use diana_random_spi::RandomSource;

/// Random numbers from fastrand, which are not meant for secrets
pub struct FastRandom;

impl RandomSource for FastRandom {
    fn below(&self, bound: usize) -> usize {
        fastrand::usize(..bound)
    }
}
