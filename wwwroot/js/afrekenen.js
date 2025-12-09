document.addEventListener('DOMContentLoaded', function () {
    // Betaalknoppen
    const betaalKnoppen = document.querySelectorAll('.betaal-btn');
    betaalKnoppen.forEach(knop => {
        knop.addEventListener('click', function () {
            const reservatieId = this.dataset.reservatieId;
            const methode = this.dataset.methode;

            if (!reservatieId || !methode) {
                alert('Ongeldige betaalgegevens');
                return;
            }

            // Bevestiging
            const methodeNaam = methode === 'cash' ? 'contant' : 'met kaart';
            if (!confirm(`Weet je zeker dat je deze rekening wilt afrekenen ${methodeNaam}?`)) {
                return;
            }

            // Disable knop tijdens verwerking
            knop.disabled = true;
            const origineleText = knop.innerHTML;
            knop.innerHTML = '<i class="fas fa-spinner fa-spin me-2"></i>Verwerken...';

            // AJAX request
            fetch('/Afreken/VerwerkBetaling', {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/x-www-form-urlencoded',
                },
                body: `reservatieId=${reservatieId}&betaalMethode=${methode}`
            })
                .then(response => {
                    if (!response.ok) {
                        throw new Error(`HTTP error! status: ${response.status}`);
                    }
                    return response.json();
                })
                .then(data => {
                    if (data.success) {
                        alert(data.message);
                        // Redirect naar tafeloverzicht
                        window.location.href = '/Afreken/TafelOverzicht';
                    } else {
                        alert(data.message || 'Er ging iets mis bij het verwerken van de betaling.');
                        knop.disabled = false;
                        knop.innerHTML = origineleText;
                    }
                })
                .catch(error => {
                    console.error('Error:', error);
                    alert('Er ging iets mis bij het verwerken van de betaling.');
                    knop.disabled = false;
                    knop.innerHTML = origineleText;
                });
        });
    });

    // Annuleer knoppen
    const annuleerKnoppen = document.querySelectorAll('.annuleer-btn');
    annuleerKnoppen.forEach(knop => {
        knop.addEventListener('click', function () {
            const bestellingId = this.dataset.bestellingId;

            if (!confirm('Weet je zeker dat je dit item wilt annuleren?')) {
                return;
            }

            fetch('/Afreken/AnnuleerItem', {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/x-www-form-urlencoded',
                },
                body: `bestellingId=${bestellingId}`
            })
                .then(response => response.json())
                .then(data => {
                    if (data.success) {
                        // Verwijder rij uit tabel
                        const row = this.closest('tr');
                        const subtotaal = parseFloat(row.querySelector('.item-subtotaal').textContent.replace('€', '').replace(',', '.'));
                        row.remove();

                        // Update totaal
                        updateTotaal(-subtotaal);

                        alert(data.message);
                    } else {
                        alert(data.message);
                    }
                })
                .catch(error => {
                    console.error('Error:', error);
                    alert('Er ging iets mis bij het annuleren.');
                });
        });
    });

    function updateTotaal(verschil) {
        const totaalElement = document.getElementById('totaal-bedrag');
        if (totaalElement) {
            const huidigTotaal = parseFloat(totaalElement.textContent.replace('€', '').replace(',', '.'));
            const nieuwTotaal = huidigTotaal + verschil;
            totaalElement.innerHTML = `<strong>€${nieuwTotaal.toFixed(2)}</strong>`;
        }
    }
});