---
title: Tilgang for skript
description: "Hva WASM-skript i ChilloutVR kan lese og endre i verdener, propper og avatarer, kallet forbeholdt eieren og unntaket ved avvist kall."
tags: [wasm, permissions, security]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "e08ab2fd2623"
---

Et skript kan lese de fleste objekter det får en referanse til, men kan bare endre objekter i sitt eget innhold. Ett kall, `Prop.Destroy()`, er dessuten forbeholdt klienten som eier innholdet. Her beskrives hva som regnes som skriptets eget innhold i verdener, propper og avatarer, hva som skjer når et kall avvises, og hvordan du skriver kode innenfor disse reglene.

Disse reglene er uavhengige av [verdenstillatelsene](world-permissions.md), der spilleren blir bedt om å godkjenne at en verden kan bruke fillagring, spillerens bruker-ID eller nettforespørsler.

## Oversikt over reglene [#the-rules-at-a-glance]

| | Verdensskript | Propskript | Avatarskript (gjeldende spillbuild) |
| --- | --- | --- | --- |
| Tilgjengelig API | Alt | Ingen objektoppretting, globale innstillinger, inndata eller verdenstjenester (se [Kall forbeholdt verdensskript](architecture.md#what-only-world-scripts-can-call)) | Samme som for en prop |
| Objekter skriptet kan endre | Alle objekter i verdensscenen | Proppens egne objekter | Ingen |
| Objekter skriptet kan lese | Alt det har tilgang til, unntatt prefab-ressurser | Det samme | Bare gjennom CVR-lesemetoder uten tilgangskontroll |
| `Prop.Destroy()`, det eneste kallet forbeholdt eieren | Tillatt på alle klienter | Bare på klienten til spilleren som satte ut proppen | Aldri |
| `WasmUtils.GetOwnerContext()` | `Any` | `Self` hos spilleren som satte ut proppen, `Other` på andre klienter | `None` |

## Skriptets eget innhold [#what-counts-as-your-own-content]

For et verdensskript regnes alle objekter i verdensscenen som eget innhold. Spillere, avatarene deres, propper, portaler og objektene spillet legger til for menyer og systemer, tilhører ikke verdensscenen selv om de befinner seg i verdenen. Et verdensskript kan derfor lese dem, men ikke endre dem.

For et propskript regnes objektet med CVR Spawnable-komponenten og alle de underordnede objektene som eget innhold. Verdenen, andre propper, spillere og avatarer ligger utenfor.

Ressurser som du tilordner felt i Inspector, for eksempel materialer, mesher, teksturer og lydklipp, regnes som eget innhold. En prefab-ressurs fra prosjektet tilhører derimot ikke noe innhold. Alle kall med tilgangskontroll på den mislykkes, så skriptet kan verken lese den eller bruke `Instantiate` på den. Legg objektet du vil kopiere, i scenen eller proppen (det kan være inaktivt), og referer til det. Kopier som opprettes med `Instantiate`, tilhører samme innhold som originalen.

Spillet avgjør om et objekt tilhører skriptets eget innhold første gang skriptet får en referanse til objektet. Denne tilordningen endres ikke senere, selv om objektet får et annet overordnet objekt. `WasmUtils.GetScopeContext(obj)` returnerer `CVRScriptScopeContext.Self` for egne objekter, `ExternalContent` for alle andre objekter skriptet har tilgang til, og `None` for prefab-ressurser.

## Lesing og endring [#reading-and-changing]

De fleste lesemetoder på Unity-objekter, som `transform.position`, `renderer.enabled` eller `light.color`, fungerer på både egne objekter og alle andre objekter skriptet har tilgang til. Settere og metoder som endrer noe, for eksempel å sette `transform.position`, bruke `SetActive`, `Destroy` eller `AudioSource.Play`, fungerer bare på egne objekter. Noen medlemmer har andre regler. Disse står på de respektive sidene i [Typereferanse](/wasm/api/types/).

De fleste CVR-lesemetoder (`Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal` og lesemetodene på `LocalPlayer.CharacterController`) og kall til `Networking` har ingen tilgangskontroll. Enkelte CVR-kall godtar alle målobjekter uavhengig av hvem de tilhører. `LocalPlayer.Respawn()`, bevegelseskallene på `LocalPlayer.CharacterController`, `Portal.SetPosition` og `SetRotation`, samt kallene for kollisjonslag på `Avatar` og `Prop`, fungerer fra verdens- og propskript på alle klienter. Propskript kjører på alle klienter som har lastet inn proppen og tillater at skriptene kjører (som standard klientene til spilleren som satte den ut, og spillerens venner). Et kall til `LocalPlayer.CharacterController.MoveTo(...)` uten kontroll i et propskript flytter dermed den lokale spilleren på hver av disse klientene. Kjør slike kall bare på klienten som skal utføre handlingen, for eksempel som følge av et knappetrykk, som bare kjøres hos spilleren som trykket, eller etter å ha kontrollert `WasmUtils.GetOwnerContext()`.

## Avviste kall [#when-a-call-is-refused]

Et avvist kall kaster et unntak. Først skriver spillet følgende til loggen:

```text
Transform_set_position_1 threw WasmAccessDeniedException, dispatching to the wasm module to handle.
```

Deretter kaster spillet et unntak i skriptet. I gjeldende spillbuild er unntaket en `WasmScripting.WasmRemoteException` (ikke en `WasmAccessDeniedException`), så fang opp `Exception` og les meldingen. Meldingen angir hvilket kall det gjelder, og hvilken regel som avviste det.

| Melding | Betydning |
| --- | --- |
| `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` | Skriptet forsøkte å endre et objekt utenfor sitt eget innhold. |
| `Transform_get_position_1 requires Self or ExternalContent scope, the target object is None.` | Objektet er en prefab-ressurs som ingen skript har tilgang til. |
| `Prop_fn_Destroy_1 requires Self owner context, this script runs as Other.` | Kallet fungerer bare på eierens klient, her klienten til spilleren som satte ut proppen. |
| `Transform_get_position_1 requires Any owner context, this script runs as None.` | Et avatarskript møtte en tilgangskontroll (se nedenfor). |

Det første ordet i hver melding er spillets navn på medlemmet som ble kalt. Tallet på slutten skiller overlastede varianter fra hverandre. `Transform_set_position_1` er setteren for `transform.position`, `Transform_get_position_1` er lesemetoden for samme egenskap, og `Prop_fn_Destroy_1` er `Prop.Destroy()`.

Hvis skriptet ikke fanger opp unntaket, hoppes resten av hendelsen over, og modulen logger unntaket på nytt som en feil (se [Slik kjøres skript](architecture.md#when-your-script-throws)). Spillerne får ingen synlig melding.

Kall som ikke finnes for innholdstypen, for eksempel `FileStorage.WriteFile` eller å sette `RenderSettings.fog` i en prop, har en annen virkemåte. De kaster ingen unntak, skriver ingenting til loggen og har ingen virkning. Kall med returverdi gir en standardverdi. Kontroller innholdstypen før slike kall fremfor å kontrollere returverdien etterpå.

## Avatarskript [#avatar-scripts]

I gjeldende spillbuild kjører et avatarskript uten eier på alle klienter, også hos spilleren som bruker avataren. Alle tilgangskontroller avviser denne eierkonteksten, slik at alle medlemmer med tilgangskontroll kaster et unntak. Det gjelder nesten alle Unity-medlemmer, inkludert lesemetoder som `transform.position` og `Time.deltaTime`, og dessuten `Player.GetUsername()`. Lesemetoder mislykkes med `... requires Any owner context, this script runs as None.`, og endringer av avatarens egne objekter mislykkes med `... requires Self scope, the target object is ExternalContent.`, fordi heller ikke avatarens objekter regnes som skriptets eget innhold. CCKs testmodus i editoren gjenskaper ikke dette, så et avatarskript som fungerer der, kan mislykkes i spillet.

Følgende kall fungerer fortsatt: `Debug.Log` og beslektede metoder, `Object.ToString` og `Object.GetHashCode`, CVR-lesemetoder uten tilgangskontroll (`Player.GetAllPlayers`, `Player.GetNetworkId`, `Player.GetViewPoint`, lesemetodene på `Avatar`, `AvatarPoint`, `Prop` og `Portal`, samt `LocalPlayer.PlayerObject`), `WasmUtils.GetOwnerContext()`, kall til `Networking` og vanlige C#-beregninger med `Vector3`, `Quaternion` og `Mathf`. Hvis noe skal være synlig eller synkroniseres over nettverket, legger du koden i en prop som spilleren setter ut eller fester til seg (se [Av/på-styring av tilbehør](/wasm/examples/avatar/accessory-toggle/)).

Dette avatarskriptet bruker bare kall som fungerer.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;
using Avatar = CVR.Avatar;

// Avatar script: only CVR getters without an access check work in the current game build.
public partial class AvatarReader : WasmBehaviour
{
    private int frames;

    void Update()
    {
        if (++frames % 600 != 0) return;   // counting frames needs no game call

        Avatar avatar = Avatar.GetCurrentAvatar();
        Player wearer = avatar.GetWearer();
        Vector3 head = wearer.GetViewPoint().GetPointPosition();
        Debug.Log("[AvatarReader] " + avatar.GetName() + " worn by " + wearer.GetNetworkId() + ", head at " + head);

        // transform.position, SetActive, Time.deltaTime and GetUsername throw here.
    }
}
```

## Eksempler [#worked-examples]

### Bevegelse av proppens egne deler [#a-prop-moving-its-own-parts]

Et propskript kan flytte underordnede objekter og lese alt annet. Her kontrollerer skriptet om et objekt tilhører proppen før det skriver til objektet, og fanger også opp unntaket dersom kontrollen ga feil svar.

```csharp
using System;
using UnityEngine;
using WasmScripting;

public partial class PropMover : WasmBehaviour
{
    public Transform lid;           // a child of this prop
    public Transform somethingElse; // any object, maybe outside the prop

    void Start()
    {
        lid.localPosition += Vector3.up * 0.1f;   // allowed: inside your own content

        Vector3 seen = somethingElse.position;     // reading works on any object you can reach
        if (WasmUtils.GetScopeContext(somethingElse) != CVRScriptScopeContext.Self)
        {
            Debug.Log("[Mover] not ours, only reading it at " + seen);
            return;
        }

        try
        {
            somethingElse.position = seen + Vector3.forward;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Mover] " + e.GetBaseException().Message);
        }
    }
}
```

### Kall forbeholdt eieren [#owner-only-calls]

`Prop.Destroy()` er det eneste kallet forbeholdt eieren. Bare kopien av propskriptet hos spilleren som satte ut proppen, eller et verdensskript, kan gjøre kallet. På klienten til spilleren som satte ut proppen, slettes den for alle. På en annen klient, for eksempel når et verdensskript reagerer på en spillers knappetrykk, skjules proppen bare på den klienten. Kontroller eieren først, slik at de andre klientene unngår unntaket.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class PropCleaner : WasmBehaviour
{
    [ExternallyVisible]
    public void DeleteThisProp()
    {
        // Only the spawner's copy may delete the prop. Other clients would throw.
        if (WasmUtils.GetOwnerContext() != CVRScriptOwnerContext.Self) return;

        Prop.GetCurrentProp().Destroy();
    }
}
```

### Lesing av spillerdata og flytting av verdensobjekter [#a-world-reading-players-and-moving-its-own-objects]

Et verdensskript kan lese alle spillere, men bare flytte objekter i verdenen. Dette skriptet retter en pil mot spilleren som står høyest.

```csharp
using System.Collections.Generic;
using CVR;
using UnityEngine;
using WasmScripting;

public partial class PlayerTracker : WasmBehaviour
{
    public Transform pointer;   // an object in this world
    private readonly List<Player> players = new List<Player>();

    void Start()
    {
        // In a world, OnPlayerJoined also reports the players who were already in the
        // instance when you joined, so OnPlayerJoined skips anyone already in the list.
        players.AddRange(Player.GetAllPlayers());
    }

    void OnPlayerJoined(Player player) { if (!players.Contains(player)) players.Add(player); }
    void OnPlayerLeft(Player player)   { players.Remove(player); }

    void Update()
    {
        Player highest = null;
        float best = float.MinValue;
        foreach (Player p in players)
        {
            if (p == null) continue;
            float y = p.GetViewPoint().GetPointPosition().y;   // reading another player is allowed
            if (y > best) { best = y; highest = p; }
        }

        if (highest != null)
            pointer.position = highest.GetViewPoint().GetPointPosition() + Vector3.up * 0.5f;   // writing your own object
    }
}
```

## Feilsøking [#rules-of-thumb]

| Symptom | Årsak og løsning |
| --- | --- |
| `requires Self scope, the target object is ExternalContent` | Skriptet endret noe utenfor sitt eget innhold. Referer til et underordnet objekt i din egen verden eller prop, eller send en forespørsel til eieren over nettverket. |
| `the target object is None` | Referansen peker til en prefab-ressurs. Referer til et objekt i scenen eller proppen. |
| `requires Self owner context, this script runs as Other` | Kallet fungerer bare på klienten til spilleren som satte ut proppen. Kontroller `WasmUtils.GetOwnerContext()` først, eller send en melding til denne spilleren. |
| `this script runs as None` | Et avatarskript møtte en tilgangskontroll. Bruk bare kallene som er oppført under [Avatarskript](#avatar-scripts), eller flytt koden til en prop. |
| Ingen unntak, ingenting skjer | Kallet er forbeholdt verdener, og skriptet ligger i en prop eller avatar. Bruk `#if CVR_SCRIPTING_CONTEXT_WORLD` (se [Skriptskriving](authoring.md#compile-defines)). |
| Fungerer i editoren, men ikke i spillet | Testmodusen i editoren kjører alle skript som eier med full tilgang. Test i spillet, og test kode som er forbeholdt eieren, med en opplastet build og en ekstra klient, fordi innhold fra Build & Test bare finnes på din egen klient. |

## Relatert [#related]

[Slik kjøres skript](architecture.md) beskriver innholdstypene og objektreferanser, [Verdenstillatelser](world-permissions.md) dekker funksjoner spilleren kan godkjenne, og [CVR API](api/cvr-bindings.md) beskriver reglene for hvert CVR-kall.
