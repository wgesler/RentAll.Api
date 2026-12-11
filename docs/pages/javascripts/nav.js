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
