//! Runs a Diana module that has a main, such as cargo run --bin module hello_world

use std::process::ExitCode;

use diana_generated::PROGRAMS;

fn main() -> ExitCode {
    let name = std::env::args().nth(1).unwrap_or_default();
    let mut names: Vec<&str> = Vec::new();
    for &(program, run) in PROGRAMS {
        if program == name {
            run();
            return ExitCode::SUCCESS;
        }
        names.push(program);
    }
    eprintln!("which module? {}", names.join(", "));
    ExitCode::from(2)
}
