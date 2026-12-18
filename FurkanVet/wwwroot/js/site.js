// Basit silme onayları ve yardımcı işlemler
document.addEventListener("submit", function (e) {
    const form = e.target;
    if (form && form.dataset && form.dataset.confirm) {
        if (!window.confirm(form.dataset.confirm)) {
            e.preventDefault();
        }
    }
});
