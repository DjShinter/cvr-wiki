---
title: "05: Kladblok met bestandsopslag"
description: Een kladblok voor werelden dat met FileStorage tekst op schijf bewaart, wereldrechten aanvraagt en tekstinvoer via UI-gebeurtenissen verwerkt.
tags: [wasm, examples, storage]
source: docs/examples/05_Notepad.cs
sourceHash: "0defd506ec88"
---

Dit kladblok voor werelden bewaart tekst tussen bezoeken op de computer van de speler. De speler typt in een `TMP_InputField` en kan met de knoppen Save, Load en Clear de tekst in een `FileStorage`-bestand opslaan, teruglezen en verwijderen. Bij de eerste keer laden vraagt het script de speler om toestemming voor bestandsopslag met een quotum van 64 KB. Ook als de speler weigert, blijft het kladblok werken en verschijnt er een statusmelding. Bestandsopslag is alleen beschikbaar in werelden.

## Scèneconfiguratie [#scene-setup]

1. Maak in de wereld een `Canvas` dat in het wereldcoördinatenstelsel wordt gerenderd.
2. Voeg voor tekstinvoer een onderliggend `TMP_InputField` toe. Meerdere tekstregels zijn optioneel.
3. Voeg een onderliggend `TextMeshProUGUI`-object toe voor statusmeldingen, en eventueel een tweede om de geladen tekst ook weer te geven.
4. Voeg drie onderliggende `Button`-objecten toe: `SaveBtn`, `LoadBtn` en `ClearBtn`.
5. Maak een GameObject met de component `Notepad`. Koppel `Input Field` aan het invoerveld, `Status Label` aan het statuslabel en `Display Label` aan het label voor de geladen tekst (of laat het veld leeg). De standaardwaarde voor `File Name` is `notepad.txt`.
6. Voeg in de lijst On Value Changed (String) van het invoerveld een item toe met `Notepad` als doel. Kies `OnTextChanged` bovenaan in de dynamische sectie, zodat de methode bij elke toetsaanslag de actuele tekst ontvangt.
7. Kies in de lijst On Click () van elke knop respectievelijk `OnSaveClicked`, `OnLoadClicked` of `OnClearClicked`.

## Code [#code]

Dit script is bedoeld voor een wereld.

```csharp
using System;
using System.Text;
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class Notepad : WasmBehaviour
{
    public TMP_InputField inputField;
    public TextMeshProUGUI displayLabel;
    public TextMeshProUGUI statusLabel;
    public string fileName = "notepad.txt";

    [WasmSerialized] private string pendingText = string.Empty;
    [WasmSerialized] private bool permissionsRequested;

    void Start()
    {
        if (!permissionsRequested)
        {
            WorldPermissions.Request(new WorldPermissions
            {
                FileStorageApiAllowed = true,
                // The current game build cannot create a file without this.
                FileStorageReadRawFiles = true,
                FileStorageStorageLimit = 64 * 1024,
            });
            permissionsRequested = true;
        }
        LoadFromDisk();
    }

    [ExternallyVisible]
    public void OnTextChanged(string text)
    {
        pendingText = text ?? string.Empty;
    }

    [ExternallyVisible]
    public void OnSaveClicked()
    {
        if (!WorldPermissions.CurrentPermissions.FileStorageApiAllowed)
        {
            SetStatus("FileStorage permission not granted.");
            return;
        }
        if (string.IsNullOrEmpty(fileName))
        {
            SetStatus("File name is empty.");
            return;
        }

        try
        {
            byte[] bytes = Encoding.UTF8.GetBytes(pendingText);
            FileStorage.WriteFile(fileName, bytes.AsSpan());
            SetStatus($"Saved {bytes.Length} bytes.");
        }
        catch (Exception ex)
        {
            SetStatus($"Save failed: {ex.Message}");
        }
    }

    [ExternallyVisible]
    public void OnLoadClicked()
    {
        LoadFromDisk();
    }

    [ExternallyVisible]
    public void OnClearClicked()
    {
        try
        {
            if (FileStorage.FileExists(fileName))
                FileStorage.DeleteFile(fileName);
            pendingText = string.Empty;
            if (inputField != null) inputField.SetTextWithoutNotify(string.Empty);
            if (displayLabel != null) displayLabel.text = string.Empty;
            SetStatus("Cleared.");
        }
        catch (Exception ex)
        {
            SetStatus($"Clear failed: {ex.Message}");
        }
    }

    public void OnWorldPermissionsChanged()
    {
        if (WorldPermissions.CurrentPermissions.FileStorageApiAllowed)
        {
            SetStatus("Permission granted.");
            LoadFromDisk();
        }
        else
        {
            SetStatus("Permission denied.");
        }
    }

    private void LoadFromDisk()
    {
        if (!WorldPermissions.CurrentPermissions.FileStorageApiAllowed)
        {
            SetStatus("Waiting for storage permission...");
            return;
        }
        if (string.IsNullOrEmpty(fileName))
        {
            SetStatus("File name is empty.");
            return;
        }

        try
        {
            if (!FileStorage.FileExists(fileName))
            {
                SetStatus("No saved note.");
                return;
            }

            CVRFile file = FileStorage.ReadFile(fileName);
            string text = (file != null && file.Length > 0)
                ? Encoding.UTF8.GetString(file.Bytes)
                : string.Empty;

            pendingText = text;
            if (inputField != null) inputField.SetTextWithoutNotify(text);
            if (displayLabel != null) displayLabel.text = text;
            SetStatus($"Loaded {text.Length} chars.");
        }
        catch (Exception ex)
        {
            SetStatus($"Load failed: {ex.Message}");
        }
    }

    private void SetStatus(string text)
    {
        if (statusLabel != null) statusLabel.text = text;
    }
}
```

Het script is ook te downloaden als [/assets/examples/05_Notepad.cs](/assets/examples/05_Notepad.cs).

Scripts kunnen `TMP_InputField` gebruiken, waaronder `text` en `SetTextWithoutNotify`. Bij het laden of wissen gebruikt het script `SetTextWithoutNotify`, zodat de wijziging van het veld niet via On Value Changed opnieuw `OnTextChanged` aanroept. Zoals bij elke schrijfbewerking werkt dit alleen bij een invoerveld dat deel uitmaakt van de eigen wereld.

## Zichtbare meldingen voor de speler [#what-the-player-sees]

`WorldPermissions.Request(...)` in `Start` opent het Quick Menu met een melding "World Requesting Permissions". Deze vraagt of de speler de rechten wil bekijken en heeft de knoppen Review en Ignore. Review opent de pagina Configure World Permissions, waarop de aangevraagde instellingen al zijn ingevuld, namelijk File Storage, Read User Files en een schuifregelaar voor het opslagquotum met "File Storage Limit: 64 KB". De speler kan al deze instellingen aanpassen en drukt op Apply.

Het spel toont de melding hoogstens één keer per keer dat de wereld wordt geladen, en alleen wanneer de aanvraag afwijkt van de keuzes die de speler eerder voor deze wereld heeft opgeslagen. Daarbij telt elk veld mee, ook het opslagquotum. Als de speler de schuifregelaar op een andere waarde heeft gezet, wijkt de volgende aanvraag bij een nieuw bezoek af en verschijnt de melding opnieuw.

## Aanvraag en verwerking van wereldrechten [#permission-flow]

1. Bij het laden van de wereld leest het spel de keuzes die de speler voor deze wereld heeft opgeslagen en wordt `OnWorldPermissionsChanged` met die keuzes uitgevoerd. Het spel vindt de methode op naam, zodat geen attribuut nodig is. Bij een eerste bezoek is nog geen toestemming verleend.
2. `Start` verstuurt de aanvraag. Deze omvat `FileStorageReadRawFiles`, omdat bij het voor het eerst opslaan van een nieuw bestand zonder dat recht in de huidige build een uitzondering optreedt (zie [Bestandsopslag](../file-storage.md#differences-in-the-current-game-build)). De `try`/`catch` rond de opslagbewerking toont die fout in de statusregel.
3. Zodra de speler op Apply drukt, slaat het spel de gemaakte keuzes op en wordt `OnWorldPermissionsChanged` opnieuw uitgevoerd. Het script leest `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` opnieuw uit en laadt de notitie.
4. Bij latere bezoeken komen de opgeslagen keuzes op dezelfde manier binnen, zodat de notitie zonder melding wordt geladen. `permissionsRequested` voorkomt alleen dat het script de aanvraag binnen dezelfde sessie herhaalt.

De speler kan de pagina met wereldrechten later opnieuw openen vanuit het spelmenu. Als de speler een wijziging toepast, ontvangt het script opnieuw `OnWorldPermissionsChanged`. [Wereldrechten](../world-permissions.md) beschrijft de melding in detail.

## Geweigerde toestemming [#when-permission-is-denied]

Zolang File Storage uitstaat, leidt elke aanroep van `FileStorage` behalve `GetTotalCapacity()` tot een uitzondering. De foutmelding is `File Storage API is currently not permitted.` met op de tweede regel `You must request permissions from the user and the user must accept.` Daarom controleren Save en Load eerst `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` en worden in elke afhandelingsfunctie de bestandsaanroepen met `try`/`catch` opgevangen (Clear gebruikt alleen de catch). Als de speler het recht weigert of later uitschakelt, blijft de UI werken en geven Save, Load en Clear in de statusregel aan wat er is misgegaan.

Andere mogelijke fouten hebben te maken met het opslagquotum (een schrijfbewerking die de limiet zou overschrijden geeft `The directory size limit was reach...`), de limiet van 1000 bestanden en de bestandsnamen. Het spel verwijdert tekens die niet in bestandsnamen zijn toegestaan, kort namen in tot ongeveer 100 tekens en weigert namen die eindigen op `.wasmdata`. In de huidige build geeft `ReadFile` een uitzondering als het bestand niet bestaat, dus controleert het script eerst `FileExists`.

## Opslaglocatie van de notitie [#where-the-note-is-saved]

Het spel bewaart de gegevens van elke wereld onder `%LOCALAPPDATA%\ChilloutVR\WorldData\`, in een map met het ID van de wereld als naam. Bestanden die het script schrijft, worden versleuteld opgeslagen in de map `LocalStorage`. Naast die map staat `WasmPermissions.json` met de keuzes van de speler voor wereldrechten. De knop Open Storage Folder op de pagina met wereldrechten opent de map `LocalStorage`.

Build & Test geeft de wereld een eigen ID, los van het ID van de geüploade wereld. Daardoor heeft een Build & Test-sessie een eigen map, een eigen opgeslagen notitie en eigen opgeslagen keuzes, en verschijnt de melding opnieuw in de geüploade wereld. De pagina met wereldrechten (druk bij de melding op Review) toont het wereld-ID onder de titel en de knop Open Storage Folder opent de map `LocalStorage` van die wereld.

Verwijder tijdens het testen `WasmPermissions.json` om de melding opnieuw te laten verschijnen, of verwijder de hele map om ook de opgeslagen notitie te wissen.

## Ondersteunde contenttypen [#where-it-works]

`FileStorage`, `WorldPermissions` en `OnWorldPermissionsChanged` zijn bedoeld voor werelden. In een prop compileren de aanroepen wel, maar ze hebben geen effect. `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` blijft `false`, zodat het script voortdurend "Waiting for storage permission..." toont. Op een avatar leidt in de huidige build zelfs het schrijven naar het statuslabel tot een uitzondering, zodat er helemaal niets verschijnt. De lokale kopie van de avatar bij de speler die deze draagt ontvangt wel `OnWorldPermissionsChanged` van de wereld, maar de aanroepen van `FileStorage` hebben ook daar geen effect ([Wereldrechten](../world-permissions.md#props-and-avatars)). De tekstverwerking en `Encoding.UTF8` werken overal.

`FileStorage` werkt per speler en per wereld. Elke speler heeft een eigen `notepad.txt` op de eigen computer en niemand anders kan het lezen.

## Testprocedure [#test-it]

1. Gebruik Build & Test in de builder van de CCK. Bij het laden van de wereld verschijnt de melding. Druk op Review, controleer of File Storage en Read User Files aanstaan en druk op Apply. De statusregel toont "No saved note." (het script stelt eerst "Permission granted." in, maar het laden vervangt die melding in hetzelfde frame).
2. Typ iets en druk op Save. De statusregel toont hoeveel bytes zijn opgeslagen.
3. Sluit opnieuw aan bij de wereld en druk op Load (of wacht gewoon, omdat het script bij het starten laadt). De ingevoerde tekst verschijnt opnieuw.
4. Verwijder `WasmPermissions.json` zoals hierboven beschreven, sluit opnieuw aan en druk ditmaal op Ignore. Save, Load en Clear melden nu dat het recht ontbreekt, zodat duidelijk is waarom de bewerking mislukt.

## Mogelijke uitbreidingen [#extending-it]

| Uitbreiding | Aanpak |
| --- | --- |
| Meerdere notities | Voeg een `public` methode met `[ExternallyVisible]` toe, `void SetFileName(string)`, en laat een `TMP_Dropdown` de methode aanroepen. |
| Automatische opslag | Markeer in `OnTextChanged` dat de tekst is gewijzigd en sla die vanuit `Update` op zodra de speler een seconde niet meer heeft getypt. |
| Weergave van het opslagquotum | Lees om de paar seconden `FileStorage.GetTotalSize()` en `FileStorage.GetTotalCapacity()` uit en geef beide weer als `"Used: 12.3 KB of 64.0 KB"`. |
| Binaire indelingen | Stel de gegevens voor het opslagbestand samen met `WasmScripting.BufferWriter` en geef `writer.Span` door aan `FileStorage.WriteFile`. Gebruik daarna `new BufferReader(file.Bytes)` om de gegevens terug te lezen, zoals in het [idle-spel](world/idle.md). |

[Omleiding van UnityEvent-aanroepen](../unity-events-rewiring.md) beschrijft hoe de tekst uit het invoerveld `OnTextChanged` bereikt.
