// Menu: selecting a section's name works like its arrow (open or close),
// and when it opens the section it also goes to the section's first page.
document.addEventListener("click", function (event) {
  var label = event.target.closest(".md-nav--primary .md-nav__item--nested > label.md-nav__link");
  if (!label || event.target.closest(".md-nav__icon")) {
    return;
  }
  var toggle = document.getElementById(label.htmlFor);
  if (toggle && toggle.checked) {
    return;
  }
  var link = label.parentElement.querySelector(":scope > nav a.md-nav__link[href]");
  if (link) {
    event.preventDefault();
    window.location.href = link.href;
  }
});

// Menu: remove the pages this user can't see (their roles and their organization's features), as in the app's menus.
(function () {
  var guideRoot = "/docs/guide/";
  if (window.location.pathname.indexOf(guideRoot) !== 0) {
    return;
  }

  fetch("/docs/guide-hidden.json", { credentials: "same-origin" })
    .then(function (response) { return response.ok ? response.json() : []; })
    .then(function (hiddenPages) {
      if (!hiddenPages || !hiddenPages.length) {
        return;
      }
      var hidden = new Set(hiddenPages);
      document.querySelectorAll(".md-nav--primary a.md-nav__link[href]").forEach(function (link) {
        var path = new URL(link.href, window.location.href).pathname;
        if (path.indexOf(guideRoot) !== 0) {
          return;
        }
        var page = path.substring(guideRoot.length).replace(/index\.html$/, "");
        var isHidden = hidden.has(page) || (page.indexOf("pdf/") === 0 && hidden.has("pdf/"));
        if (isHidden) {
          var item = link.closest(".md-nav__item");
          if (item) {
            item.remove();
          }
        }
      });
      // Sections with no pages left are removed too.
      document.querySelectorAll(".md-nav--primary .md-nav__item--nested").forEach(function (section) {
        if (!section.querySelector("a.md-nav__link[href]")) {
          section.remove();
        }
      });
    })
    .catch(function () { });
})();

// A page that doesn't exist opens the guide's Welcome page instead of "not found".
(function () {
  var heading = document.querySelector(".md-content h1");
  if (!heading || heading.textContent.trim() !== "404 - Not found") {
    return;
  }
  var base = ".";
  try {
    base = JSON.parse(document.getElementById("__config").textContent).base || ".";
  } catch (e) { }
  window.location.replace(new URL(base.replace(/\/?$/, "/") + "welcome/", window.location.href).href);
})();
