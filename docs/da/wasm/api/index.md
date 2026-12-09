---
title: API-reference
description: Opslag over de API'er, CVR's WASM-scripts kan kalde, importernes navne og de bindinger, der er til rådighed i verdener, på props og på avatarer.
tags: [wasm, api, reference]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "6a68d70e660f"
---

Et C#-script kan kalde medlemmer af Unitys typer og et mindre udvalg af CVR-typer (`CVR.Player`, `CVR.Prop`, `WasmScripting.Networking`, ...). Kompilatoren omsætter hvert kald til en WASM-import, som spillet slår op i verdenslinkeren for verdensscripts og i proplinkeren for prop- og avatarscripts. Verdenslinkeren indeholder alle proplinkerens bindinger og giver desuden adgang til at oprette objekter, ændre den globale tilstand for rendering og fysik, udføre GPU-beregninger samt bruge `Input` og API'erne World, WorldSettings, WorldPermissions og FileStorage.

Referencen gælder for CCK 4.0.3-Preview.2-WASM (WASM-modul 0.0.86) sammen med klientbuildet på public-scripting fra 2026-12-08 (build 27217775), den stabile udgave 2026.4.0 med scripting.

## Sider i API-referencen [#pages-in-this-section]

| Side | Indhold |
| --- | --- |
| [Bindingskatalog](bindings-surface.mdx) | Alle bundne Unity-typer sorteret efter navnerum, med angivelse af, hvilke der kan bruges i verdener og på props |
| [CVR-værtsfunktioner](cvr-bindings.md) | Alle importer i modulet `CVR`, ordnet efter API og med oplysninger om adgangskontrollen |
| [LocalPlayer.CharacterController](character-controller.md) | Styring af den lokale spillers bevægelse, tyngdekraft, hop og teleportering |
| [UnityEngine-grænsefladen](unity-surface.md) | Praktisk guide til de Unity-typer, der oftest bruges i scripts |
| [API'er uden bindinger](not-exposed.md) | De API'er, sandboxen udelader, og alternativerne til dem |
| [Attributter til WASM-scripts](available-attributes.md) | Attributter, der understøttes af WASM-værktøjskæden |
| [BufferReader og BufferWriter](buffer-reader-writer.md) | Hjælpetyper til at pakke netværksbeskeder og fildata i binært format |
| [CVR-input](cvr-input.md) | Aflæsning og tilsidesættelse af den lokale spillers input med `CVR.CVRInput` |
| [CVR-kameraer](cvr-camera.md) | Stubbene for `CVR.CVRCamera` og deres status i dette build |
| [Verdensindstillinger](world-settings.md) | Styring af, hvilke props og spillere der er synlige lokalt, med `CVR.WorldSettings` |

## Kaldets vej til spillet [#how-a-call-reaches-the-game]

```mermaid
flowchart LR
  script["Your C# call"] --> imp["WASM import"] --> host["Linker delegate<br/>and access check"] --> call["Unity or CVR"]
```

Scriptet kompileres mod adapterne i CCK's WASM-modul, som omsætter hvert Unity- eller CVR-medlem til en WASM-import med et modul og et navn, f.eks. modulet `UnityEngine` og navnet `Transform_set_position_1`. I spillet håndterer en værtsdelegat i verdenslinkeren eller proplinkeren importen. Delegaten kalder først `WasmAccessManager.CheckAccess` med ejermasken, masken for adgangsområdet og målobjektets adgangsområde og foretager derefter selve kaldet til Unity eller CVR.

Gæstens adaptere følger med det WASM-modul, som CCK henter under build. Værtens bindingsklasser genereres for hver type efter mønstret `WasmScripting.Bindings.<Namespace>.<Type>Links`, f.eks. `WasmScripting.Bindings.UnityEngine.TransformLinks`. Klasserne ligger i `Assembly-CSharp.dll`, og både CCK og spillet har en kopi af dem. Nogle få Unity-bindinger er skrevet manuelt og ligger i `WasmScripting.Bindings.Manual`, mens CVR-API'erne ligger i bindingsklasser som `WasmScripting.PlayerBindings`.

## Navngivning af importer [#import-naming]

Hver import ligger i det WASM-modul, der er opkaldt efter den bundne types C#-navnerum. Det er `UnityEngine`, `UnityEngine.AI`, `UnityEngine.Animations`, `UnityEngine.EventSystems`, `UnityEngine.Playables`, `UnityEngine.Rendering`, `UnityEngine.UI`, `Unity.AI.Navigation` eller `TMPro`. CVR-API'erne bruger modulet `CVR`. Importens navn følger samme grundmønster for alle medlemstyper.

| Mønster | Eksempel | Betydning |
| --- | --- | --- |
| `<Type>_fn_<Method>_<n>` | `Player_fn_GetUserId_1` | Metode med `<n>` som overbelastningens nummer |
| `<Type>_get_<Property>_<n>` | `World_get_Name_1` | En egenskabs læsemetode |
| `<Type>_set_<Property>_<n>` | `Transform_set_position_1` | En egenskabs skrivemetode |
| `<Type>_ctor_<n>` | `GameObject_ctor_1` | Konstruktør |

For indlejrede typer adskilles typenavnene med en understregning (`ParticleSystem_MainModule`). Adapterne danner importnavnene automatisk, så de kun optræder i buildloggen, i fejlmeddelelser fra en WASM-trap og i [bindingsdataene](bindings-surface.mdx).

## Verdenslinkeren og proplinkeren [#world-linker-versus-prop-linker]

Ved opstart opretter `WasmManager` to `Linker`-objekter, der deler én `Engine`. `BindingManager.BindWorld` registrerer bindingerne i verdenslinkeren, mens `BindingManager.BindProp` gør det samme i proplinkeren. Når spillet indlæser indhold, bruger `WasmScriptingBridge` de to linkere til at oprette modulinstanser. Verdenens modul bruger `WasmManager.WorldLinker`, mens hvert avatar- eller propmodul bruger `WasmManager.PropLinker`.

| Bindingsgruppe | Verdensscripts | Propscripts | Avatarscripts |
| --- | --- | --- | --- |
| Genererede Unity-bindinger (de fleste typer) | Ja | Ja, hvis kaldet består adgangskontrollen | Kaldet kaster en undtagelse (se forklaringen om avatarscripts) |
| `Input`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `AvatarBuilder`, konstruktørerne til `RenderParams` og alle kald til `Graphics` bortset fra overbelastningen af `DrawMeshInstanced` med tolv argumenter | Ja | Nej (stub) | Nej (stub) |
| Medlemmer af fælles typer, som er forbeholdt verdener (objektkonstruktører, globale skrivemetoder, direkte rendering) | Ja | Nej (stub) | Nej (stub) |
| `Object.Instantiate`, `GameObject.AddComponent` (manuelle bindinger) | Ja | Nej (stub) | Nej (stub) |
| Kompatibilitetsimporter til Unity 2022 (`Rigidbody.velocity`, `drag`, `PhysicMaterial`, `Object.GetInstanceID` og andre, se [Kompatibilitetsimporter](unity-surface.md#compatibility-imports)) | Ja | Ja, hvis kaldet består adgangskontrollen | Kaldet kaster en undtagelse |
| `Debug.Log`, `Debug.LogWarning`, `Debug.LogError` (manuelle bindinger uden adgangskontrol) | Ja | Ja | Ja |
| `Object.Destroy`, `GameObject.GetComponent*` (manuelle bindinger) | Ja | Ja, hvis kaldet består adgangskontrollen | Kaldet kaster en undtagelse |
| `CVR`: Player, Avatar, AvatarPoint, LocalPlayer, LocalPlayer.CharacterController, Networking, Portal, Prop, WasmUtils | Ja | Ja | Ja (se forklaringen om avatarscripts) |
| `CVR`: World, WorldSettings, WorldPermissions, FileStorage | Ja (alle medlemmer af `World` kaster `NotImplementedException`) | Nej (stub) | Nej (stub) |

Blandt de fælles Unity-typer er medlemmer, der opretter objekter eller ændrer den globale tilstand, forbeholdt verdener. Det gælder bl.a. `new GameObject()`, `new Material()`, `new Mesh()`, `new Texture2D()` (alle overbelastninger på nær én), `new RenderTexture()`, `new AnimationClip()`, `RenderTexture.GetTemporary`, `Sprite.Create`, alle skrivemetoder i `RenderSettings`, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, skrivemetoderne for skyggeindstillinger i `QualitySettings`, `NavMesh.AddNavMeshData`, `NavMeshSurface.BuildNavMesh`, `Camera.Render` og kommandobufferens metoder. [Bindingskataloget](bindings-surface.mdx) angiver medlemmerne under hver type.

Spillet kan godt indlæse et prop- eller avatarmodul, selv om det importerer en funktion, der er forbeholdt verdener. Før spillet opretter modulinstansen, udfylder `WasmVM.FillNonLinkedWithEmptyStubs` hver import, som linkeren mangler, med en stub, der nulstiller returværdierne. Kaldet har ingen virkning og kaster ingen undtagelse. Det returnerer blot `0`, `false`, en nulstillet struct eller en tom streng. Ved kald med en objektreturværdi får modulet referencen `0`, som det pakker ind som et objekt. Kun `-1` er en nullreference, så en kontrol for null overser, at kaldet ikke gav det ønskede objekt tilbage.

I dette klientbuild genkender `CVRScriptContext` kun rodobjekter af typen `CVRSpawnable` for props og `CVRWorld` for verdener. Avatarens rodobjekt får derfor værdien `None` som både objektkontekst og ejerkontekst. `CheckAccess` kræver, at scriptets ejerkontekst har mindst én bit til fælles med ejermasken, og `None` har ingen. Derfor kaster alle bindinger med adgangskontrol `WasmAccessDeniedException` i avatarscripts, også når kontrollen tillader alle målobjekter. Det gælder alle Unity-medlemmer bortset fra `Debug.Log`, `Debug.LogWarning`, `Debug.LogError`, `Object.GetHashCode` og `Object.ToString`. Det gælder også alle CVR-medlemmer, der ændrer tilstand. Læsemetoderne i `Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal` og `LocalPlayer.CharacterController` virker stadig, fordi de ikke har adgangskontrol. Det samme gælder `Networking.SendMessage`, de øvrige kald til `Networking` og `WasmUtils.GetOwnerContext`. Omkring 137 bundne medlemmer virker i avatarscripts, og [typereferencen](types/) markerer dem alle. Kode uden værtskald, f.eks. beregninger med `Vector3`, `Quaternion` og `Mathf`, kører i selve modulet og virker på alle indholdstyper.

## Adgangskontrol [#access-checks]

`CheckAccess` får den krævede ejermaske, den krævede maske for adgangsområdet og målobjektets adgangsområde som argumenter. De to linkere fordeler allerede bindingerne efter indholdstype, så kontrollen behøver ikke at tage højde for objektkonteksten.

| Del af kontrollen | Værdier | Grundlag for værdien |
| --- | --- | --- |
| Ejer | `Self`, `Other`, `Any` | En prop har værdien `Self` på klienten hos spilleren, der spawnede den, og `Other` på de øvrige klienter. For verdener gælder `Any`, og for avatarer gælder `None` |
| Adgangsområde | `Self`, `ExternalContent`, `GameInternal`, `Any` | Hver reference får `Self` for objekter i scriptets eget indhold, `ExternalContent` for objekter uden for det og `None` for prefab-assets |

Unitys læsemetoder kræver typisk adgangsområdet `Self | ExternalContent`, mens skrivemetoderne som regel kræver `Self`. Scriptet kan altså læse andet indhold, men kan kun ændre det indhold, det selv hører til. Statiske medlemmer og medlemmer af værdityper har normalt intet målobjekt, så adgangskontrollen ser kun på ejerkonteksten. Alle verdensscripts og propscripts består derfor kontrollen, mens kald fra avatarscripts stadig kaster en undtagelse. Typesiderne angiver disse medlemmer med betegnelsen »any target«. Se [Tilladelser](../permissions.md).

## Tabelkolonner og WASM-typer [#reading-the-tables]

| Kolonne | Betydning |
| --- | --- |
| Import | Importens navn i modulet `CVR`, uden modulets præfiks. |
| Ejer / adgangsområde | De masker, som bindingen sender til `CheckAccess`. Står der `none`, springer bindingen kaldet til `CheckAccess` helt over. |

Signaturerne bruger WASM-typer, herunder `i32`, en 32-bit-værdi, der også bruges til længder og pointere til gæstens hukommelse. Typen `i64` er en 64-bit-værdi til objektreferencer, mens `f32` / `f64` er flydende kommatal.

## Referencer og hukommelse [#handles-and-memory]

Værten giver gæsten adgang til sine objekter via 64-bit-referencer. De nederste 32 bit angiver pladsens indeks i tabellen i `WasmAccessManager`, som knytter referencer til objekter, og de øverste 32 bit indeholder versionsnummeret.

Behandl referencen som et id og undlad at regne på den eller gemme den til senere brug. Den kan ikke bruges som pointer. Når pladsen frigives, ændres versionsnummeret, så et kald med den gamle reference kaster `WasmInvalidHandleException` (»Handle ... is stale«). Værdien `-1` angiver en nullreference.

Hvis resultatet har variabel længde, som ved strenge og arrays, kalder værten den eksporterede gæstefunktion `scripting_alloc(size)`, skriver resultatet i den buffer, funktionen returnerer, og giver gæsten en pointer og en længde. Værtens undtagelser udløses i gæsten via `scripting_raise_exception`, så C#-koden kan håndtere dem med `try`/`catch`.

## Kilde [#source]

| Type | Relevante medlemmer |
| --- | --- |
| `WasmScripting.BindingManager` | `BindWorld`, `BindProp`, `BindManualShared`. |
| `WasmManager` | `WorldLinker`, `PropLinker`. |
| `WasmScriptingBridge` | Valg af linker ud fra indholdstypen. |
| `CVRScriptContext` | Opslag af objektkontekst og ejerkontekst. |
| `WasmAccessManager` | Håndtering af referencer, fastsættelse af adgangsområde og adgangskontrol med `CheckAccess`. |
| `RegisterBindings` | `RegisterWorld` og `RegisterProp`. |
| `WasmScripting.Bindings.Legacy2022.Legacy2022Links` | Registrerer kompatibilitetsimporter til Unity 2022 i begge linkere. |

## Relaterede sider [#related]

Siderne om [arkitektur](../architecture.md), [tilladelser](../permissions.md) og [grænser](../limits.md) beskriver kørselsmiljøet, adgangskontrollen og rammerne for scriptkørsel nærmere.
