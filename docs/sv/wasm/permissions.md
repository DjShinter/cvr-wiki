---
title: Skriptets åtkomst
description: "Objekt som WASM-skript i ChilloutVR får läsa och ändra i världar, props och avatarer, anropet bara för ägaren och undantaget vid nekat anrop."
tags: [wasm, permissions, security]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "e08ab2fd2623"
---

Ett skript får läsa de flesta objekt som det kan få en referens till, men bara ändra objekt i det egna innehållet. Ett anrop, `Prop.Destroy()`, fungerar bara på klienten som äger innehållet. Här beskrivs vad som räknas som eget innehåll för världar, props och avatarer, vad som händer när ett anrop nekas och hur koden kan följa åtkomstreglerna.

Reglerna är åtskilda från [Världsbehörigheter](world-permissions.md), där spelaren får en fråga om världen ska få använda fillagring, spelarens användar-ID eller webbförfrågningar.

## Översikt över åtkomstreglerna [#the-rules-at-a-glance]

| | Världsskript | Propskript | Avatarskript (nuvarande spelbuild) |
| --- | --- | --- | --- |
| Tillgängligt API | Allt | Utan objektskapande, globala inställningar, insignaler eller världstjänster (se [Anrop som bara fungerar i världsskript](architecture.md#what-only-world-scripts-can-call)) | Samma som för props |
| Objekt som får ändras | Alla objekt i världens scen | Propens egna objekt | Inga |
| Objekt som får läsas | Alla åtkomliga objekt, utom prefabresurser | Samma | Bara via CVR:s läsmetoder utan åtkomstkontroll |
| `Prop.Destroy()`, det enda anropet som är begränsat till ägaren | Tillåtet på alla klienter | Bara på klienten hos spelaren som spawnade propen | Aldrig |
| `WasmUtils.GetOwnerContext()` | `Any` | `Self` för spelaren som spawnade propen, `Other` på övriga klienter | `None` |

## Eget innehåll [#what-counts-as-your-own-content]

För ett världsskript räknas alla objekt i världens scen som eget innehåll. Spelare, deras avatarer, props, portaler och objekt som spelet lägger till för sina menyer och system tillhör inte världens scen, även om de befinner sig i världen. Ett världsskript får därför läsa dem men inte ändra dem.

För ett propskript är det egna innehållet objektet med komponenten CVR Spawnable och alla underliggande objekt. Världen, andra props, spelare och avatarer ligger utanför.

Resurser som tilldelas fält i Inspector, exempelvis material, meshar, texturer och ljudklipp, räknas som eget innehåll. En prefabresurs från projektet saknar däremot tillhörighet. Alla anrop med åtkomstkontroll på en sådan resurs misslyckas, så skriptet kan varken läsa den eller använda `Instantiate` på den. Placera objektet som ska kopieras i scenen eller propen (det kan vara inaktivt) och referera till det objektet. Kopior som skapas med `Instantiate` tillhör samma innehåll som originalet.

Spelet avgör om ett objekt tillhör skriptets eget innehåll första gången skriptet får en referens till det. Tillhörigheten ändras sedan inte, även om objektet flyttas till ett annat föräldraobjekt. `WasmUtils.GetScopeContext(obj)` returnerar resultatet, med `CVRScriptScopeContext.Self` för egna objekt, `ExternalContent` för alla andra åtkomliga objekt och `None` för prefabresurser.

## Läsning och ändring [#reading-and-changing]

De flesta läsmetoder på Unity-objekt, som `transform.position`, `renderer.enabled` eller `light.color`, fungerar både på egna objekt och på alla andra åtkomliga objekt. Skrivmetoder och metoder som ändrar något, som tilldelning till `transform.position`, `SetActive`, `Destroy` eller `AudioSource.Play`, fungerar bara på egna objekt. Några medlemmar har andra regler, vilka anges på respektive sida i [Typreferensen](/wasm/api/types/).

De flesta av CVR:s läsmetoder (`Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal`, läsmetoderna i `LocalPlayer.CharacterController`) och anropen till `Networking` gör ingen åtkomstkontroll alls. Några CVR-anrop godtar alla mål oavsett tillhörighet. `LocalPlayer.Respawn()`, rörelseanropen i `LocalPlayer.CharacterController`, `Portal.SetPosition` och `SetRotation` samt anropen för kollisionslager i `Avatar` och `Prop` fungerar från världs- och propskript på alla klienter. Ett propskript körs på varje klient där propen är inläst och skriptkörning tillåts (som standard klienterna hos spelaren som spawnade propen och spelarens vänner). Ett anrop till `LocalPlayer.CharacterController.MoveTo(...)` utan kontroll i ett propskript flyttar därmed den lokala spelaren på var och en av dessa klienter. Kör sådana anrop bara på den klient där åtgärden ska ske, exempelvis från en knapptryckning, som bara körs för spelaren som tryckte på knappen, eller efter kontroll med `WasmUtils.GetOwnerContext()`.

## Nekad åtkomst [#when-a-call-is-refused]

Ett nekat anrop kastar ett undantag. Spelet loggar först felet.

```text
Transform_set_position_1 threw WasmAccessDeniedException, dispatching to the wasm module to handle.
```

Därefter kastas ett undantag i skriptet. I nuvarande spelbuild är undantaget av typen `WasmScripting.WasmRemoteException` (inte `WasmAccessDeniedException`). Fånga därför `Exception` och läs meddelandet. Det anger vilket anrop som gjordes och vilken regel som stoppade det.

| Meddelande | Betydelse |
| --- | --- |
| `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` | Skriptet försökte ändra ett objekt utanför det egna innehållet. |
| `Transform_get_position_1 requires Self or ExternalContent scope, the target object is None.` | Objektet är en prefabresurs som inget skript får komma åt. |
| `Prop_fn_Destroy_1 requires Self owner context, this script runs as Other.` | Anropet fungerar bara på ägarens klient, här hos spelaren som spawnade propen. |
| `Transform_get_position_1 requires Any owner context, this script runs as None.` | En åtkomstkontroll gjordes i ett avatarskript (se nedan). |

Det första ordet i varje meddelande är spelets namn på den anropade medlemmen, med ett nummer i slutet som skiljer överlagringarna åt. `Transform_set_position_1` är skrivmetoden för `transform.position`, `Transform_get_position_1` är läsmetoden och `Prop_fn_Destroy_1` är `Prop.Destroy()`.

Om undantaget inte fångas hoppas resten av händelsen över och modulen loggar undantaget igen som ett fel (se [Skriptens körning](architecture.md#when-your-script-throws)). Spelarna ser inget av detta.

Anrop som saknas för den aktuella innehållstypen, exempelvis `FileStorage.WriteFile` eller tilldelning till `RenderSettings.fog` i en prop, fungerar annorlunda. De har ingen effekt, kastar inget undantag och skriver inget i loggen. Anrop med returvärden ger ett standardvärde. Kontrollera innehållstypen före ett sådant anrop, eftersom resultatet efteråt inte ger besked.

## Avatarskript [#avatar-scripts]

I nuvarande spelbuild körs ett avatarskript helt utan ägare på alla klienter, även hos spelaren som bär avataren. Ingen åtkomstkontroll godtar detta, så alla medlemmar med en sådan kontroll kastar undantag. Det gäller nästan alla Unity-medlemmar, även läsmetoder som `transform.position` och `Time.deltaTime`, samt `Player.GetUsername()`. Läsmetoder misslyckas med `... requires Any owner context, this script runs as None.` och ändringar av avatarens egna objekt misslyckas med `... requires Self scope, the target object is ExternalContent.`, eftersom avatarens objekt inte heller räknas som dess eget innehåll. CCK:s testläge i Unity-redigeraren återskapar inte detta beteende, så ett avatarskript som fungerar där kan misslyckas i spelet.

Det som fortfarande fungerar är `Debug.Log` och motsvarande metoder, `Object.ToString` och `Object.GetHashCode`, CVR:s läsmetoder utan kontroll (`Player.GetAllPlayers`, `Player.GetNetworkId`, `Player.GetViewPoint`, läsmetoderna i `Avatar`, `AvatarPoint`, `Prop` och `Portal`, `LocalPlayer.PlayerObject`), `WasmUtils.GetOwnerContext()`, anrop till `Networking` och vanliga C#-beräkningar med `Vector3`, `Quaternion` och `Mathf`. För funktioner som ska synas eller kommunicera över nätverket kan logiken i stället placeras i en prop som spelaren spawnar eller fäster på avataren (se [Växling av tillbehör](/wasm/examples/avatar/accessory-toggle/)).

Följande avatarskript använder enbart anrop som fungerar.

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

## Praktiska exempel [#worked-examples]

### Förflyttning av en props egna delar [#a-prop-moving-its-own-parts]

En prop får flytta sina barnobjekt och läsa alla andra objekt. Följande propskript kontrollerar om ett objekt hör till propen innan det skriver till objektet och fångar ändå undantaget ifall kontrollen gav fel resultat.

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

### Anrop som är begränsade till ägaren [#owner-only-calls]

`Prop.Destroy()` är det enda anropet som är begränsat till ägaren. Det får bara anropas av propskriptets kopia hos spelaren som spawnade propen eller av ett världsskript. På klienten hos spelaren som spawnade propen tas den bort för alla. På övriga klienter, exempelvis i ett världsskript som reagerar på en spelares knapptryckning, döljs propen bara på den aktuella klienten. Kontrollera först ägaren så att övriga klienter inte kastar undantag.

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

### Världens avläsning av spelare och förflyttning av egna objekt [#a-world-reading-players-and-moving-its-own-objects]

Ett världsskript får läsa alla spelare men bara flytta världens objekt. Följande skript riktar en pil mot den spelare som befinner sig högst upp.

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

## Felsökning [#rules-of-thumb]

| Symtom | Orsak och åtgärd |
| --- | --- |
| `requires Self scope, the target object is ExternalContent` | Skriptet ändrade något utanför det egna innehållet. Referera till ett barnobjekt i den egna världen eller propen, eller be ägaren om ändringen via nätverket. |
| `the target object is None` | Referensen pekar på en prefabresurs. Referera till ett objekt i scenen eller propen. |
| `requires Self owner context, this script runs as Other` | Anropet fungerar bara på klienten hos spelaren som spawnade propen. Kontrollera först `WasmUtils.GetOwnerContext()` eller skicka ett meddelande till den spelaren. |
| `this script runs as None` | En åtkomstkontroll gjordes i ett avatarskript. Använd bara anropen under [Avatarskript](#avatar-scripts) eller flytta logiken till en prop. |
| Inget undantag, ingen effekt | Anropet fungerar bara i världar och skriptet finns i en prop eller avatar. Använd `#if CVR_SCRIPTING_CONTEXT_WORLD` (se [Skriptarbete i WASM](authoring.md#compile-defines)). |
| Fungerar i redigeraren men inte i spelet | Redigerarens testläge kör alla skript som ägare med full åtkomst. Testa i spelet och testa kod som är begränsad till ägaren med en uppladdad build och en andra klient, eftersom innehåll från Build & Test bara finns på den egna klienten. |

## Vidare läsning [#related]

[Skriptens körning](architecture.md) beskriver innehållstyper och objektreferenser, [Världsbehörigheter](world-permissions.md) beskriver funktioner som spelaren måste godkänna och [CVR-API](api/cvr-bindings.md) anger reglerna för varje CVR-anrop.
