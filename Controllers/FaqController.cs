using Zwemclub.ViewModels;

namespace Zwemclub.Controllers
{
    [AllowAnonymous]
    public class FaqController : Controller
    {
        // De antwoorden volgen de werking van de website; pas ze mee aan wanneer een functie verandert.
        private static readonly List<FaqCategorieViewModel> Categorieen =
        [
            new()
            {
                Id = "lid-worden", Titel = "Lid worden en account", Icoon = "account",
                Omschrijving = "Alles over je account aanmaken, aanmelden en je gegevens beheren.",
                Vragen =
                [
                    new() { Vraag = "Hoe maak ik een account aan?",
                        Antwoord = "Klik bovenaan op Inschrijven. Kies of je een account maakt als zwemmer of als ouder, vul je naam, geboortedatum, geslacht, e-mailadres en telefoonnummer in en kies een wachtwoord. Daarna kun je meteen aanmelden.",
                        LinkTekst = "Account aanmaken", LinkController = "AccountAanmaken", LinkActie = "Index" },
                    new() { Vraag = "Ik ben trainer. Hoe krijg ik een traineraccount?",
                        Antwoord = "Via Inschrijven maak je enkel een account als zwemmer of ouder. Traineraccounts worden door de club aangemaakt. Neem contact op met de voorzitter om een traineraccount aan te vragen.",
                        LinkTekst = "Contact opnemen", LinkController = "Contact", LinkActie = "Index" },
                    new() { Vraag = "Aan welke eisen moet mijn wachtwoord voldoen?",
                        Antwoord = "Je wachtwoord telt minstens 6 tekens en bevat minstens één hoofdletter, één kleine letter, één cijfer en één speciaal teken, zoals ! of ?." },
                    new() { Vraag = "Ik ben mijn wachtwoord vergeten. Wat nu?",
                        Antwoord = "Klik op de aanmeldpagina op Wachtwoord vergeten? en vul je e-mailadres in. Je ontvangt een link om een nieuw wachtwoord in te stellen. Die link blijft 24 uur geldig. Vind je de e-mail niet terug, kijk dan ook bij je ongewenste e-mail.",
                        LinkTekst = "Wachtwoord opnieuw instellen", LinkController = "Wachtwoord", LinkActie = "Vergeten" },
                    new() { Vraag = "Waarom kan ik tijdelijk niet aanmelden?",
                        Antwoord = "Na 5 foute aanmeldpogingen na elkaar wordt je account voor je veiligheid 5 minuten geblokkeerd. Wacht even en probeer daarna opnieuw, of stel een nieuw wachtwoord in." },
                    new() { Vraag = "Hoe pas ik mijn gegevens of wachtwoord aan?",
                        Antwoord = "Meld aan en open Mijn account en daarna Mijn gegevens. Daar wijzig je je naam, geboortedatum, e-mailadres en telefoonnummer. Om je wachtwoord te wijzigen vul je eerst je huidige wachtwoord in.",
                        LinkTekst = "Naar mijn gegevens", LinkController = "MijnAccount", LinkActie = "Index" },
                    new() { Vraag = "Kan ik mijn account verwijderen?",
                        Antwoord = "Ja. Kies in het menu Mijn account voor Account verwijderen en bevestig met je wachtwoord. Je account wordt gedeactiveerd en je kunt niet meer aanmelden. Gegevens zoals je wedstrijdhistoriek blijven bewaard." }
                ]
            },
            new()
            {
                Id = "wedstrijden", Titel = "Wedstrijden en resultaten", Icoon = "wedstrijd",
                Omschrijving = "Van inschrijving tot resultaat: zo verloopt een wedstrijd bij PoolPulse.",
                Vragen =
                [
                    new() { Vraag = "Waar vind ik de wedstrijden van de club?",
                        Antwoord = "Klik in het menu op Wedstrijden. Je ziet per wedstrijd de datum, de locatie, de reeksen met hun startuur en de bevestigde deelnemers. Daarvoor heb je geen account nodig.",
                        LinkTekst = "Bekijk wedstrijden", LinkController = "Wedstrijden", LinkActie = "Index" },
                    new() { Vraag = "Hoe schrijf ik me in voor een wedstrijd?",
                        Antwoord = "De trainer schrijft de zwemmers uit de trainingsgroep in voor een reeks. Dat kan zolang de inschrijfdeadline niet voorbij is en er nog plaatsen vrij zijn. Na de inschrijving ontvang je een e-mail met de wedstrijd, de reeks en het startuur. Wil je graag aan een wedstrijd deelnemen, laat het dan weten aan je trainer." },
                    new() { Vraag = "Hoe kom ik in een trainingsgroep?",
                        Antwoord = "Een trainer voegt zwemmers toe aan de eigen trainingsgroep. Ben je nieuw of wil je van groep veranderen, neem dan contact op met je trainer of met de club." },
                    new() { Vraag = "Wat betekenen Ingeschreven, Bevestigd en Geannuleerd?",
                        Antwoord = "Ingeschreven betekent dat je trainer je heeft ingeschreven, maar dat je deelname nog niet definitief is. Bevestigd (bij ouders: Definitief) betekent dat de trainer je deelname definitief heeft gemaakt: je staat dan bij de wedstrijd op de website, en jij en je gekoppelde ouders krijgen een e-mail. Geannuleerd betekent dat de inschrijving is ingetrokken." },
                    new() { Vraag = "Kan ik een inschrijving annuleren?",
                        Antwoord = "Ja, zolang je inschrijving de status Ingeschreven heeft. Open als zwemmer je dashboard, kies Annuleren bij de reeks en geef een reden op. Jij, je gekoppelde ouders en je trainer krijgen hierover een e-mail. Is je deelname al bevestigd, dan kun je niet meer zelf annuleren. Neem dan contact op met je trainer.",
                        LinkTekst = "Naar mijn dashboard", LinkController = "Dashboard", LinkActie = "Index" },
                    new() { Vraag = "Waar vind ik mijn tijden en plaatsen?",
                        Antwoord = "Na de wedstrijd vult de trainer per zwemmer de behaalde tijd en plaats in. De resultaten verschijnen op de pagina van de wedstrijd, op het dashboard van de zwemmer en bij de gegevens van het kind voor gekoppelde ouders." }
                ]
            },
            new()
            {
                Id = "ouders", Titel = "Voor ouders", Icoon = "ouders",
                Omschrijving = "Volg de wedstrijden en resultaten van je kinderen vanuit één account.",
                Vragen =
                [
                    new() { Vraag = "Hoe voeg ik mijn kind toe?",
                        Antwoord = "Meld aan met je ouderaccount en kies op je dashboard Kind toevoegen. Vul de voornaam, naam, geboortedatum en het geslacht van je kind in. Je kind krijgt een uniek nummer, bijvoorbeeld ZC-0002. Je vindt dat nummer later terug bij Mijn kinderen." },
                    new() { Vraag = "Mijn kind is al lid. Hoe koppel ik het aan mijn account?",
                        Antwoord = "Kies op je dashboard Kind koppelen en vul de geboortedatum en het unieke nummer van je kind in. Een andere ouder die al gekoppeld is, vindt dat nummer bij Mijn kinderen. Ken je het nummer niet, neem dan contact op met de club." },
                    new() { Vraag = "Kunnen beide ouders hetzelfde kind volgen?",
                        Antwoord = "Ja. Elke ouder maakt een eigen ouderaccount en koppelt het kind met dezelfde geboortedatum en hetzelfde unieke nummer. Zo ontvangen beide ouders de e-mails over bevestigingen en annuleringen." },
                    new() { Vraag = "Wat zie ik als ouder?",
                        Antwoord = "Bij Mijn kinderen zie je per kind de wedstrijden waarvoor het is ingeschreven, de status van elke inschrijving en de behaalde tijden en plaatsen." },
                    new() { Vraag = "Kan ik een kind weer ontkoppelen?",
                        Antwoord = "Ja. Kies bij Mijn kinderen voor Ontkoppelen bij het kind. Het account van je kind blijft bestaan; je volgt het alleen niet meer vanuit jouw account." }
                ]
            },
            new()
            {
                Id = "carpoolen", Titel = "Samen op weg", Icoon = "carpool",
                Omschrijving = "Rij samen naar de wedstrijd en maak het elkaar makkelijker.",
                Vragen =
                [
                    new() { Vraag = "Hoe werkt carpoolen?",
                        Antwoord = "Aangemelde leden zien de carpools die clubleden aanbieden: wie rijdt, de vertrekplaats, het vertrekuur en het aantal vrije plaatsen. Je vindt ze via Bekijk carpools op de pagina van een wedstrijd of via je dashboard. Ouders en zwemmers kunnen een plaats aanvragen in de rit van een ander clublid of zelf een rit aanbieden.",
                        LinkTekst = "Bekijk de carpools", LinkController = "Carpools", LinkActie = "Index" },
                    new() { Vraag = "Hoe vraag ik een plaats aan in een carpool?",
                        Antwoord = "Kies bij de rit hoeveel plaatsen je nodig hebt en klik op Aanvragen. Je kunt nooit meer plaatsen vragen dan er vrij zijn. De chauffeur ontvangt een e-mail met je aanvraag. Je kunt per rit één aanvraag doen en geen plaats aanvragen in je eigen rit. Zolang de chauffeur niet heeft bevestigd, staat bij de rit Aanvraag in afwachting." },
                    new() { Vraag = "Wanneer is mijn plaats in de carpool zeker?",
                        Antwoord = "Pas wanneer de chauffeur je aanvraag bevestigt. Dan verandert de status bij de rit naar Bevestigd en ontvang je een e-mail met de chauffeur, de vertrekplaats en het vertrekuur. Plaatsen worden pas bij bevestiging gereserveerd: is de rit intussen vol, dan kan je aanvraag niet meer bevestigd worden." },
                    new() { Vraag = "Hoe bied ik zelf een rit aan?",
                        Antwoord = "Ouders en zwemmers kiezen bij de carpools voor Maak een carpool. Kies een wedstrijd die nog niet voorbij is, vul je vertrekplaats en vertrekmoment in en geef aan hoeveel plaatsen je vrij hebt. Het vertrek moet in de toekomst liggen en uiterlijk op de dag van de wedstrijd." },
                    new() { Vraag = "Hoe bevestig ik wie met mij meerijdt?",
                        Antwoord = "Bij je eigen rit klik je op Bekijk aanvragen. Je ziet wie wil meerijden, met hoeveel personen en sinds wanneer. Klik op Bevestigen om iemand mee te nemen: het aantal vrije plaatsen daalt meteen en de deelnemer krijgt een bevestigingsmail. Vraagt iemand meer plaatsen dan je nog vrij hebt, dan staat er Onvoldoende plaatsen. Aanvragen bevestigen kan tot het vertrek van de rit." }
                ]
            },
            new()
            {
                Id = "privacy", Titel = "Privacy en foto’s", Icoon = "privacy",
                Omschrijving = "Zo gaan we om met je gegevens en met beelden van onze leden.",
                Vragen =
                [
                    new() { Vraag = "Welke gegevens zijn publiek zichtbaar?",
                        Antwoord = "Op de publieke wedstrijdpagina staan enkel de voor- en familienaam van bevestigde deelnemers en hun resultaten. Je e-mailadres, telefoonnummer en geboortedatum worden niet publiek getoond." },
                    new() { Vraag = "Worden er foto’s van mijn kind gepubliceerd?",
                        Antwoord = "Foto’s van leden worden enkel gepubliceerd wanneer de betrokken personen daarvoor toestemming hebben gegeven. Op de fotopagina staan momenteel voorbeeldbeelden.",
                        LinkTekst = "Bekijk de foto’s", LinkController = "Fotos", LinkActie = "Index" },
                    new() { Vraag = "Bij wie kan ik terecht met andere vragen?",
                        Antwoord = "Neem contact op met de voorzitter van de club. Je vindt het e-mailadres op de contactpagina.",
                        LinkTekst = "Naar de contactpagina", LinkController = "Contact", LinkActie = "Index" }
                ]
            }
        ];

        public IActionResult Index() => View(Categorieen);
    }
}
