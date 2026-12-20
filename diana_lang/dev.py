#!/usr/bin/env python3
"""Runs dev.groovy with the JDK and Groovy in jdk/ at the repo root:
jdk/jdk-<version>/ and jdk/groovy-<version>/. Run it with no arguments to see the commands"""

import subprocess
import sys
from pathlib import Path

JDK = Path(__file__).resolve().parent.parent / "jdk"
EXE = ".exe" if sys.platform == "win32" else ""


def newest(candidates: list[Path], name: str) -> Path:
    found = sorted(path for path in candidates if path.is_file())
    if not found:
        sys.exit(f"dev.py: no {name} in {JDK}, expected jdk/{name}-<version>")
    return found[-1]


# macOS tarballs nest the JDK in Contents/Home
java = newest([*JDK.glob(f"jdk-*/bin/java{EXE}"), *JDK.glob("jdk-*/Contents/Home/bin/java")],
              "jdk")
groovy = newest([home / "lib" / f"{home.name}.jar" for home in JDK.glob("groovy-*")], "groovy")
script = Path(__file__).resolve().with_suffix(".groovy")
try:
    sys.exit(subprocess.run([java, "-cp", groovy, "groovy.ui.GroovyMain", script,
                             *sys.argv[1:]]).returncode)
except KeyboardInterrupt:
    sys.exit(130)
