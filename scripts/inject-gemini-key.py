import os
from pathlib import Path

key = os.environ.get("GEMINI_API_KEY", "")
escaped = key.replace("\\", "\\\\").replace('"', '\\"')
Path("src/Marquee.App/GeminiKey.cs").write_text(
    "namespace Marquee.App;\n"
    "internal static class GeminiKey\n"
    "{\n"
    f'    public const string Value = "{escaped}";\n'
    "}\n",
    encoding="utf-8",
)
print("Gemini key injected." if key else "No Gemini key set. The rules brain stays on.")
