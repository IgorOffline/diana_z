#!/usr/bin/env python3
"""Checks the tools against tools/tools.sha256, then runs demo.clj,
which builds Diana from scratch and shows it, with the JDK and Clojure in tools/:
the folder JDK and the three jars in CLOJURE"""

import hashlib
import os
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent
TOOLS = ROOT / "tools"
JDK = TOOLS / "jdk-25.0.5.1+2"
EXE = ".exe" if sys.platform == "win32" else ""
# Clojure itself, and the two libraries it does not start without
CLOJURE = [TOOLS / "clojure-1.12.8.jar",
           TOOLS / "spec.alpha-0.5.238.jar",
           TOOLS / "core.specs.alpha-0.4.74.jar"]


def tool_problems() -> list[str]:
    """What is wrong with the tools, compared with tools.sha256;
    the JDK is not in there, so its folder only has to exist"""
    lines = (TOOLS / "tools.sha256").read_text(encoding="utf-8").splitlines()
    # sha256sum lines: "<hash>  <file>"
    expected = {TOOLS / name: digest for digest, name in (line.split(maxsplit=1) for line in lines)}
    # Each system has its own taplo, so only the one that is here counts
    taplos = {path for path in TOOLS.glob("taplo*/taplo*") if path.is_file()}
    problems = [] if JDK.is_dir() else [f"missing the folder {JDK} (it is git-ignored)"]
    for path in sorted(expected.keys() | taplos):
        if path not in expected:
            problems.append(f"{path} is not listed in tools.sha256")
        elif path.is_file():
            if hashlib.sha256(path.read_bytes()).hexdigest() != expected[path]:
                problems.append(f"{path} is not the file that tools.sha256 expects")
        elif path.suffix == ".jar":
            problems.append(f"missing {path} (it is git-ignored; download it first)")
    return problems


problems = tool_problems()
if problems:
    sys.exit("\n".join(f"demo.py: {problem}" for problem in problems))

# macOS tarballs nest the JDK in Contents/Home
nested = JDK / "Contents" / "Home"
java = (nested if nested.is_dir() else JDK) / "bin" / f"java{EXE}"
try:
    sys.exit(subprocess.run([java, "-cp", os.pathsep.join(map(str, CLOJURE)), "clojure.main",
                             ROOT / "demo.clj"]).returncode)
except KeyboardInterrupt:
    sys.exit(130)
