---
title: API-reference
description: Hvad et CVR WASM-script kan kalde, hvordan importerne navngives, og hvilke bindinger der er tilgængelige i scripts til verdener, props og avatarer.
tags: [wasm, api, reference]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "a2f8c283798a"
---

Dit C#-script kalder Unity-typer og et lille udvalg af CVR-typer (`CVR.Player`, `CVR.Prop`, `WasmScripting.Networking`, ...). Når du kompilerer scriptet, bliver hvert af de kald til en WASM-import. Spillet slår importen op i en af to linkere. Verdensscripts bruger linkeren til verdener, og scripts til props og avatarer bruger linkeren til props. Linkeren til verdener har alle de samme bindinger og giver desuden adgang til at oprette objekter, til global renderings- og fysiktilstand, til GPU-beregninger, til `Input` og til API'erne World, WorldSettings, WorldPermissions og FileStorage.

Denne del af dokumentationen dækker CCK 4.0.3-Preview.2-WASM (WASM-modul 0.0.86) med spilbuildet public-scripting fra 2026-11-28 (build 27001621).

## Sider i denne sektion

| Side | Indhold |
| --- | --- |
| [Bindingskatalog](bindings-surface.mdx) | Alle bundne Unity-typer efter navnerum, med oplysninger om, hvad der virker i verdener og på props |
| [CVR-værtsfunktioner](cvr-bindings.md) | Alle importer i modulet `CVR`, grupperet efter API, med adgangskontrol |
| [LocalPlayer.CharacterController](character-controller.md) | Bevægelse, tyngdekraft, hop og teleportering for den lokale spiller |
| [UnityEngine-grænsefladen](unity-surface.md) | Praktisk guide til de Unity-typer, du får brug for |
| [API'er uden bindinger](not-exposed.md) | Hvad sandboxen udelader, og hvad du kan bruge i stedet |
| [Tilgængelige attributter](available-attributes.md) | Attributter, som WASM-værktøjskæden forstår |
| [BufferReader og BufferWriter](buffer-reader-writer.md) | Hjælpetyper til binær pakning af netværksbeskeder og fildata |
| [CVR-input](cvr-input.md) | Aflæs og tilsidesæt den lokale spillers input med `CVR.CVRInput` |
| [CVR-kameraer](cvr-camera.md) | Stubbene i `CVR.CVRCamera` og deres status i dette build |
| [Verdensindstillinger](world-settings.md) | Lokal synlighed for props og spillere med `CVR.WorldSettings` |

## Sådan når et kald frem til spillet

```mermaid
flowchart LR
  script["Your C# call"] --> imp["WASM import"] --> host["Linker delegate<br/>and access check"] --> call["Unity or CVR"]
```

Du kompilerer mod adapterne i CCK's WASM-modul. De omsætter hvert Unity- eller CVR-medlem til en WASM-import, for eksempel modulet `UnityEngine` med navnet `Transform_set_position_1`. I spillet håndterer en værtsdelegat i den relevante linker importen. Den kører `WasmAccessManager.CheckAccess` (ejer, adgangsområde og målets adgangsområde) og foretager derefter selve kaldet til Unity eller CVR.

Til gæsten følger adapterne med det WASM-modul, som CCK henter, når du bygger. På værtssiden genereres bindingsklasser pr. type som `WasmScripting.Bindings.<Namespace>.<Type>Links` (f.eks. `WasmScripting.Bindings.UnityEngine.TransformLinks`) i `Assembly-CSharp.dll`. Både CCK og spillet har deres egen kopi. Enkelte Unity-bindinger er skrevet i hånden i `WasmScripting.Bindings.Manual`, og CVR-API'erne ligger i bindingsklasser som `WasmScripting.PlayerBindings`.

## Navngivning af importer

Hver import ligger i et WASM-modul med navn efter den bundne types C#-navnerum. Modulerne er `UnityEngine`, `UnityEngine.AI`, `UnityEngine.Animations`, `UnityEngine.EventSystems`, `UnityEngine.Playables`, `UnityEngine.Rendering`, `UnityEngine.UI`, `Unity.AI.Navigation`, `TMPro` og `CVR` til CVR-API'erne. Importnavnene følger nedenstående mønster.

| Mønster | Eksempel | Betydning |
| --- | --- | --- |
| `<Type>_fn_<Method>_<n>` | `Player_fn_GetUserId_1` | Metode, hvor `<n>` angiver nummeret på overbelastningen |
| `<Type>_get_<Property>_<n>` | `World_get_Name_1` | Læsemetode for en egenskab |
| `<Type>_set_<Property>_<n>` | `Transform_set_position_1` | Skrivemetode for en egenskab |
| `<Type>_ctor_<n>` | `GameObject_ctor_1` | Konstruktør |

Indlejrede typer skrives med en understregning (`ParticleSystem_MainModule`). Adapterne danner navnene for dig, så du ser dem kun i en buildlog, i en WASM-fejlmeddelelse eller i [bindingsdataene](bindings-surface.mdx).

## Linkeren til verdener og linkeren til props

Ved opstart opretter `WasmManager` to `Linker`-objekter med en fælles `Engine`. `BindingManager.BindWorld` registrerer bindingerne til verdener, og `BindingManager.BindProp` registrerer dem til props. Når spillet indlæser indhold, opretter `WasmScriptingBridge` en instans af verdens modul med `WasmManager.WorldLinker` og en instans af hvert avatar- eller propmodul med `WasmManager.PropLinker`.

| Bindingsgruppe | Verdensscripts | Prop-scripts | Avatarscripts |
| --- | --- | --- | --- |
| Genererede Unity-bindinger (de fleste typer) | Ja | Ja, hvis adgangskontrollen tillader det | Kaster en undtagelse (se bemærkningen nedenfor) |
| `Input`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `AvatarBuilder`, konstruktørerne til `RenderParams` og alle kald til `Graphics` | Ja | Nej (stub) | Nej (stub) |
| Medlemmer af fælles typer, der kun virker i verdener (objektkonstruktører, globale skrivemetoder, direkte rendering) | Ja | Nej (stub) | Nej (stub) |
| `Object.Instantiate`, `GameObject.AddComponent` (manuelle bindinger) | Ja | Nej (stub) | Nej (stub) |
| `Debug.Log`, `Debug.LogWarning`, `Debug.LogError` (manuelle bindinger uden adgangskontrol) | Ja | Ja | Ja |
| `Object.Destroy`, `GameObject.GetComponent*` (manuelle bindinger) | Ja | Ja, hvis adgangskontrollen tillader det | Kaster en undtagelse |
| `CVR`: Player, Avatar, AvatarPoint, LocalPlayer, LocalPlayer.CharacterController, Networking, Portal, Prop, WasmUtils | Ja | Ja | Ja (se bemærkningen nedenfor) |
| `CVR`: World, WorldSettings, WorldPermissions, FileStorage | Ja (alle medlemmer af `World` kaster `NotImplementedException`) | Nej (stub) | Nej (stub) |

Af de fælles Unity-typer er det kun i verdener, du kan bruge de medlemmer, der opretter objekter eller ændrer global tilstand. Det gælder f.eks. `new GameObject()`, `new Material()`, `new Mesh()`, `new Texture2D()`, `new RenderTexture()`, `new AnimationClip()`, `RenderTexture.GetTemporary`, `Sprite.Create`, alle skrivemetoder i `RenderSettings`, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, skrivemetoderne til skygger i `QualitySettings`, `NavMesh.AddNavMeshData`, `NavMeshSurface.BuildNavMesh`, `Camera.Render` og kommandobufferens metoder. I [bindingskataloget](bindings-surface.mdx) kan du finde dem under den enkelte type.

Et prop- eller avatarmodul indlæses stadig, hvis det importerer en funktion, der kun virker i verdener. Før spillet opretter modulinstansen, definerer `WasmVM.FillNonLinkedWithEmptyStubs` hver import, linkeren mangler, som en stub, der nulstiller returværdierne. Kaldet har dermed ingen virkning og returnerer `0`, `false`, en nulstillet struct eller en tom streng uden at kaste en undtagelse. Vær opmærksom på kald, der returnerer et objekt. De får referencen `0`, som modulet pakker ind som et objekt. Kun `-1` betyder null, så en null-kontrol fanger det ikke, selv om du ikke fik det ønskede objekt.

I dette spilbuild genkender `CVRScriptContext` kun `CVRSpawnable` (Prop) og `CVRWorld` (World) som rodobjekter. På en avatar bliver både objektets kontekst og ejerkonteksten derfor `None`. `CheckAccess` kræver, at ejermasken overlapper scriptets ejerkontekst, og `None` overlapper ingen værdier. Alle bindinger med adgangskontrol kaster derfor `WasmAccessDeniedException` i et avatarscript, også når ethvert mål er tilladt. Det omfatter alle Unity-medlemmer undtagen `Debug.Log`, `Debug.LogWarning`, `Debug.LogError`, `Object.GetHashCode` og `Object.ToString` samt alle CVR-medlemmer, der ændrer tilstand. Medlemmer uden adgangskontrol virker stadig. Det gælder læsemetoder i `Player`, `Avatar`, `AvatarPoint`, `Prop` og `Portal`, læsemetoder i `LocalPlayer.CharacterController`, `Networking.SendMessage` og de øvrige kald til `Networking` samt `WasmUtils.GetOwnerContext`. Omkring 137 bundne medlemmer virker i avatarscripts. [Typereferencen](types/) markerer dem alle. Kode uden værtskald, som beregninger med `Vector3`, `Quaternion` og `Mathf`, kører inde i modulet og virker overalt.

## Adgangskontrol

`CheckAccess` tager tre argumenter, nemlig den krævede ejermaske, den krævede maske for adgangsområdet og målobjektets adgangsområde. Indholdstyperne er allerede adskilt via de to linkere, så objektets kontekst indgår ikke i kontrollen.

| Del af kontrollen | Værdier | Hvor værdien kommer fra |
| --- | --- | --- |
| Ejer | `Self`, `Other`, `Any` | For props er det `Self` hos spilleren, der spawnede proppen, og `Other` hos de øvrige spillere. For verdener er det `Any`, og for avatarer er det `None` |
| Adgangsområde | `Self`, `ExternalContent`, `GameInternal`, `Any` | For hver reference bruges `Self` i dit eget indhold, `ExternalContent` i andet indhold og `None` for prefab-assets |

Unitys læsemetoder kræver typisk adgangsområdet `Self | ExternalContent`, mens skrivemetoder typisk kræver `Self`. Du kan dermed læse andres indhold og kun ændre dit eget. Statiske medlemmer og medlemmer af værdityper har som regel intet målobjekt. Her kontrolleres kun ejerkonteksten. Kontrollen går derfor igennem for alle verdensscripts og prop-scripts og kaster stadig en undtagelse i avatarscripts. På typesiderne står disse som "any target". Se [Tilladelser](../permissions.md).

## Sådan læser du tabellerne

| Kolonne | Betydning |
| --- | --- |
| Import | Navnet i modulet `CVR` uden modulpræfiks. |
| Ejer / adgangsområde | De masker, der sendes til `CheckAccess`. `none` betyder, at bindingen slet ikke kalder `CheckAccess`. |

Signaturerne bruger WASM-typer. `i32` er en 32-bit-værdi, der også bruges til pointere ind i gæstens hukommelse og til længder. `i64` er en 64-bit-værdi til objektreferencer, og `f32` / `f64` er flydende kommatal.

## Referencer og hukommelse

Objekter på værten overføres til gæsten som 64-bit-referencer. En reference gemmer et indeks til en plads i de nederste 32 bit og et versionsnummer i de øverste 32 bit. Tabellen, der knytter referencer til objekter, ligger i `WasmAccessManager`.

Referencen fungerer som et id. Undlad at regne på den eller at gemme den til senere brug. Når pladsen frigives, ændres versionsnummeret, og brug af den gamle reference kaster `WasmInvalidHandleException` ("Handle ... is stale"). `-1` er null-referencen.

Når resultatet har variabel længde, som med strenge og arrays, kalder værten den eksporterede gæstefunktion `scripting_alloc(size)`. Værten skriver i den buffer, den får tilbage, og returnerer en pointer og en længde. Værten sender sine undtagelser til gæsten via `scripting_raise_exception`, så du kan håndtere dem i C# med `try`/`catch`.

## Kilde

| Type | Relevante medlemmer |
| --- | --- |
| `WasmScripting.BindingManager` | `BindWorld`, `BindProp`, `BindManualShared`. |
| `WasmManager` | `WorldLinker`, `PropLinker`. |
| `WasmScriptingBridge` | Valg af linker for hver indholdstype. |
| `CVRScriptContext` | Bestemmelse af objektets kontekst og ejerkonteksten. |
| `WasmAccessManager` | Referencer, bestemmelse af adgangsområde og `CheckAccess`. |
| `RegisterBindings` | `RegisterWorld` og `RegisterProp`. |

## Relaterede sider

Se [Arkitektur](../architecture.md), [Tilladelser](../permissions.md) og [Grænser](../limits.md).
