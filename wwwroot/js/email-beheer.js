(() => {
    const formulier = document.getElementById("sjabloon-formulier");
    const waarschuwing = document.getElementById("sjabloon-waarschuwing");
    if (!formulier || !waarschuwing) return;

    const verplicht = formulier.dataset.verplichteVelden.split(",").filter(Boolean);
    const controleer = () => {
        const tekst = formulier.Onderwerp.value + "\n" + formulier.Body.value;
        const ontbrekend = verplicht.filter(veld => !tekst.includes("{" + veld + "}"));
        waarschuwing.hidden = ontbrekend.length === 0;
        waarschuwing.textContent = "Let op: deze verplichte velden ontbreken: " + ontbrekend.map(veld => "{" + veld + "}").join(", ") + ".";
    };
    formulier.addEventListener("input", controleer);
    controleer();
})();
