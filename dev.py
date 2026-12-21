#!/usr/bin/env python3
"""Runs dev.groovy with the JDK and Groovy in tools/ at the repo root:
tools/jdk-<version>/ and tools/groovy-<version>/. Run it with no arguments to see the commands"""

import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent
TOOLS = ROOT / "tools"
EXE = ".exe" if sys.platform == "win32" else ""


def newest(candidates: list[Path], name: str) -> Path:
    found = sorted(path for path in candidates if path.is_file())
    if not found:
        sys.exit(f"{Path(sys.argv[0]).name}: no {name} in {TOOLS}, expected tools/{name}-<version>")
    return found[-1]


def run(script: str) -> None:
    """Runs a Groovy script of the repo root with this command's arguments, then exits as it did"""
    # macOS tarballs nest the JDK in Contents/Home
    java = newest([*TOOLS.glob(f"jdk-*/bin/java{EXE}"),
                   *TOOLS.glob("jdk-*/Contents/Home/bin/java")], "jdk")
    groovy = newest([home / "lib" / f"{home.name}.jar" for home in TOOLS.glob("groovy-*")],
                    "groovy")
    try:
        sys.exit(subprocess.run([java, "-cp", groovy, "groovy.ui.GroovyMain", ROOT / script,
                                 *sys.argv[1:]]).returncode)
    except KeyboardInterrupt:
        sys.exit(130)


if __name__ == "__main__":
    run("dev.groovy")
