---
title: Scriptets adgang til objekter
description: Hvilke objekter et WASM-script i ChilloutVR må læse og ændre i verdener, props og avatarer, kald forbeholdt ejeren, undtagelser og logmeddelelser ved afviste kald samt avatarernes begrænsninger i det aktuelle spilbuild.
tags: [wasm, permissions, security]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "ec116a278d1e"
---

Et script må læse fra de fleste objekter, det kan få en reference til, men må kun ændre objekter i sit eget indhold. Et enkelt kald, `Prop.Destroy()`, virker kun på den klient, der ejer indholdet. Her kan du se, hvad der regnes som scriptets eget indhold i verdener, props og avatarer, hvad der sker, når et kald afvises, og hvordan koden kan overholde reglerne.

Disse regler er uafhængige af [Verdenstilladelser](world-permissions.md), hvor spilleren via en tilladelsesdialog giver en verden adgang til fillager, spillerens bruger-id eller webforespørgsler.

## Oversigt over adgangsreglerne [#the-rules-at-a-glance]

| | Verdensscript | Propscript | Avatarscript (aktuelt spilbuild) |
| --- | --- | --- | --- |
| Tilgængeligt API | Hele API'et | Ingen oprettelse af objekter, globale indstillinger, input eller verdenstjenester (se [Kald forbeholdt verdensscripts](architecture.md#what-only-world-scripts-can-call)) | Som for en prop |
| Objekter, scriptet må ændre | Alle objekter i verdensscenen | Proppens egne objekter | Ingen |
| Objekter, scriptet må læse fra | Alle objekter, det kan tilgå, undtagen prefabassets | Det samme | Kun via CVR's læsemetoder uden adgangskontrol |
| `Prop.Destroy()`, det eneste kald forbeholdt ejeren | Tilladt på alle klienter | Kun på klienten hos spilleren, der spawnede proppen | Aldrig |
| `WasmUtils.GetOwnerContext()` | `Any` | `Self` hos spilleren, der spawnede proppen, `Other` på andre klienter | `None` |

## Scriptets eget indhold [#what-counts-as-your-own-content]

For et verdensscript regnes alle objekter i verdensscenen som dets eget indhold. Spillere, deres avatarer, props, portaler og de objekter, spillet tilføjer til sine menuer og systemer, er ikke en del af verdensscenen, selv når de befinder sig i verdenen. Et verdensscript må derfor læse fra dem, men ikke ændre dem.

For et propscript er eget indhold det objekt, der har komponenten CVR Spawnable, samt alle dets underobjekter. Verdenen, andre props, spillere og avatarer ligger uden for indholdet.

Assets, som du tildeler felter i Inspector, f.eks. materialer, mesh, teksturer og lydklip, regnes som scriptets egne. Et prefabasset fra projektet regnes ikke med i noget adgangsområde. Alle kald på det, der udfører adgangskontrol, fejler, så scriptet kan hverken læse fra det eller kopiere det med `Instantiate`. Placér det objekt, der skal kopieres, i scenen eller proppen (det må gerne være inaktivt), og brug en reference til det. Kopier oprettet med `Instantiate` tilhører samme indhold som originalen.

Spillet afgør, om et objekt tilhører scriptets eget indhold, første gang scriptet får en reference til objektet. Adgangsområdet ændres ikke senere, heller ikke hvis objektet får et andet overordnet objekt. `WasmUtils.GetScopeContext(obj)` returnerer adgangsområdet: `CVRScriptScopeContext.Self` for egne objekter, `ExternalContent` for alle andre objekter, som scriptet kan tilgå, og `None` for prefabassets.

## Læsning og ændring af objekter [#reading-and-changing]

De fleste læsemetoder på Unity-objekter, f.eks. `transform.position`, `renderer.enabled` eller `light.color`, virker på både scriptets egne objekter og alle andre objekter, scriptet kan tilgå. Skrivemetoder og metoder, der ændrer noget, f.eks. tildeling til `transform.position`, `SetActive`, `Destroy` eller `AudioSource.Play`, virker kun på scriptets egne objekter. Enkelte medlemmer har andre regler, som fremgår af deres respektive sider i [Typereferencen](/wasm/api/types/).

De fleste af CVR's læsemetoder (`Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal` og læsemetoderne på `LocalPlayer.CharacterController`) samt kaldene til `Networking` udfører ingen adgangskontrol. Nogle CVR-kald accepterer ethvert mål, uanset hvem det tilhører. `LocalPlayer.Respawn()`, bevægelseskaldene på `LocalPlayer.CharacterController`, `Portal.SetPosition` og `SetRotation` samt kald til ændring af kollisionslag på `Avatar` og `Prop` virker fra verdens- og propscripts på alle klienter. Husk, at et propscript kører på alle klienter, der har indlæst proppen og tillader dens scripts (som standard klienterne hos spilleren, der spawnede den, og spillerens venner). Et kald til `LocalPlayer.CharacterController.MoveTo(...)` uden kontrol i et propscript flytter derfor den lokale spiller på hver af disse klienter. Udfør kun sådanne kald på den klient, der skal reagere, f.eks. ved et knaptryk, som kun behandles hos spilleren, der trykkede, eller efter kontrol af `WasmUtils.GetOwnerContext()`.

## Afviste kald [#when-a-call-is-refused]

Et afvist kald kaster en undtagelse. Spillet skriver først følgende til loggen.

```text
Transform_set_position_1 threw WasmAccessDeniedException, dispatching to the wasm module to handle.
```

Derefter kaster spillet en undtagelse i scriptet. I det aktuelle spilbuild er undtagelsen af typen `WasmScripting.WasmRemoteException` (ikke `WasmAccessDeniedException`), så fang `Exception`, og læs fejlmeddelelsen. Meddelelsen angiver kaldet og den regel, der afviste det.

| Meddelelse | Betydning |
| --- | --- |
| `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` | Scriptet forsøgte at ændre et objekt uden for sit eget indhold. |
| `Transform_get_position_1 requires Self or ExternalContent scope, the target object is None.` | Objektet er et prefabasset, som scripts ikke har adgang til. |
| `Prop_fn_Destroy_1 requires Self owner context, this script runs as Other.` | Kaldet virker kun på ejerens klient, her klienten hos spilleren, der spawnede proppen. |
| `Transform_get_position_1 requires Any owner context, this script runs as None.` | Et avatarscript blev afvist af adgangskontrollen (se nedenfor). |

Det første ord i hver meddelelse er spillets navn på det kaldte medlem, og tallet til sidst skelner mellem overbelastninger. `Transform_set_position_1` er skrivemetoden for `transform.position`, `Transform_get_position_1` er dens læsemetode, og `Prop_fn_Destroy_1` svarer til `Prop.Destroy()`.

Hvis scriptet ikke fanger undtagelsen, springes resten af hændelsesmetoden over, og modulet skriver igen undtagelsen til loggen som en fejl (se [Sådan kører scripts](architecture.md#when-your-script-throws)). Spillerne ser ingen meddelelse.

Et kald, der ikke findes for scriptets indholdstype, f.eks. `FileStorage.WriteFile` eller tildeling til `RenderSettings.fog` i en prop, har ingen virkning, kaster ingen undtagelse og skriver intet til loggen. Hvis kaldet har en returværdi, returnerer det standardværdien. Kontrollér indholdstypen inden kaldet frem for at kontrollere returværdien bagefter.

## Avatarscripts [#avatar-scripts]

I det aktuelle spilbuild kører et avatarscript helt uden en ejer på alle klienter, også hos spilleren, der bruger avataren. Alle adgangskontroller afviser derfor scriptet, så ethvert medlem, der udfører en sådan kontrol, kaster en undtagelse. Det gælder stort set alle Unity-medlemmer, også læsemetoder som `transform.position` og `Time.deltaTime`, samt `Player.GetUsername()`. Læsemetoder fejler med `... requires Any owner context, this script runs as None.`, og forsøg på at ændre avatarens egne objekter fejler med `... requires Self scope, the target object is ExternalContent.`, fordi avatarens objekter heller ikke regnes som scriptets eget indhold. CCK's testtilstand i editoren har ikke denne adfærd, så et avatarscript, der virker i editoren, kan fejle i spillet.

Følgende virker stadig: `Debug.Log` og de tilsvarende logmetoder, `Object.ToString` og `Object.GetHashCode`, CVR's læsemetoder uden adgangskontrol (`Player.GetAllPlayers`, `Player.GetNetworkId`, `Player.GetViewPoint`, læsemetoderne på `Avatar`, `AvatarPoint`, `Prop` og `Portal` samt `LocalPlayer.PlayerObject`), `WasmUtils.GetOwnerContext()`, kald til `Networking` og rene C#-beregninger med `Vector3`, `Quaternion` og `Mathf`. Til alt, der skal være synligt eller fungere over netværket, kan du i stedet placere logikken i en prop, som spilleren, der bruger avataren, spawner eller fastgør (se [Til- og fravalg af avatartilbehør](/wasm/examples/avatar/accessory-toggle/)).

Dette avatarscript bruger kun kald, der virker.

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

### Flytning af proppens egne dele [#a-prop-moving-its-own-parts]

Et propscript må flytte sine egne underobjekter og læse fra alle andre tilgængelige objekter. Dette propscript kontrollerer, om et objekt tilhører proppen, før det skriver til objektet. Det fanger også undtagelsen, hvis kontrollen gav et forkert resultat.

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

### Kald forbeholdt ejeren [#owner-only-calls]

`Prop.Destroy()` er det eneste kald forbeholdt ejeren. Kun kopien af propscriptet hos spilleren, der spawnede proppen, eller et verdensscript må foretage kaldet. På klienten hos spilleren, der spawnede proppen, sletter kaldet proppen for alle. På enhver anden klient, f.eks. i et verdensscript, der reagerer på en spillers knaptryk, skjuler det kun proppen på den pågældende klient. Kontrollér først ejeren, så kaldet ikke kaster undtagelser på de andre klienter.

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

### Læsning af spillerdata og flytning af verdens egne objekter [#a-world-reading-players-and-moving-its-own-objects]

Et verdensscript må læse data om alle spillere, men må kun flytte objekter i selve verdenen. Dette script retter en pil mod den spiller, der står højest.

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

## Fejlfinding [#rules-of-thumb]

| Symptom | Årsag og løsning |
| --- | --- |
| `requires Self scope, the target object is ExternalContent` | Scriptet ændrede et objekt uden for sit eget indhold. Brug en reference til et underobjekt i din egen verden eller prop, eller bed objektets ejer om at udføre ændringen over netværket. |
| `the target object is None` | Referencen peger på et prefabasset. Brug en reference til et objekt i scenen eller proppen. |
| `requires Self owner context, this script runs as Other` | Kaldet virker kun på klienten hos spilleren, der spawnede proppen. Kontrollér først `WasmUtils.GetOwnerContext()`, eller send en besked til den spiller. |
| `this script runs as None` | Et avatarscript blev afvist af adgangskontrollen. Brug kun de kald, der er beskrevet under [Avatarscripts](#avatar-scripts), eller flyt logikken til en prop. |
| Ingen undtagelse, men ingen virkning | Kaldet er forbeholdt verdener, og scriptet kører i en prop eller avatar. Brug `#if CVR_SCRIPTING_CONTEXT_WORLD` (se [Udvikling af et WASM-script](authoring.md#compile-defines)). |
| Virker i editoren, men ikke i spillet | Editorens testtilstand kører alle scripts som ejeren med fuld adgang. Test i spillet, og test kode forbeholdt ejeren med et uploadet build og en anden klient, da Build & Test-indhold kun findes på din egen klient. |

## Relaterede sider [#related]

[Sådan kører scripts](architecture.md) beskriver indholdstyper og objektreferencer, [Verdenstilladelser](world-permissions.md) beskriver de funktioner, som spilleren skal godkende, og [CVR-API](api/cvr-bindings.md) beskriver reglerne for hvert CVR-kald.
