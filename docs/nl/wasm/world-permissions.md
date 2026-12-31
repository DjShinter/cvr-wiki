---
title: Wereldrechten
description: "Extra wereldscriptrechten vragen (werkelijke gebruikers-ID's, bestandsopslag, eigen bestanden), wat de speler ziet en hoe het antwoord wordt verwerkt."
tags: [wasm, permissions, world]
source: "WasmScripting.WorldPermissionsManager (Assembly-CSharp.dll)"
sourceHash: "6c3a99053c37"
---

Een wereldscript kan de speler om toestemming vragen voor een aantal extra mogelijkheden: toegang tot de werkelijke gebruikers-ID's van spelers, bestandsopslag met een opslagquotum en het lezen van bestanden die de speler in de opslagmap van de wereld heeft geplaatst. Het script doet de aanvraag via `WorldPermissions.Request`. De speler maakt een keuze op een pagina in het Quick Menu en het script ontvangt het antwoord via `OnWorldPermissionsChanged`. Alleen wereldscripts kunnen deze rechten aanvragen. Ook als de speler toestemming weigert, hoort de wereld te blijven werken.

## Mogelijkheden per recht [#what-each-permission-unlocks]

De rechten zijn velden van de klasse `WasmScripting.WorldPermissions`. De standaardwaarden gelden direct na het aanmaken van een `new WorldPermissions()`, voordat er velden zijn ingesteld.

| Veld | Type | Standaardwaarde | Met dit recht | Zonder dit recht |
| --- | --- | --- | --- | --- |
| `AccessUserIdentity` | `bool` | `false` | `Player.GetUserId()` geeft het werkelijke gebruikers-ID van elke speler terug. | `GetUserId()` geeft voor elke speler `00000000-0000-0000-0000-000000000000` terug. `GetUsername()` werkt in beide gevallen. |
| `FileStorageApiAllowed` | `bool` | `false` | De API voor [Bestandsopslag](file-storage.md). | Elke aanroep van `FileStorage` behalve `GetTotalCapacity()` leidt tot een uitzondering met een melding die begint met `File Storage API is currently not permitted.` |
| `FileStorageReadRawFiles` | `bool` | `false` | Leestoegang tot bestanden die de speler naar de opslagmap van de wereld heeft gekopieerd. In de huidige spelbuild kan `WriteFile` dankzij dit recht ook een nog niet bestaand bestand aanmaken. | Een poging om een bestand te lezen of te verwijderen waarvoor onder die naam geen opslagbestand bestaat, leidt tot `ArgumentNullException`. Dat geldt ook voor de eerste schrijfactie naar een nieuw bestand. |
| `FileStorageStorageLimit` | `long` | `4194304` (4 MB) | Het opslagquotum in bytes voor alle gegevens die de wereld schrijft. | Zolang de speler voor een wereld nog nooit een keuze heeft bevestigd, bedraagt het quotum 0. |
| `HttpApiAllowed` | `bool` | `false` | Voorlopig geen extra mogelijkheden. De huidige spelbuild biedt scripts geen HTTP-API. Het spel slaat alleen de keuze op. | |
| `HttpAllowedDomains` | `string[]` | `null` | Voorlopig geen extra mogelijkheden. De speler krijgt de domeinen te zien en het spel slaat ze samen met de keuze op. Elke vermelding moet met `https://` beginnen. | |

De keuze over de gebruikers-ID's geldt ook buiten het eigen script van de wereld. `Player.GetUserId()` volgt de keuze voor de huidige wereld, zodat een prop op dezelfde client eveneens de werkelijke ID's krijgt zodra de speler de wereld daarvoor toestemming heeft gegeven.

## Aanvraag van rechten [#asking]

```csharp
public static void Request(WorldPermissions permissions);
public static WorldPermissions CurrentPermissions { get; }
```

Vul een `WorldPermissions` in met de rechten die de wereld nodig heeft en geef dit object door aan `Request`. Velden die niet worden ingesteld, behouden hun standaardwaarde. Een aanvraag voor bestandsopslag omvat daardoor ook een opslagquotum van 4 MB.

```csharp
using UnityEngine;
using WasmScripting;

public partial class AskForIdentity : WasmBehaviour
{
    void Start()
    {
        WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true });
    }

    void OnWorldPermissionsChanged()
    {
        Debug.Log("[Ask] user IDs allowed: " + WorldPermissions.CurrentPermissions.AccessUserIdentity);
    }
}
```

`Request` keert direct terug. Het antwoord volgt later via `OnWorldPermissionsChanged` en blijft uit als de speler de aanvraag negeert. De volgende regels bepalen of de aanvraag aan de speler wordt getoond.

| Regel | Gevolg voor het script |
| --- | --- |
| Maximaal één aanvraag per keer dat de wereld wordt geladen | Zodra een aanvraag is getoond, is de limiet voor dat bezoek bereikt. Elke latere aanroep van `Request` tijdens hetzelfde bezoek doet niets, ook als daarbij andere rechten worden aangevraagd. Bij een nieuw bezoek wordt de wereld opnieuw geladen. |
| Geen aanvraag bij ongewijzigde rechten | Als de aanvraag exact overeenkomt met de opgeslagen keuzes voor deze wereld (alle vlaggen, het opslagquotum en de lijst met domeinen), verschijnt er niets. Bij elk verschil verschijnt de aanvraag, ook als er minder rechten worden gevraagd. |
| Keuzes per wereld | Het spel slaat het antwoord op voor deze wereld en leest het bij elk volgend bezoek weer in, ook nadat het spel opnieuw is gestart. |
| Aanvragen vanaf `Start` | Pas wanneer de wereld volledig geladen is, zet het spel de limiet voor aanvragen terug en leest het de opgeslagen keuzes in. Een aanvraag in `Awake` of tijdens de aanroep van `OnWorldPermissionsChanged` bij het laden van de wereld kan verloren gaan als de vorige wereld al een aanvraag heeft getoond. |
| Aanvraag van een quotum dat op de schuifregelaar voorkomt | De schuifregelaar in de aanvraag heeft vaste standen. Het antwoord van de speler bevat de stand die het dichtst bij het aangevraagde quotum ligt. Bij een afwijkende waarde komt de opgeslagen keuze nooit overeen met de aanvraag en krijgt de speler die bij elk bezoek opnieuw te zien. |
| Domeinen moeten met `https://` beginnen | Een lege vermelding of elk ander protocol zorgt ervoor dat `Request` een uitzondering geeft met de melding `only https protocol is allowed in http api`. Er verschijnt dan geen aanvraag. Na correctie van de lijst kan het script tijdens hetzelfde bezoek opnieuw een aanvraag doen. |

De standen voor het quotum zijn 1, 2, 3, 4, 6, 8, 12, 16, 24, 32, 48, 64, 96, 128, 192, 256, 384, 512 en 768 KB, dezelfde waarden in MB en verder 1, 2, 3, 4, 6, 8, 12 en 16 GB, waarbij 1 KB gelijk is aan 1024 bytes. Zowel de standaardwaarde van 4 MB als `64 * 1024` komt op de schuifregelaar voor.

Het spel slaat ook een gedeeltelijk verleende toestemming precies volgens de keuze van de speler op. Als de speler iets uitzet, wijkt het antwoord bij een volgend bezoek af van de aanvraag en verschijnt die opnieuw, eenmaal per bezoek. Meestal is dat wenselijk. Om slechts één keer toestemming te vragen, kan het script de aanvraag overslaan zodra de speler al eens antwoord heeft gegeven.

```csharp
using WasmScripting;

public partial class AskOnce : WasmBehaviour
{
    bool heardSavedChoices;

    void OnWorldPermissionsChanged()
    {
        heardSavedChoices = true;
    }

    void Start()
    {
        // Every saved answer has a quota of at least 1 KB (the slider's lowest step).
        // A world this player has never answered reports 0.
        bool answeredBefore = heardSavedChoices
            && WorldPermissions.CurrentPermissions.FileStorageStorageLimit > 0;
        if (answeredBefore) return;

        WorldPermissions.Request(new WorldPermissions
        {
            FileStorageApiAllowed = true,
            FileStorageReadRawFiles = true,
        });
    }
}
```

## Aanvraagweergave voor de speler [#what-the-player-sees]

Een aanvraag opent het Quick Menu met een dialoogvenster getiteld "World Requesting Permissions" en de tekst "This World is requesting certain permissions to function fully. Would you like to review and approve the requested permissions?" Het venster bevat twee knoppen, Review en Ignore.

Ignore sluit het menu. Het spel slaat niets op en het script ontvangt geen melding. Behandel het uitblijven van een antwoord daarom als een weigering voor dit bezoek. Review opent de pagina "Configure World Permissions", met het wereld-ID onder de titel en een uitleg dat de schakelaars vooraf zijn ingesteld op de aanbevolen instellingen van de wereld.

| Bedieningselement | Functie |
| --- | --- |
| User Identity | Stelt `AccessUserIdentity` in. Volgens de tooltip valt ook de gebruikersnaam hieronder, maar de toestemming bepaalt alleen de toegang tot het gebruikers-ID. |
| File Storage | Stelt `FileStorageApiAllowed` in. |
| Read User Files | Stelt `FileStorageReadRawFiles` in. Deze schakelaar is grijs zolang File Storage uitstaat. |
| Open Storage Folder | Opent de map `LocalStorage` van de wereld in Verkenner (onder Proton in de bestandsbrowser van Wine zelf). |
| File Storage Limit | Een schuifregelaar met de vaste quotumstanden en de waarde als tekst, bijvoorbeeld "4 MB". De schuifregelaar is grijs zolang File Storage uitstaat. |
| HTTPS Requests | Stelt `HttpApiAllowed` in. De aangevraagde domeinen staan eronder vermeld. |
| Apply | Slaat de keuzes voor deze wereld op en geeft ze door aan het script. |

De schakelaars staan aanvankelijk zoals in de aanvraag is opgegeven. De speler kan elke schakelaar omzetten en het quotum verhogen of verlagen voordat Apply wordt ingedrukt. De speler kan dus alle rechten verlenen, een deel ervan (bijvoorbeeld opslag zonder Read User Files of een kleiner quotum dan aangevraagd) of helemaal geen rechten. Het script moet in alle gevallen goed blijven werken.

## Ontvangst van het antwoord [#when-your-script-learns-the-answer]

Definieer een van de twee vormen van de gebeurtenis in een willekeurige `WasmBehaviour` in de wereld.

```csharp
void OnWorldPermissionsChanged();
void OnWorldPermissionsChanged(WorldPermissions granted);
```

De gebeurtenis vindt één keer plaats tijdens het laden van de wereld, met de keuzes die deze speler eerder voor de wereld heeft opgeslagen (alles uit en een quotum van 0 als de speler nog nooit heeft geantwoord). Daarna volgt de gebeurtenis telkens wanneer de speler voor deze wereld op Apply drukt, vanuit de aanvraag of later vanuit het menu. Elke scriptinstantie die de gebeurtenis definieert, ontvangt die ook als het bijbehorende object inactief is. Het spel werkt `WorldPermissions.CurrentPermissions` bij voordat de gebeurtenis plaatsvindt. De eventuele parameter bevat hetzelfde object. Tot de eerste aanroep bevat `CurrentPermissions` de standaardwaarden van de klasse uit de eerste tabel.

Tijdens de gebeurtenis gelden de nieuwe keuzes al voor `FileStorage`, zodat het script direct een opslagbestand kan laden. Voor `Player.GetUserId()` geldt een uitzondering: als de speler op Apply heeft gedrukt, volgt `GetUserId()` nog de vorige keuze totdat de gebeurtenis volledig is afgehandeld. Lees de gebruikers-ID's een frame later uit, bijvoorbeeld door een vlag te zetten waarop `Update` reageert.

Vang uitzonderingen binnen deze gebeurtenis af. Bij de meeste gebeurtenissen vangt het spel een uitzondering die het script zelf niet afhandelt op en schrijft die naar het logbestand. Bij deze gebeurtenis stopt de afhandeling bij het betreffende script en ontvangen de scripts die nog niet aan de beurt waren de gebeurtenis niet (`WorldPermissions.CurrentPermissions` bevat al de nieuwe keuze). In het logbestand verschijnt een `TrapException` zonder de oorspronkelijke uitzondering of de bijbehorende melding. De scripts blijven werken en ontvangen latere gebeurtenissen. Als dit gebeurt nadat de speler op Apply heeft gedrukt, blijft `Player.GetUserId()` echter de vorige keuze volgen totdat de wereld opnieuw wordt geladen.

## Latere wijziging of intrekking van rechten [#changing-or-revoking-a-choice-later]

Een speler kan de gemaakte keuzes op elk moment aanpassen. Open in het hoofdmenu de detailpagina van de wereld en druk op Permissions. Dezelfde pagina verschijnt met de opgeslagen keuzes. Zodra er iets verandert, wordt Apply beschikbaar. Als de speler zich in die wereld bevindt, ontvangt het script onmiddellijk `OnWorldPermissionsChanged`.

Dit geldt ook voor het intrekken van rechten. Als File Storage wordt uitgezet, leidt elke aanroep van `FileStorage` vanaf dat moment weer tot een uitzondering. Stop dus tijdens de afhandeling van de gebeurtenis met opslaan, voordat de eerstvolgende opslagpoging mislukt.

## Props en avatars [#props-and-avatars]

De API is ook aanwezig in props en avatars, maar biedt daar geen bruikbare mogelijkheden. `Request` compileert en keert terug zonder aanvraag of uitzondering. Een prop ontvangt nooit `OnWorldPermissionsChanged`, zodat `CurrentPermissions` de standaardwaarden van de klasse behoudt. Hetzelfde geldt voor de kopieën van een avatar op de clients van andere spelers. Op de client van de speler die de avatar draagt, geeft de huidige spelbuild de gebeurtenis `OnWorldPermissionsChanged` van de wereld wel door aan de avatar. Daar weerspiegelt `CurrentPermissions` dus de keuzes voor de wereld, maar de avatar kan zelf geen rechten aanvragen of gebruikmaken van `FileStorage`. Plaats bij code die meerdere contenttypen delen het gedeelte voor de rechten binnen `#if CVR_SCRIPTING_CONTEXT_WORLD`.

## Testprocedure [#testing]

Het spel bewaart het antwoord in `WasmPermissions.json` in de map van de wereld, naast de map `LocalStorage` voor bestandsopslag.

| Systeem | Map |
| --- | --- |
| Windows | `%LOCALAPPDATA%\ChilloutVR\WorldData\<world ID>\` |
| Linux met Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/Local/ChilloutVR/WorldData/<world ID>/` in de Steam-bibliotheek waarin het spel staat |

Het wereld-ID staat onder de titel op de pagina voor wereldrechten. Bij een sessie via Build & Test kent de CCK een afzonderlijk ID toe aan de testbuild. Dat verschilt van het ID van de gepubliceerde wereld, zodat testsessies hun eigen keuzes en bestanden behouden.

1. Start de wereld via Build & Test en beantwoord de aanvraag.
2. Verlaat de wereld, verwijder `WasmPermissions.json` (of de hele wereldmap om ook de opslagbestanden te wissen) en laad de wereld opnieuw. Het spel leest het bestand bij het laden van de wereld, dus het verwijderen ervan tijdens een bezoek heeft pas effect als de wereld opnieuw wordt geladen.
3. Herhaal de test met elk mogelijk antwoord: Apply met alles aan, Apply met File Storage aan en Read User Files uit, Apply met alles uit, een lager quotum dan aangevraagd en Ignore.
4. Wijzig bij een gepubliceerde wereld het antwoord via de detailpagina van de wereld tijdens een bezoek aan die wereld. Controleer of het script de wijziging overneemt.

Schrijf de gegevens uit de gebeurtenis naar het logbestand, bijvoorbeeld met `Debug.Log("[Save] storage=" + p.FileStorageApiAllowed + " raw=" + p.FileStorageReadRawFiles + " limit=" + p.FileStorageStorageLimit)`. Het spel schrijft zelf niets over de aanvraag naar het logbestand. [Compileerfouten en foutopsporing](errors-and-debugging.md#where-the-log-is) beschrijft waar het logbestand staat.

## Volledig voorbeeld [#complete-example]

Dit wereldscript bewaart het muziekvolume tussen bezoeken. Zonder toestemming voor opslag blijft het script werken, maar bij het volgende bezoek krijgt het volume weer de beginwaarde. Een tekstlabel legt de speler uit waarom. Met toestemming voor opslag maar zonder Read User Files kan het script in de huidige spelbuild wel een bestaand opslagbestand bijwerken, maar geen nieuw bestand aanmaken. Ook dat vermeldt het tekstlabel. Een volume dat de speler kiest voordat opslag wordt toegestaan, blijft behouden en wordt opgeslagen zodra er toestemming is. Als het schrijven mislukt (door een te klein quotum of doordat opslag zojuist is uitgezet), komt er een melding in het logbestand en blijft de schuifregelaar werken.

```csharp
using System;
using TMPro;
using UnityEngine;
using WasmScripting;

// World script. Remembers the music volume between visits when the player allows
// file storage, and keeps it for the current visit only when they don't.
public partial class MusicVolumeSave : WasmBehaviour
{
    public AudioSource music;
    public TMP_Text status;

    const string FileName = "settings.bin";
    const byte FormatVersion = 1;

    float volume = 0.5f;
    bool changedThisVisit; // the player moved the slider before storage was allowed
    bool storage;          // FileStorage calls are allowed
    bool canCreate;        // the save file may be created (see UsePermissions)
    bool hasFile;          // the save file exists
    bool loaded;

    void Start()
    {
        ApplyVolume();
        UsePermissions(WorldPermissions.CurrentPermissions);

        WorldPermissions.Request(new WorldPermissions
        {
            FileStorageApiAllowed = true,
            FileStorageReadRawFiles = true,
            FileStorageStorageLimit = 64 * 1024, // a step on the quota slider
        });
    }

    void OnWorldPermissionsChanged(WorldPermissions granted)
    {
        try
        {
            UsePermissions(granted);
        }
        catch (Exception e)
        {
            Debug.LogError("[MusicVolumeSave] " + e.GetBaseException().Message);
        }
    }

    // Wired to a UI Slider's On Value Changed (dynamic float).
    [ExternallyVisible]
    public void SetVolume(float value)
    {
        volume = Mathf.Clamp01(value);
        changedThisVisit = true;
        ApplyVolume();
        Save();
    }

    void UsePermissions(WorldPermissions p)
    {
        storage = p.FileStorageApiAllowed;
        // In the current game build, creating a file that does not exist yet
        // also needs FileStorageReadRawFiles. An existing file can be read and
        // overwritten with FileStorageApiAllowed alone.
        canCreate = storage && p.FileStorageReadRawFiles;

        if (storage && !loaded)
        {
            loaded = true;
            Load(apply: !changedThisVisit);
            if (changedThisVisit) Save(); // keep what the player chose this visit
        }
        ShowStatus();
    }

    void Load(bool apply)
    {
        try
        {
            hasFile = FileStorage.FileExists(FileName);
            if (!hasFile || !apply) return;
            CVRFile file = FileStorage.ReadFile(FileName);
            var reader = new BufferReader(file.Bytes);
            if (reader.Remaining < 5) return;
            reader.Read(out byte version);
            reader.Read(out float saved);
            if (version != FormatVersion || float.IsNaN(saved)) return;
            volume = Mathf.Clamp01(saved);
            ApplyVolume();
        }
        catch (Exception e)
        {
            Debug.LogWarning("[MusicVolumeSave] could not read the save: " + e.GetBaseException().Message);
        }
    }

    void Save()
    {
        if (!storage || (!canCreate && !hasFile)) return;
        try
        {
            using var writer = new BufferWriter(8);
            writer.Write(FormatVersion);
            writer.Write(volume);
            FileStorage.WriteFile(FileName, writer.Span);
            hasFile = true;
        }
        catch (Exception e)
        {
            // Quota reached, or storage was turned off a moment ago.
            Debug.LogWarning("[MusicVolumeSave] could not save: " + e.GetBaseException().Message);
        }
        ShowStatus();
    }

    void ApplyVolume()
    {
        if (music != null) music.volume = volume;
    }

    void ShowStatus()
    {
        if (status == null) return;
        if (!storage)
            status.text = "Your volume is kept for this visit only. Allow File Storage in this world's permissions to keep it.";
        else if (canCreate || hasFile)
            status.text = "Your volume is saved for your next visit.";
        else
            status.text = "Saving also needs Read User Files in this game build.";
    }
}
```

Koppel On Value Changed van een UI Slider aan `SetVolume` en wijs de muziekbron en een tekstlabel toe in de Inspector. Doorloop daarna de bovenstaande teststappen. De schuifregelaar moet bij elk antwoord blijven werken. Alleen bij volledige toestemming moet het volume bij een volgend bezoek weer worden ingesteld op de opgeslagen waarde.

## Verwante onderwerpen [#related]

[Bestandsopslag](file-storage.md) behandelt de API die met deze rechten beschikbaar komt, het opslagquotum en de bijzonderheden van de huidige spelbuild. [Rechten](permissions.md) beschrijft de controles die voor elk script gelden, ongeacht wat de speler toestaat. Voor [Netwerkcommunicatie](networking.md) is helemaal geen toestemming nodig.
