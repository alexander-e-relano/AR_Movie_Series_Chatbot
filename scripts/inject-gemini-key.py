"""Write GeminiKey.cs from the Actions secret.

Prefer AR_MOVIE_SERIES_CHATBOT_API_KEY. If that is empty, use GEMINI_API_KEY.
The value is never printed. An empty or unusable value leaves an empty
constant so the build still succeeds and the app stays on the rules brain.
"""

import os
import re
from pathlib import Path

TOKEN = re.compile(r"^[A-Za-z0-9_\-]{8,256}$")
TARGET = Path("src/Marquee.App/GeminiKey.cs")
PRIMARY = "AR_MOVIE_SERIES_CHATBOT_API_KEY"
FALLBACK = "GEMINI_API_KEY"


def source(value: str) -> str:
    return (
        "namespace Marquee.App;\n"
        "internal static class GeminiKey\n"
        "{\n"
        f'    public const string Value = "{value}";\n'
        "}\n"
    )


def chosen() -> tuple[str, str]:
    primary = os.environ.get(PRIMARY, "").strip()
    if primary:
        return PRIMARY, primary
    fallback = os.environ.get(FALLBACK, "").strip()
    if fallback:
        return FALLBACK, fallback
    return "", ""


def main() -> int:
    name, raw = chosen()
    usable = raw if TOKEN.fullmatch(raw) else ""
    ignored = bool(raw) and not usable
    try:
        TARGET.write_text(source(usable), encoding="utf-8")
    except OSError:
        print("Could not write GeminiKey.cs. The committed empty key stays in place.")
        return 1
    if ignored:
        print(f"{name} was ignored because it is not a usable token. The rules brain stays on.")
    elif usable:
        print(f"A key was injected from {name} for this build and was not printed.")
    else:
        print("No Gemini key is set. The rules brain stays on.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
