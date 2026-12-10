(() => {
    const keuzes = document.getElementById('ti-keuzes');
    const wedstrijd = document.getElementById('ti-wedstrijd');
    const reeks = document.getElementById('ti-reeks');
    const checks = [...document.querySelectorAll('#ti-inschrijving input[type="checkbox"]:not(:disabled)')];
    const knop = document.getElementById('ti-versturen');
    const alles = document.getElementById('ti-alles');
    const plaatsen = Number(knop.dataset.plaatsen);
    wedstrijd.addEventListener('change', () => { reeks.value = ''; keuzes.requestSubmit(); });
    reeks.addEventListener('change', () => keuzes.requestSubmit());
    const update = () => {
        const selectie = checks.filter(check => check.checked);
        document.getElementById('ti-aantal').textContent = `${selectie.length} geselecteerd`;
        document.getElementById('ti-namen').textContent = selectie.length ? selectie.map(check => check.dataset.naam).join(', ') : 'Je hebt nog niemand geselecteerd.';
        document.getElementById('ti-capaciteit').hidden = selectie.length <= plaatsen;
        knop.disabled = selectie.length === 0 || selectie.length > plaatsen;
        alles.disabled = checks.length === 0;
        alles.textContent = checks.length && selectie.length === checks.length ? 'Alles deselecteren' : 'Alles selecteren';
    };
    alles.addEventListener('click', () => { const aanvinken = !checks.every(check => check.checked); checks.forEach(check => check.checked = aanvinken); update(); });
    checks.forEach(check => check.addEventListener('change', update));
    update();
})();
