// ========================================
// BESTELLING PAGINA - JavaScript
// ========================================

$(document).ready(function () {
    // +/- Buttons voor aantal selecteren
    $('.btn-plus').click(function () {
        const productId = $(this).data('product-id');
        const display = $(`.aantal-display[data-product-id="${productId}"]`);
        let aantal = parseInt(display.text());
        if (aantal < 10) {
            display.text(aantal + 1);
        }
    });

    $('.btn-minus').click(function () {
        const productId = $(this).data('product-id');
        const display = $(`.aantal-display[data-product-id="${productId}"]`);
        let aantal = parseInt(display.text());
        if (aantal > 1) {
            display.text(aantal - 1);
        }
    });

    // Voeg toe aan winkelmandje
    $('.bestel-btn').click(function () {
        const productId = $(this).data('product-id');
        const productNaam = $(this).data('product-naam');
        const aantal = parseInt($(`.aantal-display[data-product-id="${productId}"]`).text());

        $.ajax({
            url: '/Bestelling/VoegToe',
            type: 'POST',
            data: {
                productId: productId,
                aantal: aantal
            },
            success: function (response) {
                if (response.success) {
                    $('#toastMessage').text(`${aantal}x ${productNaam} toegevoegd aan winkelmandje!`);
                    const toast = new bootstrap.Toast($('#successToast')[0]);
                    toast.show();

                    $(`.aantal-display[data-product-id="${productId}"]`).text(1);
                    laadWinkelmandje();
                } else {
                    alert('Error: ' + response.message);
                }
            },
            error: function () {
                alert('Er ging iets mis. Probeer opnieuw.');
            }
        });
    });

    // ========================================
    // WINKELMANDJE FUNCTIES
    // ========================================

    function laadWinkelmandje() {
        $.ajax({
            url: '/Bestelling/GetWinkelmandje',
            type: 'GET',
            success: function (response) {
                if (response.success && response.winkelmandje.length > 0) {
                    renderWinkelmandje(response.winkelmandje);
                    $('#winkelmandje-badge').text(response.winkelmandje.length).show();
                } else {
                    $('#winkelmandjeInhoud').html('<div class="text-center text-muted"><p>Je winkelmandje is leeg.</p></div>');
                    $('#winkelmandje-badge').hide();
                }
            },
            error: function () {
                $('#winkelmandjeInhoud').html('<div class="alert alert-danger">Kan winkelmandje niet laden.</div>');
            }
        });
    }

    function renderWinkelmandje(items) {
        let html = '<div class="table-responsive"><table class="table table-hover">';
        html += '<thead class="table-light">';
        html += '<tr><th>Product</th><th class="text-center">Aantal</th><th class="text-end">Prijs</th><th class="text-end">Totaal</th><th></th></tr>';
        html += '</thead><tbody>';

        let totaalBedrag = 0;

        items.forEach(function (item) {
            html += '<tr>';
            html += `<td><strong>${item.productNaam}</strong></td>`;
            html += '<td class="text-center">';
            html += `<div class="d-flex justify-content-center align-items-center gap-2">`;
            html += `<button class="btn btn-sm btn-outline-secondary winkelmandje-minus" data-product-id="${item.productId}">−</button>`;
            html += `<span class="badge bg-secondary">${item.aantal}x</span>`;
            html += `<button class="btn btn-sm btn-outline-secondary winkelmandje-plus" data-product-id="${item.productId}">+</button>`;
            html += '</div>';
            html += '</td>';
            html += `<td class="text-end">€${item.prijs.toFixed(2)}</td>`;
            html += `<td class="text-end"><strong>€${item.totaal.toFixed(2)}</strong></td>`;
            html += `<td class="text-center"><button class="btn btn-sm btn-danger winkelmandje-verwijder" data-product-id="${item.productId}" title="Verwijderen">×</button></td>`;
            html += '</tr>';

            totaalBedrag += item.totaal;
        });

        html += '</tbody>';
        html += '<tfoot class="table-light"><tr>';
        html += '<td colspan="3" class="text-end"><strong>Totaal:</strong></td>';
        html += `<td class="text-end"><strong class="text-primary fs-5">€${totaalBedrag.toFixed(2)}</strong></td>`;
        html += '<td></td>';
        html += '</tr></tfoot>';
        html += '</table></div>';

        // ✅ OPMERKING VELD ONDER DE TABEL
        html += '<div class="mt-3">';
        html += '<label for="bestelling-opmerking" class="form-label fw-bold">💬 Opmerking voor je bestelling:</label>';
        html += '<textarea class="form-control" id="bestelling-opmerking" rows="3" placeholder="Bijv. geen ui, extra saus, allergieën, etc."></textarea>';
        html += '<small class="text-muted">Deze opmerking geldt voor alle items in je winkelmandje.</small>';
        html += '</div>';

        html += '<div class="text-center mt-4">';
        html += '<button class="btn btn-success btn-lg px-5" id="bevestig-bestelling-btn">✓ BEVESTIG BESTELLING</button>';
        html += '</div>';

        $('#winkelmandjeInhoud').html(html);

        // Event handlers
        $('.winkelmandje-plus').click(function () {
            const productId = $(this).data('product-id');
            updateWinkelmandje(productId, 1);
        });

        $('.winkelmandje-minus').click(function () {
            const productId = $(this).data('product-id');
            updateWinkelmandje(productId, -1);
        });

        $('.winkelmandje-verwijder').click(function () {
            const productId = $(this).data('product-id');
            verwijderUitWinkelmandje(productId);
        });

        $('#bevestig-bestelling-btn').click(function () {
            bevestigBestelling();
        });
    }

    // ✅ Functie om opmerking dialog te tonen
    function toonOpmerkingDialog(productId, productNaam) {
        const opmerking = prompt(`Voeg een opmerking toe voor "${productNaam}":\n\n(Bijv. geen ui, extra saus, etc.)`);

        if (opmerking !== null) { // Gebruiker heeft niet op annuleren geklikt
            $.ajax({
                url: '/Bestelling/UpdateOpmerkingWinkelmandje',
                type: 'POST',
                data: { productId: productId, opmerking: opmerking },
                success: function (response) {
                    if (response.success) {
                        laadWinkelmandje();
                        if (opmerking.trim()) {
                            $('#toastMessage').text('Opmerking toegevoegd!');
                            const toast = new bootstrap.Toast($('#successToast')[0]);
                            toast.show();
                        }
                    }
                }
            });
        }
    }

    function updateWinkelmandje(productId, verandering) {
        $.ajax({
            url: '/Bestelling/GetWinkelmandje',
            type: 'GET',
            success: function (response) {
                if (response.success) {
                    const item = response.winkelmandje.find(w => w.productId === productId);
                    if (item) {
                        const nieuwAantal = item.aantal + verandering;
                        $.ajax({
                            url: '/Bestelling/UpdateWinkelmandje',
                            type: 'POST',
                            data: { productId: productId, aantal: nieuwAantal },
                            success: function (response) {
                                if (response.success) {
                                    laadWinkelmandje();
                                }
                            }
                        });
                    }
                }
            }
        });
    }

    function verwijderUitWinkelmandje(productId) {
        if (!confirm('Weet je zeker dat je dit item wilt verwijderen?')) return;

        $.ajax({
            url: '/Bestelling/VerwijderUitWinkelmandje',
            type: 'POST',
            data: { productId: productId },
            success: function (response) {
                if (response.success) {
                    laadWinkelmandje();
                    $('#toastMessage').text('Item verwijderd uit winkelmandje');
                    const toast = new bootstrap.Toast($('#successToast')[0]);
                    toast.show();
                }
            }
        });
    }

    function bevestigBestelling() {
        const opmerking = $('#bestelling-opmerking').val().trim();

        if (!confirm('Weet je zeker dat je deze bestelling wilt plaatsen?')) return;

        $.ajax({
            url: '/Bestelling/BevestigBestelling',
            type: 'POST',
            data: { opmerking: opmerking }, // ✅ Stuur opmerking mee
            success: function (response) {
                if (response.success) {
                    $('#toastMessage').text('Bestelling geplaatst! 🎉');
                    const toast = new bootstrap.Toast($('#successToast')[0]);
                    toast.show();

                    laadWinkelmandje();
                    laadAlleBestellingen();

                    setTimeout(function () {
                        $('#overzicht-tab').tab('show');
                    }, 1500);
                } else {
                    alert('Error: ' + response.message);
                }
            },
            error: function () {
                alert('Er ging iets mis bij het bevestigen.');
            }
        });
    }

    // ========================================
    // OVERZICHT TAB FUNCTIES
    // ========================================

    function laadAlleBestellingen() {
        $.ajax({
            url: '/Bestelling/GetAlleBestellingen',
            type: 'GET',
            success: function (response) {
                if (response.success) {
                    // ✅ Check of reservatie al betaald is
                    if (response.isBetaald) {
                        $('#overzichtInhoud').html(`
                            <div class="alert alert-success text-center">
                                <h3>✅ Betaling voltooid!</h3>
                                <p class="mb-0">Je bestelling is betaald en wordt nu verwerkt.</p>
                                <p class="text-muted mt-2">Je ontvangt een bevestigingsmail met alle details.</p>
                            </div>
                        `);
                        return;
                    }

                    // Normale flow
                    if (response.bestellingen.length > 0) {
                        renderAlleBestellingen(response.bestellingen);
                    } else {
                        $('#overzichtInhoud').html('<div class="text-center text-muted"><p>Je hebt nog geen bestellingen geplaatst.</p></div>');
                    }
                } else {
                    $('#overzichtInhoud').html('<div class="alert alert-danger">Kan bestellingen niet laden.</div>');
                }
            },
            error: function () {
                $('#overzichtInhoud').html('<div class="alert alert-danger">Kan bestellingen niet laden.</div>');
            }
        });
    }

    function renderAlleBestellingen(groepen) {
        let html = '';
        let totaalAlleBestellingen = 0;

        groepen.forEach(function (groep) {
            const tijdstipFormatted = new Date(groep.tijdstip).toLocaleString('nl-NL', {
                day: '2-digit',
                month: '2-digit',
                year: 'numeric',
                hour: '2-digit',
                minute: '2-digit'
            });

            let statusBadgeClass = 'bg-secondary';
            if (groep.statusNaam === 'Besteld') statusBadgeClass = 'bg-warning text-dark';
            else if (groep.statusNaam === 'Bevestigd') statusBadgeClass = 'bg-info';
            else if (groep.statusNaam === 'Klaar') statusBadgeClass = 'bg-success';

            // ✅ Haal opmerking uit eerste item (alle items van dezelfde bestelling hebben dezelfde opmerking)
            let bestellingOpmerking = null;
            if (groep.items && groep.items.length > 0 && groep.items[0].opmerking) {
                bestellingOpmerking = groep.items[0].opmerking;
            }

            html += '<div class="card mb-3 shadow-sm">';
            html += '<div class="card-header d-flex justify-content-between align-items-center">';
            html += `<span><strong>🕒 ${tijdstipFormatted}</strong></span>`;
            html += `<span class="badge ${statusBadgeClass}">${groep.statusNaam}</span>`;
            html += '</div>';
            html += '<div class="card-body p-0">';
            // ✅ TOEGEVOEGD: table-responsive wrapper voor scrollbare tabel op mobiel
            html += '<div class="table-responsive">';
            html += '<table class="table table-sm mb-0">';
            html += '<thead class="table-light">';
            html += '<tr><th>Product</th><th class="text-center">Aantal</th><th class="text-end">Prijs</th><th class="text-end">Totaal</th>';

            if (groep.kanAanpassen) {
                html += '<th class="text-center">Acties</th>';
            }

            html += '</tr></thead><tbody>';

            groep.items.forEach(function (item) {
                html += '<tr>';
                html += `<td>${item.productNaam}</td>`;

                if (groep.kanAanpassen) {
                    html += '<td class="text-center">';
                    html += `<div class="d-flex justify-content-center align-items-center gap-2">`;
                    html += `<button class="btn btn-sm btn-outline-secondary overzicht-minus" data-bestelling-id="${item.id}">−</button>`;
                    html += `<span class="badge bg-secondary">${item.aantal}x</span>`;
                    html += `<button class="btn btn-sm btn-outline-secondary overzicht-plus" data-bestelling-id="${item.id}">+</button>`;
                    html += '</div></td>';
                } else {
                    html += `<td class="text-center"><span class="badge bg-secondary">${item.aantal}x</span></td>`;
                }

                html += `<td class="text-end">€${item.prijs.toFixed(2)}</td>`;
                html += `<td class="text-end"><strong>€${item.totaal.toFixed(2)}</strong></td>`;

                if (groep.kanAanpassen) {
                    html += `<td class="text-center"><button class="btn btn-sm btn-danger overzicht-verwijder" data-bestelling-id="${item.id}" title="Verwijderen">×</button></td>`;
                }

                html += '</tr>';
            });

            html += '</tbody>';
            html += '<tfoot class="table-light">';

            // ✅ Subtotaal rij
            html += '<tr>';
            html += `<td colspan="3" class="text-end"><strong>Subtotaal:</strong></td>`;
            html += `<td class="text-end"><strong class="text-primary">€${groep.totaal.toFixed(2)}</strong></td>`;
            if (groep.kanAanpassen) html += '<td></td>';
            html += '</tr>';

            // ✅ Opmerking rij (alleen tonen als er een opmerking is)
            if (bestellingOpmerking && bestellingOpmerking.trim()) {
                html += '<tr>';
                html += `<td colspan="${groep.kanAanpassen ? 5 : 4}" class="fst-italic text-muted">`;
                html += `<strong>💬 Opmerking:</strong> ${bestellingOpmerking}`;
                html += '</td>';
                html += '</tr>';
            }

            html += '</tfoot>';
            html += '</table>';
            // ✅ TOEGEVOEGD: sluit table-responsive wrapper
            html += '</div>';
            html += '</div></div>';

            totaalAlleBestellingen += groep.totaal;
        });

        // ✅ Totaal van alle bestellingen
        html += '<div class="card shadow-sm mt-4 border-primary">';
        html += '<div class="card-body bg-light">';
        html += '<div class="d-flex justify-content-between align-items-center">';
        html += '<h4 class="mb-0">💰 Totaal van alle bestellingen:</h4>';
        html += `<h3 class="mb-0 text-primary"><strong>€${totaalAlleBestellingen.toFixed(2)}</strong></h3>`;
        html += '</div>';
        html += '</div></div>';

        // ✅ BETAALKNOP (alleen tonen als er bestellingen zijn)
        if (totaalAlleBestellingen > 0) {
            html += '<div class="text-center mt-4">';
            html += `<button class="btn btn-primary btn-lg px-5" id="betaal-btn" data-totaal="${totaalAlleBestellingen.toFixed(2)}">`;
            html += '💳 BETAAL NU';
            html += '</button>';
            html += '<p class="text-muted mt-2 small">Je ontvangt een bevestigingsmail na betaling</p>';
            html += '</div>';
        }

        $('#overzichtInhoud').html(html);

        // Event handlers voor +/- in overzicht
        $('.overzicht-plus').click(function () {
            const bestellingId = $(this).data('bestelling-id');
            updateBestaandeBestelling(bestellingId, 1);
        });

        $('.overzicht-minus').click(function () {
            const bestellingId = $(this).data('bestelling-id');
            updateBestaandeBestelling(bestellingId, -1);
        });

        $('.overzicht-verwijder').click(function () {
            const bestellingId = $(this).data('bestelling-id');
            verwijderBestaandeBestelling(bestellingId);
        });

        // ✅ Event handler voor betaalknop
        $('#betaal-btn').click(function () {
            const totaal = $(this).data('totaal');
            betalingVerwerken(totaal);
        });
    }

    function updateBestaandeBestelling(bestellingId, verandering) {
        const badge = $(`.overzicht-plus[data-bestelling-id="${bestellingId}"]`
        ).closest('.d-flex')
            .find('.badge');

        const huidigAantal = parseInt(badge.text().replace('x', ''));
        const nieuwAantal = huidigAantal + verandering;

        $.ajax({
            url: '/Bestelling/UpdateBestelling',
            type: 'POST',
            data: { bestellingId: bestellingId, aantal: nieuwAantal },
            success: function (response) {
                if (response.success) {
                    laadAlleBestellingen();
                } else {
                    alert(response.message);
                }
            }
        });
    }

    function verwijderBestaandeBestelling(bestellingId) {
        if (!confirm('Weet je zeker dat je deze bestelling wilt verwijderen?')) return;

        $.ajax({
            url: '/Bestelling/VerwijderBestelling',
            type: 'POST',
            data: { bestellingId: bestellingId },
            success: function (response) {
                if (response.success) {
                    laadAlleBestellingen();
                    $('#toastMessage').text('Bestelling verwijderd');
                    const toast = new bootstrap.Toast($('#successToast')[0]);
                    toast.show();
                } else {
                    alert(response.message);
                }
            }
        });
    }

    // ========================================
    // INITIALISATIE
    // ========================================

    laadWinkelmandje();
    laadAlleBestellingen();

    $('#winkelmandje-tab').on('shown.bs.tab', function () {
        laadWinkelmandje();
    });

    $('#overzicht-tab').on('shown.bs.tab', function () {
        laadAlleBestellingen();
    });
});

// ✅ Betaling verwerken (placeholder voor later)
function betalingVerwerken(totaalBedrag) {
    if (!confirm(`Wil je €${totaalBedrag} betalen?\n\nNa betaling kun je je bestellingen niet meer aanpassen.`)) return;

    $.ajax({
        url: '/Bestelling/VerwerkBetaling',
        type: 'POST',
        success: function (response) {
            if (response.success) {
                // ✅ Toon succesbericht
                $('#toastMessage').text('Betaling geslaagd! 🎉 Je wordt doorgestuurd...');
                const toast = new bootstrap.Toast($('#successToast')[0]);
                toast.show();

                // ✅ Redirect naar home na 2 seconden
                setTimeout(function () {
                    window.location.href = '/Home/HomePage';
                }, 2000);
            } else {
                alert('Error: ' + response.message);
            }
        },
        error: function () {
            alert('Er ging iets mis bij de betaling.');
        }
    });
}