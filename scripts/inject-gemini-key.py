"""Write GeminiKey.cs from the GEMINI_API_KEY environment variable.

The value is never printed. An empty or unusable value leaves an empty
constant so the build still succeeds and the app stays on the rules brain.
"""

import os
import re
from pathlib import Path

TOKEN = re.compile(r"^[A-Za-z0-9_\-]{8,256}$")
TARGET = Path("src/Marquee.App/GeminiKey.cs")


def source(value: str) -> str:
    return (
        "namespace Marquee.App;\n"
        "internal static class GeminiKey\n"
        "{\n"
        f'    public const string Value = "{value}";\n'
        "}\n"
    )


def main() -> int:
    raw = os.environ.get("GEMINI_API_KEY", "").strip()
    usable = raw if TOKEN.fullmatch(raw) else ""
    ignored = bool(raw) and not usable
    try:
        TARGET.write_text(source(usable), encoding="utf-8")
    except OSError:
        print("Could not write GeminiKey.cs. The committed empty key stays in place.")
        return 1
    if ignored:
        print("GEMINI_API_KEY was ignored because it is not a usable token. The rules brain stays on.")
    elif usable:
        print("GEMINI_API_KEY was injected for this build and was not printed.")
    else:
        print("GEMINI_API_KEY is missing or empty. The rules brain stays on.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
