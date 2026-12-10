/* GENERATED — do not edit. Source: 00-html-css-js/js/. Build: npm run build:js */
(() => {
  // 00-html-css-js/js/gallery.js
  (() => {
    const roots = document.querySelectorAll("#gallery, [data-lightbox]");
    if (!roots.length) return;
    let loaded = false;
    const loadLightbox = () => {
      if (loaded) return;
      loaded = true;
      const script = document.createElement("script");
      script.src = "lightbox.js";
      document.body.append(script);
    };
    if (!("IntersectionObserver" in window)) {
      loadLightbox();
      return;
    }
    const observer = new IntersectionObserver(
      (entries) => {
        if (entries.some((entry) => entry.isIntersecting)) {
          observer.disconnect();
          loadLightbox();
        }
      },
      { rootMargin: "600px" }
    );
    roots.forEach((root) => observer.observe(root));
  })();
})();
