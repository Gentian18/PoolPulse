(() => {
    const zoek = document.querySelector('[data-faq-zoek]');
    const vragen = [...document.querySelectorAll('[data-faq-vraag]')];

    // Een link naar een vraag (bijvoorbeeld #ouders-2) opent die vraag meteen.
    const openVraagUitAdres = () => {
        const doel = location.hash ? document.getElementById(decodeURIComponent(location.hash.slice(1))) : null;
        if (doel instanceof HTMLDetailsElement) doel.open = true;
    };
    openVraagUitAdres();
    window.addEventListener('hashchange', openVraagUitAdres);

    if (!zoek) return;
    const veld = zoek.querySelector('input');
    const categorieen = [...document.querySelectorAll('[data-faq-categorie]')];
    const status = document.querySelector('[data-faq-status]');
    const leeg = document.querySelector('[data-faq-leeg]');
    const normaliseer = tekst => tekst.normalize('NFD').replace(/[̀-ͯ]/g, '').toLowerCase();
    const teksten = new Map(vragen.map(vraag => [vraag, normaliseer(vraag.textContent)]));

    // Zonder JavaScript blijft het zoekveld verborgen en zijn alle vragen gewoon zichtbaar.
    zoek.hidden = false;

    veld.addEventListener('input', () => {
        const woorden = normaliseer(veld.value).split(/\s+/).filter(Boolean);
        let aantal = 0;
        vragen.forEach(vraag => {
            const past = woorden.every(woord => teksten.get(vraag).includes(woord));
            vraag.hidden = !past;
            if (past) aantal++;
        });
        categorieen.forEach(categorie => {
            categorie.hidden = !categorie.querySelector('[data-faq-vraag]:not([hidden])');
        });
        leeg.hidden = aantal > 0;
        status.textContent = woorden.length === 0 ? '' : `${aantal} ${aantal === 1 ? 'vraag' : 'vragen'} gevonden`;
    });
})();
