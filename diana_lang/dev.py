#!/usr/bin/env python3
"""The one entry point for diana_lang: build the Diana and Luna toolchain and use it

  dev.py build                          generate both grammars and compile all the Java
  dev.py hashes [--update]              every module's Rust, checked against <language>/modules.sha256;
                                        --update writes those files from what is generated
  dev.py translate [--module] <in> [out.rs]
                                        one .diana or .luna file, to out.rs or the console
  dev.py module                         diana/modules/*.diana -> diana_rs/lang/diana_generated/src
                                        luna/modules/*.luna   -> diana_rs/lang/luna_generated/src
  dev.py format [file.java|folder ...]  google-java-format, every Java source when none is given
  dev.py check                          the Java is formatted, the generated crates are current and
                                        every module matches its modules.sha256, changing no file

Each language keeps its grammar in <language>/g4, its Java in <language>/src and its sources in
<language>/modules; what both share (Main, CompileError) is in jantlr/src
"""

from __future__ import annotations

import filecmp
import functools
import hashlib
import os
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path

sys.dont_write_bytecode = True  # keep __pycache__ out of the repo

ROOT = Path(__file__).resolve().parent
EXE = ".exe" if os.name == "nt" else ""

LANGUAGES = ("diana", "luna")
JAVA_SOURCES = [ROOT / "jantlr" / "src", *(ROOT / language / "src" for language in LANGUAGES)]

ANTLR = ROOT / "jantlr" / "lib" / "antlr-4.13.2-complete.jar"
JFORMAT = ROOT / "jformat" / "google-java-format-2.0.0-all-deps.jar"
BUILD = ROOT / "jantlr" / "build"
GEN = BUILD / "gen"
CLASSES = BUILD / "classes"
MAIN = "jantlr.Main"

# Each language's modules and the crate their Rust is written into; the fingerprint of every
# file written there is committed in <language>/modules.sha256
CRATES = ROOT.parent / "diana_rs" / "lang"
MODULES = {
    "diana": (ROOT / "diana" / "modules", "*.diana", CRATES / "diana_generated" / "src"),
    "luna": (ROOT / "luna" / "modules", "*.luna", CRATES / "luna_generated" / "src"),
}


def main() -> None:
    command, args = (sys.argv[1], sys.argv[2:]) if len(sys.argv) > 1 else ("", [])
    commands = {
        "build": lambda: build(),
        "hashes": lambda: hashes(args),
        "translate": lambda: translate(args),
        "module": lambda: module(),
        "format": lambda: format_java(args),
        "check": lambda: check(),
    }
    if command not in commands:
        sys.exit(__doc__)
    commands[command]()


@functools.cache  # once per run: check needs it for both the crates and the hashes
def build() -> None:
    """Generate each language's lexer and parser into its own Java package, and compile them
    together with the Java in JAVA_SOURCES"""
    java, javac = jdk_tool("java"), jdk_tool("javac")
    clean(BUILD, "gen", "classes")
    for language in LANGUAGES:
        out = GEN / language
        out.mkdir(parents=True)
        # The lexer comes before its parser, which reads its tokens from <Name>Lexer.tokens
        grammars = [ROOT / language / "g4" / f"{language.capitalize()}{part}.g4"
                    for part in ("Lexer", "Parser")]
        run(java, "-jar", ANTLR, "-visitor", "-no-listener", "-Xexact-output-dir",
            "-package", language, "-o", out, "-lib", out, *grammars)
    run(javac, "-cp", ANTLR, "-d", CLASSES, *files(GEN, "*.java"),
        *(java for folder in JAVA_SOURCES for java in files(folder, "*.java")))


def hashes(args: list[str]) -> None:
    """Every module's generated Rust, checked against the committed <language>/modules.sha256"""
    if args not in ([], ["--update"]):
        sys.exit("usage: dev.py hashes [--update]")
    build()
    with tempfile.TemporaryDirectory() as fresh:
        generated = write_modules({language: Path(fresh) / language for language in MODULES})
    if args:
        for language, digests in generated.items():
            lines = "".join(f"{digest}  {name}\n" for name, digest in sorted(digests.items()))
            hash_file(language).write_text(lines, encoding="utf-8", newline="\n")
        print(f"dev.py: wrote {', '.join(str(hash_file(language)) for language in generated)}")
    rows = hash_rows(generated)
    print_table(rows)
    failed = sum(status != "OK" for status, _, _ in rows)
    print(f"\n{len(rows) - failed}/{len(rows)} OK")
    if failed:
        sys.exit("dev.py: not every module matches its modules.sha256; "
                 "if the change is meant, run dev.py hashes --update")


def hash_file(language: str) -> Path:
    return ROOT / language / "modules.sha256"


def hash_rows(generated: dict[str, dict[str, str]]) -> list[tuple[str, str, str]]:
    """One row per generated file and per stray line of a modules.sha256: status, file, detail

    generated maps each language to its files' fingerprints, as write_modules returns them
    """
    rows = []
    for language, digests in generated.items():
        file = hash_file(language)
        # sha256sum lines: "<hash>  <file>"
        lines = file.read_text(encoding="utf-8").splitlines() if file.is_file() else []
        expected = {name: digest
                    for digest, name in (line.split(maxsplit=1) for line in lines if line.strip())}
        for name, actual in sorted(digests.items()):
            shown = f"{language}/{name}"
            if name not in expected:
                rows.append(("MISSING", shown, "no hash, run dev.py hashes --update"))
            elif expected[name] == actual:
                rows.append(("OK", shown, actual))
            else:
                rows.append(("MISMATCH", shown, f"{actual} (expected {expected[name]})"))
        rows += [("STRAY", f"{language}/{name}", "no longer generated, run dev.py hashes --update")
                 for name in sorted(expected) if name not in digests]
    return rows


def sha256(file: Path) -> str:
    return hashlib.sha256(file.read_bytes()).hexdigest()


def print_table(rows: list[tuple[str, str, str]]) -> None:
    """Rows as columns, each padded to its widest cell plus a 4-space gap"""
    widths = [max(len(row[column]) for row in rows) for column in (0, 1)]
    for status, file, detail in rows:
        print(f"{status:<{widths[0]}}    {file:<{widths[1]}}    {detail}")


def translate(args: list[str]) -> None:
    module_flag = args[:1] == ["--module"]
    paths = args[1:] if module_flag else args
    if not 1 <= len(paths) <= 2:
        sys.exit("usage: dev.py translate [--module] <in.diana|in.luna> [out.rs]")
    build()
    # Resolve the paths against the caller's working directory
    src = Path(paths[0]).resolve()
    out = Path(paths[1]).resolve() if len(paths) > 1 else None
    translate_file(src, out, module_flag)


def translate_file(src: Path, out: Path | None, as_module: bool = False) -> None:
    command = [jdk_tool("java"), "-cp", classpath(ANTLR, CLASSES), MAIN]
    command += ["--module"] if as_module else []
    run(*command, src, *([out] if out else []))


def module() -> None:
    build()
    write_modules({language: target for language, (_, _, target) in MODULES.items()})


def write_modules(targets: dict[str, Path]) -> dict[str, dict[str, str]]:
    """Every module of each language becomes <name>.rs in its target folder, plus a lib.rs
    listing them; returns each language's file names with their fingerprints

    Every .rs file there is generated, so those are deleted first; anything else, such as the
    folder's .gitignore, is kept. The fingerprints are taken before rustfmt, so a newer nightly
    rustfmt does not change them
    """
    generated = {}
    rustfmt = shutil.which("rustfmt") or sys.exit("dev.py: cannot find rustfmt")
    for language, (folder, pattern, _) in MODULES.items():
        target = targets[language]
        target.mkdir(parents=True, exist_ok=True)
        for old in target.glob("*.rs"):
            old.unlink()
        names = []
        for src in files(folder, pattern):
            names.append(Path(src).stem)
            translate_file(Path(src), target / f"{Path(src).stem}.rs", as_module=True)
        lib = "// Generated by diana_lang/dev.py module, do not edit\n\n"
        lib += "".join(f"pub mod {name};\n" for name in sorted(names))
        (target / "lib.rs").write_text(lib, encoding="utf-8")
        generated[language] = {p.name: sha256(p) for p in target.glob("*.rs")}
        run(rustfmt, "--edition", "2024", *sorted(str(p) for p in target.glob("*.rs")))
    return generated


def format_java(args: list[str]) -> None:
    targets = [Path(a).resolve() for a in args] or JAVA_SOURCES
    sources = java_files(targets)
    run(jdk_tool("java"), "-jar", jformat(), "--replace", *sources)
    print(f"dev.py: {len(sources)} Java file(s) formatted")


def check() -> None:
    problems = java_is_formatted() + generated_is_current()
    for problem in problems:
        print(f"check: {problem}", file=sys.stderr)
    if problems:
        sys.exit(1)
    print("check: all good")


def java_is_formatted() -> list[str]:
    result = subprocess.run(
        [jdk_tool("java"), "-jar", str(jformat()), "--dry-run", *java_files(JAVA_SOURCES)],
        capture_output=True, text=True,
    )
    if result.returncode != 0:
        return [f"google-java-format failed: {result.stderr.strip()}"]
    return [f"not formatted, run dev.py format: {line}" for line in result.stdout.split()]


def generated_is_current() -> list[str]:
    """The generated crates' src folders hold exactly what dev.py module writes today, and
    every file of it matches its committed modules.sha256

    The crates are not committed, so this compares against what is on disk; hidden files such
    as the folder's .gitignore are not generated, so they are not compared
    """
    build()
    problems = []
    with tempfile.TemporaryDirectory() as fresh:
        targets = {language: Path(fresh) / language for language in MODULES}
        digests = write_modules(targets)
        problems += [f"{status.lower()} in modules.sha256: {file}: {detail}"
                     for status, file, detail in hash_rows(digests) if status != "OK"]
        for language, (_, _, generated) in MODULES.items():
            fresh_names = sorted(p.name for p in targets[language].iterdir())
            names = sorted(
                p.name for p in generated.iterdir() if not p.name.startswith(".")
            ) if generated.is_dir() else []
            problems += [f"missing, run dev.py module: {generated / name}"
                         for name in fresh_names if name not in names]
            problems += [f"no longer generated, delete it: {generated / name}"
                         for name in names if name not in fresh_names]
            problems += [
                f"out of date, run dev.py module: {generated / name}"
                for name in fresh_names
                if name in names
                and not filecmp.cmp(targets[language] / name, generated / name, shallow=False)
            ]
    return problems


def jformat() -> Path:
    if not JFORMAT.is_file():
        sys.exit(f"dev.py: missing {JFORMAT} (it is git-ignored; download it first)")
    return JFORMAT


def java_files(targets: list[Path]) -> list[str]:
    found: set[Path] = set()
    for target in targets:
        if target.is_dir():
            found.update(p for p in target.rglob("*.java") if p.is_file())
        elif target.suffix == ".java" and target.is_file():
            found.add(target)
        else:
            sys.exit(f"dev.py: not a .java file or folder: {target}")
    if not found:
        sys.exit(f"dev.py: no .java files in {', '.join(map(str, targets))}")
    return sorted(str(p) for p in found)


def _jdk_homes() -> list[Path]:
    """Candidate JDK homes: the repo's jdk/ folder first, then JAVA_HOME"""
    homes: list[Path] = []
    for jdk in sorted((ROOT / "jdk").glob("jdk-*"), reverse=True):
        homes += [jdk, jdk / "Contents" / "Home"]  # macOS tarballs nest the JDK
    if os.environ.get("JAVA_HOME"):
        homes.append(Path(os.environ["JAVA_HOME"]))
    return homes


def jdk_tool(name: str) -> str:
    """Path to a JDK executable such as 'java' or 'javac'"""
    for home in _jdk_homes():
        tool = home / "bin" / f"{name}{EXE}"
        if tool.is_file() and os.access(tool, os.X_OK):
            return str(tool)
    found = shutil.which(name)
    if found:
        print(f"dev.py: no repo JDK for this platform, using {name} from PATH: {found}")
        return found
    sys.exit(f"dev.py: cannot find '{name}': put a JDK under {ROOT / 'jdk'} or set JAVA_HOME")


def classpath(*parts: str | Path) -> str:
    return os.pathsep.join(str(p) for p in parts)


def files(folder: Path, pattern: str) -> list[str]:
    found = sorted(str(p) for p in folder.rglob(pattern) if p.is_file())
    if not found:
        sys.exit(f"dev.py: no {pattern} files under {folder}")
    return found


def run(*cmd: str | Path) -> None:
    """Run a command; on failure, exit with its exit code"""
    result = subprocess.run([str(c) for c in cmd])
    if result.returncode != 0:
        sys.exit(result.returncode)


def clean(folder: Path, *subdirs: str) -> None:
    shutil.rmtree(folder, ignore_errors=True)
    for sub in subdirs or ("",):
        (folder / sub).mkdir(parents=True, exist_ok=True)


if __name__ == "__main__":
    main()
