(() => {
    const formulier = document.getElementById('wedstrijd-toevoegen-formulier');
    const knop = document.getElementById('wedstrijd-toevoegen-knop');
    const status = document.getElementById('wedstrijd-toevoegen-status');
    if (!formulier || !knop || !status) return;

    let bezig = false;
    formulier.addEventListener('submit', event => {
        if (bezig) {
            event.preventDefault();
            return;
        }

        const jqueryFormulier = window.jQuery && window.jQuery(formulier);
        if (event.defaultPrevented || !formulier.checkValidity() ||
            (jqueryFormulier && jqueryFormulier.data('validator') && !jqueryFormulier.valid())) return;

        bezig = true;
        knop.disabled = true;
        knop.textContent = 'Even geduld…';
        status.textContent = 'De wedstrijd wordt opgeslagen en de e-mails worden verstuurd.';
        status.hidden = false;
    });

    window.addEventListener('pageshow', () => {
        bezig = false;
        knop.disabled = false;
        knop.textContent = 'Wedstrijd toevoegen';
        status.hidden = true;
    });
})();
