---
title: Toegang tot objecten vanuit scripts
description: Welke objecten een ChilloutVR WASM-script mag uitlezen en wijzigen in werelden, props en avatars, de aanroep voor de eigenaar, uitzonderingen en logregels bij geweigerde aanroepen, en de avatarbeperkingen in de huidige build van het spel.
tags: [wasm, permissions, security]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "ec116a278d1e"
---

Een script mag de meeste objecten uitlezen waarnaar het een referentie kan krijgen. Het mag alleen objecten binnen de eigen content wijzigen, en één aanroep, `Prop.Destroy()`, werkt uitsluitend op de client die eigenaar is van de content. Het contenttype bepaalt welke objecten tot de eigen content behoren, wanneer het spel een aanroep weigert en hoe een script daar rekening mee houdt.

Deze regels staan los van de [Wereldrechten](world-permissions.md), het toestemmingsvenster waarin een speler een wereld toegang kan geven tot bestandsopslag, het gebruikers-ID of webverzoeken.

## Overzicht van de regels [#the-rules-at-a-glance]

| | Wereldscript | Propscript | Avatarscript (huidige build van het spel) |
| --- | --- | --- | --- |
| Beschikbare API | Alles | Geen objectcreatie, globale instellingen, invoer of werelddiensten (zie [Aanroepen die alleen voor wereldscripts beschikbaar zijn](architecture.md#what-only-world-scripts-can-call)) | Hetzelfde als bij een prop |
| Objecten die het script mag wijzigen | Alles in de wereldscène | Eigen objecten van de prop | Geen |
| Objecten die het script mag uitlezen | Alles wat bereikbaar is, behalve prefabassets | Hetzelfde | Alleen via CVR-getters zonder toegangscontrole |
| `Prop.Destroy()`, de enige aanroep die aan de eigenaar is voorbehouden | Toegestaan op elke client | Alleen op de client van de speler die de prop heeft gespawnd | Nooit |
| `WasmUtils.GetOwnerContext()` | `Any` | `Self` voor de speler die de prop heeft gespawnd, `Other` op andere clients | `None` |

## Afbakening van eigen content [#what-counts-as-your-own-content]

Voor een wereldscript behoort elk object in de wereldscène tot de eigen content. Spelers, hun avatars, props, portalen en de objecten die het spel toevoegt voor menu's en andere systemen maken geen deel uit van de wereldscène, ook als ze zich in die wereld bevinden. Een wereldscript mag ze daarom wel uitlezen, maar niet wijzigen.

Voor een propscript bestaat de eigen content uit het object met de component CVR Spawnable en alle onderliggende objecten. De wereld, andere props, spelers en avatars vallen daarbuiten.

Assets die via velden in de Inspector zijn toegewezen, zoals materialen, meshes, texturen en audioclips, behoren ook tot de eigen content. Een prefabasset uit het project valt buiten alle content. Elke aanroep met een toegangscontrole mislukt daarop, zodat het script de asset niet kan uitlezen of met `Instantiate` kan kopiëren. Plaats het te kopiëren object in de scène of prop (het mag inactief blijven) en gebruik een referentie naar dat object. Kopieën die met `Instantiate` zijn gemaakt, behoren tot dezelfde content als het origineel.

Zodra het script voor het eerst een referentie naar een object krijgt, bepaalt het spel of dat object tot de eigen content behoort. Dat verandert daarna niet meer, ook niet als het object onder een ander object wordt geplaatst. `WasmUtils.GetScopeContext(obj)` geeft het resultaat terug: `CVRScriptScopeContext.Self` voor eigen objecten, `ExternalContent` voor alle andere bereikbare objecten en `None` voor prefabassets.

## Lees- en schrijfbewerkingen [#reading-and-changing]

De meeste getters op Unity-objecten, zoals `transform.position`, `renderer.enabled` en `light.color`, werken op eigen objecten en alle andere bereikbare objecten. Setters en methoden die iets wijzigen, zoals het instellen van `transform.position`, `SetActive`, `Destroy` en `AudioSource.Play`, werken alleen op eigen objecten. Voor enkele API-elementen gelden afwijkende regels, die per element staan beschreven in het [typenoverzicht](/wasm/api/types/).

De meeste CVR-getters (`Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal`, de getters van `LocalPlayer.CharacterController`) en aanroepen van `Networking` kennen geen toegangscontrole. Enkele CVR-aanroepen accepteren elk doelobject, ongeacht de eigenaar. `LocalPlayer.Respawn()`, de bewegingsmethoden van `LocalPlayer.CharacterController`, `Portal.SetPosition` en `SetRotation` en de aanroepen voor botsingslagen van `Avatar` en `Prop` werken vanuit wereld- en propscripts op elke client. Een propscript draait op elke client waarop de prop is geladen en die uitvoering van het script toestaat (standaard die van de speler die de prop heeft gespawnd en diens vrienden). Zonder verdere controle verplaatst `LocalPlayer.CharacterController.MoveTo(...)` in een prop dus op elk van die clients de lokale speler. Voer zulke aanroepen alleen uit op de client waar de actie moet plaatsvinden, bijvoorbeeld bij een druk op een knop, waarvan de afhandeling alleen draait bij de speler die erop drukte, of na controle met `WasmUtils.GetOwnerContext()`.

## Geweigerde aanroepen [#when-a-call-is-refused]

Een geweigerde aanroep leidt tot een uitzondering. Het spel schrijft eerst de volgende melding naar het logbestand.

```text
Transform_set_position_1 threw WasmAccessDeniedException, dispatching to the wasm module to handle.
```

Daarna geeft het spel de uitzondering door aan het script. In de huidige build is dit een `WasmScripting.WasmRemoteException` (geen `WasmAccessDeniedException`). Vang daarom `Exception` af en lees de melding uit. De melding noemt de aanroep en de regel waardoor die is geweigerd.

| Melding | Betekenis |
| --- | --- |
| `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` | Het script probeerde een object buiten de eigen content te wijzigen. |
| `Transform_get_position_1 requires Self or ExternalContent scope, the target object is None.` | Het object is een prefabasset waarop geen bewerkingen zijn toegestaan. |
| `Prop_fn_Destroy_1 requires Self owner context, this script runs as Other.` | De aanroep werkt alleen op de client van de eigenaar, in dit geval de speler die de prop heeft gespawnd. |
| `Transform_get_position_1 requires Any owner context, this script runs as None.` | Een avatarscript stuitte op een toegangscontrole (zie hieronder). |

Het eerste woord van elke melding is de naam die het spel gebruikt voor het aangeroepen API-element, met aan het einde een nummer om overloads te onderscheiden. `Transform_set_position_1` is de setter van `transform.position`, `Transform_get_position_1` de getter ervan en `Prop_fn_Destroy_1` is `Prop.Destroy()`.

Als het script de uitzondering niet opvangt, slaat het spel de rest van die gebeurtenis over en schrijft de module de uitzondering opnieuw als fout naar het logbestand (zie [Uitvoering van scripts](architecture.md#when-your-script-throws)). Spelers zien geen melding.

Bij een aanroep die voor het contenttype niet beschikbaar is, zoals `FileStorage.WriteFile` of het instellen van `RenderSettings.fog` in een prop, gebeurt er iets anders. De aanroep heeft geen effect, leidt niet tot een uitzondering en schrijft niets naar het logbestand. Als de aanroep een retourwaarde heeft, is dat een standaardwaarde. Controleer bij zulke aanroepen vooraf het contenttype en vertrouw niet op de retourwaarde.

## Avatarscripts [#avatar-scripts]

In de huidige build draait een avatarscript op alle clients, ook die van de speler die de avatar draagt, zonder enige eigenaar. Geen enkele toegangscontrole accepteert dit. Elk API-element met zo'n controle leidt daarom tot een uitzondering. Dat betreft vrijwel alle Unity-API-elementen, inclusief getters zoals `transform.position` en `Time.deltaTime`, en ook `Player.GetUsername()`. Getters mislukken met `... requires Any owner context, this script runs as None.` en wijzigingen aan de eigen objecten van de avatar mislukken met `... requires Self scope, the target object is ExternalContent.`, omdat de avatarobjecten evenmin tot de eigen content van het script worden gerekend. In de testmodus van de CCK in de editor treedt dit gedrag niet op. Een avatarscript dat daar werkt, kan dus in het spel mislukken.

Nog wel beschikbaar zijn `Debug.Log` en de verwante methoden, `Object.ToString` en `Object.GetHashCode`, CVR-getters zonder toegangscontrole (`Player.GetAllPlayers`, `Player.GetNetworkId`, `Player.GetViewPoint`, de getters van `Avatar`, `AvatarPoint`, `Prop` en `Portal`, `LocalPlayer.PlayerObject`), `WasmUtils.GetOwnerContext()`, aanroepen van `Networking` en gewone C#-berekeningen met `Vector3`, `Quaternion` en `Mathf`. Plaats logica voor zichtbare wijzigingen of netwerksynchronisatie in een prop die de speler met de avatar spawnt of bevestigt (zie [Schakelaar voor accessoires](/wasm/examples/avatar/accessory-toggle/)).

Dit avatarscript gebruikt uitsluitend werkende aanroepen.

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

## Uitgewerkte voorbeelden [#worked-examples]

### Verplaatsing van onderdelen van een prop [#a-prop-moving-its-own-parts]

Een prop mag onderliggende objecten verplaatsen en alle overige objecten uitlezen. Dit propscript controleert voordat het een object wijzigt of dat tot de eigen content behoort en vangt alsnog de uitzondering op voor het geval de controle niet klopt.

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

### Aanroepen voor de eigenaar [#owner-only-calls]

`Prop.Destroy()` is de enige aanroep die is voorbehouden aan de eigenaar. Alleen de kopie van een propscript op de client van de speler die de prop heeft gespawnd, of een wereldscript, mag deze aanroep uitvoeren. Op de client van die speler verwijdert de aanroep de prop voor iedereen. Op elke andere client, bijvoorbeeld vanuit een wereldscript dat reageert op een druk op een knop, verbergt de aanroep de prop alleen op die client. Controleer eerst het eigenaarschap om uitzonderingen op andere clients te voorkomen.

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

### Spelers uitlezen en wereldobjecten verplaatsen [#a-world-reading-players-and-moving-its-own-objects]

Een wereldscript mag alle spelers uitlezen, maar alleen objecten in de wereld verplaatsen. Dit script richt een pijl op de speler die het hoogst staat.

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

## Vuistregels [#rules-of-thumb]

| Symptoom | Oorzaak en oplossing |
| --- | --- |
| `requires Self scope, the target object is ExternalContent` | Het script wijzigde iets buiten de eigen content. Verwijs naar een onderliggend object van de eigen wereld of prop, of stuur de eigenaar een verzoek via het netwerk. |
| `the target object is None` | De referentie verwijst naar een prefabasset. Verwijs naar een object in de scène of prop. |
| `requires Self owner context, this script runs as Other` | De aanroep werkt alleen op de client van de speler die de prop heeft gespawnd. Controleer eerst `WasmUtils.GetOwnerContext()` of stuur die speler een bericht. |
| `this script runs as None` | Een avatarscript stuitte op een toegangscontrole. Gebruik alleen de aanroepen onder [Avatarscripts](#avatar-scripts) of verplaats de logica naar een prop. |
| Geen uitzondering en geen effect | De aanroep is alleen beschikbaar voor werelden en het script draait in een prop of avatar. Gebruik `#if CVR_SCRIPTING_CONTEXT_WORLD` (zie [Ontwikkeling van WASM-scripts](authoring.md#compile-defines)). |
| Het script werkt in de editor maar niet in het spel | In de testmodus van de editor draait elk script als eigenaar met volledige toegang. Test in het spel en test code voor de eigenaar met een geüploade build en een tweede client, omdat content uit Build & Test alleen op de eigen client bestaat. |

## Verwante onderwerpen [#related]

[Uitvoering van scripts](architecture.md) behandelt de contenttypen en objectreferenties, [Wereldrechten](world-permissions.md) de rechten die spelers kunnen verlenen en [CVR-API](api/cvr-bindings.md) de regels per CVR-aanroep.
