"""Write GeminiKey.cs from the Actions secret.

Prefer AR_MOVIE_SERIES_CHATBOT_API_KEY. If that is empty, use GEMINI_API_KEY.
The value is never printed. An empty or unusable value leaves an empty
constant so the build still succeeds and the app stays on the rules brain.
"""

import os
import re
from pathlib import Path

TOKEN = re.compile(r"^[A-Za-z0-9_\-./+=]{8,512}$")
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


def normalize(raw: str) -> str:
    text = raw.replace("\ufeff", "").strip()
    if "\n" in text or "\r" in text:
        text = text.splitlines()[0].strip()
    if len(text) >= 2 and text[0] == text[-1] and text[0] in "'\"":
        text = text[1:-1].strip()
    if text.lower().startswith("bearer "):
        text = text[7:].strip()
    return text


def rejection(text: str) -> str:
    kinds = set()
    for character in text:
        if character.isspace():
            kinds.add("whitespace")
        elif character in "\"'":
            kinds.add("a quote")
        elif not re.fullmatch(r"[A-Za-z0-9_\-./+=]", character):
            kinds.add("punctuation outside an API token")
    if not kinds:
        return f"length {len(text)} is outside 8–512"
    return f"length {len(text)}; contains {', '.join(sorted(kinds))}"


def chosen() -> tuple[str, str]:
    primary = normalize(os.environ.get(PRIMARY, ""))
    if primary:
        return PRIMARY, primary
    fallback = normalize(os.environ.get(FALLBACK, ""))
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
        print(f"{name} was ignored because it is not a usable token ({rejection(raw)}). The rules brain stays on.")
    elif usable:
        print(f"A key was injected from {name} for this build and was not printed.")
    else:
        print("No Gemini key is set. The rules brain stays on.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
