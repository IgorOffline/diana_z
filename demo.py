#!/usr/bin/env python3
"""Runs demo.groovy, which builds Diana from scratch and shows it,
with the JDK and Groovy in tools/: tools/jdk-<version>/ and tools/groovy-<version>/"""

import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent
TOOLS = ROOT / "tools"
EXE = ".exe" if sys.platform == "win32" else ""


def newest(candidates: list[Path], name: str) -> Path:
    found = sorted(path for path in candidates if path.is_file())
    if not found:
        sys.exit(f"demo.py: no {name} in {TOOLS}, expected tools/{name}-<version>")
    return found[-1]


# macOS tarballs nest the JDK in Contents/Home
java = newest([*TOOLS.glob(f"jdk-*/bin/java{EXE}"), *TOOLS.glob("jdk-*/Contents/Home/bin/java")],
              "jdk")
groovy = newest([home / "lib" / f"{home.name}.jar" for home in TOOLS.glob("groovy-*")], "groovy")
try:
    sys.exit(subprocess.run([java, "-cp", groovy, "groovy.ui.GroovyMain",
                             ROOT / "demo.groovy"]).returncode)
except KeyboardInterrupt:
    sys.exit(130)
