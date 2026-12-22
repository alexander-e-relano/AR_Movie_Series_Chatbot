window.marqueeDownload = (name, text) => {
  const blob = new Blob([text], { type: "application/json" });
  const url = URL.createObjectURL(blob);
  const link = document.createElement("a");
  link.href = url;
  link.download = name;
  link.click();
  URL.revokeObjectURL(url);
};

window.marqueeStore = {
  read: (key) => localStorage.getItem(key),
  write: (key, value) => localStorage.setItem(key, value)
};

window.marqueeSession = {
  get: (key) => sessionStorage.getItem(key),
  set: (key, value) => sessionStorage.setItem(key, value)
};

window.marqueeChat = {
  pin: () => {
    const last = document.querySelector(".transcript .turn:last-of-type");
    const chips = document.querySelector(".chips");
    if (!last || !chips) return;
    const limit = chips.getBoundingClientRect().top - 12;
    const bottom = last.getBoundingClientRect().bottom;
    if (bottom > limit) {
    const reduce = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
    window.scrollBy({ top: bottom - limit, behavior: reduce ? "auto" : "smooth" });
  }
  }
};

window.marqueeTheme = {
  read: () => localStorage.getItem("marquee.theme"),
  prefersDark: () => window.matchMedia("(prefers-color-scheme: dark)").matches,
  apply: (theme) => {
    document.documentElement.setAttribute("data-theme", theme);
    localStorage.setItem("marquee.theme", theme);
    const meta = document.querySelector('meta[name="theme-color"]');
    if (meta) meta.setAttribute("content", theme === "light" ? "#f4f5f7" : "#0b0d11");
  }
};

window.marqueeRail = {
  read: () => localStorage.getItem("marquee.rail"),
  apply: (collapsed) => {
    const value = collapsed ? "collapsed" : "expanded";
    document.documentElement.setAttribute("data-rail", value);
    localStorage.setItem("marquee.rail", value);
  }
};
