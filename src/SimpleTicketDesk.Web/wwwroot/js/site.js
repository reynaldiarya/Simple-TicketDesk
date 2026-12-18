// Toggle sidebar versi mobile; di desktop sidebar selalu tampil sehingga script ini hanya efek samping kecil.
document.addEventListener("DOMContentLoaded", function () {
  var sidebar = document.getElementById("app-sidebar");
  var toggle = document.querySelector("[data-sidebar-toggle]");

  if (!sidebar || !toggle) {
    return;
  }

  toggle.addEventListener("click", function () {
    var isOpen = sidebar.classList.toggle("is-open");
    toggle.setAttribute("aria-expanded", isOpen ? "true" : "false");
  });

  document.addEventListener("keydown", function (event) {
    if (event.key === "Escape" && sidebar.classList.contains("is-open")) {
      sidebar.classList.remove("is-open");
      toggle.setAttribute("aria-expanded", "false");
    }
  });
});
