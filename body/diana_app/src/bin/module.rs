//! Runs a Diana module that has a main, such as cargo run --bin module hello_world

use std::process::ExitCode;

use diana_generated::PROGRAMS;

fn main() -> ExitCode {
    let name = std::env::args().nth(1).unwrap_or_default();
    if let Some((_, run)) = PROGRAMS.iter().find(|(program, _)| *program == name) {
        run();
        return ExitCode::SUCCESS;
    }
    let names: Vec<&str> = PROGRAMS.iter().map(|(program, _)| *program).collect();
    eprintln!("which module? {}", names.join(", "));
    ExitCode::from(2)
}
