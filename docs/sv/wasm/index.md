---
title: WASM-skriptning
description: Så kör ChilloutVR C#-skript som WebAssembly i en sandlåda med Wasmtime. Här hittar du arkitekturen, guider för att skriva skript, behörigheter, API-referensen och exempel.
tags: [wasm, scripting]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "8315589578f0"
---

CVR kör dina C#-skript som WebAssembly-moduler i den inbyggda körmiljön Wasmtime. CCK kompilerar skripten med NativeAOT-verktygskedjan från förhandsversionen av .NET 10 och med WASI SDK 25. Klienten läser in en modul per innehållsrot, alltså en per värld, prop eller avatar. Världar har tillgång till hela API:et. Props och avatarer har tillgång till en mindre del som saknar stöd för att skapa objekt, ändra globala inställningar och använda världstjänster.

Hela avsnittet utgår från CCK 4.0.3-Preview.2-WASM (WASM-modul 0.0.86) och spelbygget public-scripting 2026-11-28 (bygge 27001621).

> WASM-innehåll fungerar redan på grenen public-scripting, som följer den stabila utgåvan, och på public-nightly. WASM-versionen av CCK som bygger innehållet testas fortfarande i en sluten grupp. Planen är att WASM ska ersätta Lua-skriptningen i CVR. Både de tillgängliga API:erna och verktygskedjan ändras fortfarande mellan CCK-utgåvorna.

## Skript för världar, props och avatarer

| | Värld | Prop | Avatar |
| --- | --- | --- | --- |
| Värdens länkare | Världslänkare | Prop-länkare | Prop-länkare |
| Beräkningsbudget per anrop | 10 till 200 ms | 2 till 50 ms | 2 till 50 ms |
| Anrop som skapar objekt (`Instantiate`, `AddComponent`, `new GameObject`, `new Material`, `new Mesh`, `new Texture2D`, `new RenderTexture`) | Ja | Nej | Nej |
| Globala inställningar för rendering, fysik, tid och kvalitet | Ja | Nej | Nej |
| `Input`, beräkningsshaders, `Graphics` | Ja | Nej | Nej |
| `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | Ja | Nej | Nej |
| API:erna Player, Prop, Portal, Networking och LocalPlayer | Ja | Ja | Bara medlemmar utan åtkomstkontroll (läsmetoderna och `Networking`) |
| Unity-medlemmar med åtkomstkontroll (nästan alla, inklusive `transform.position`) | Ja | Ja, för mål som åtkomstkontrollen tillåter | Nej, de kastar undantag |
| Ägarkontext | `Any` | `Self` hos spelaren som spawnade propen, `Other` hos övriga | `None` i det här bygget |

Ett anrop som bara fungerar i världar kan kompileras och läsas in i ett skript för en prop eller avatar. När skriptet körs gör anropet ingenting. Avatarer har hårdare begränsningar. I det aktuella spelbygget kastar varje anrop till en medlem med åtkomstkontroll ett undantag i ett avatarskript. Det gäller alla Unity-medlemmar förutom `Debug.Log*`, `Object.ToString` och `Object.GetHashCode`. Ungefär 137 bundna medlemmar fungerar i avatarer, främst läsmetoder i CVR. Se [Arkitektur](architecture.md) och [Behörigheter](permissions.md) för mer information.

Om du skriver ett propskript kan du börja med [Skript för props](/wasm/prop-scripting/). Där ser du vilka anrop en prop kan göra, hur du siktar och gör stråltest från spelarens vy, hur du läser av klick och vilka anrop som inte gör något och heller inte ger något felmeddelande.

## Innan du skriver kod

Vissa Unity-medlemmar saknar bindningar. Bygget lyckas även om du anropar en sådan medlem eller en medlem som bara fungerar i världar. Anropet returnerar `0`, `false`, en nollvektor eller ett handtag som har ett annat värde än `null` men ger fel första gången du använder det. Själva anropet loggar inget fel. Kontrollera varje medlem du vill använda i [Typreferensen](/wasm/api/types/) eller [Bindningsöversikten](/wasm/api/bindings-surface/) och läs sidan för din innehållstyp så att du vet vilka skillnader som gäller för ditt skript. Tabellen tar upp de vanligaste missarna bland både skapare och AI-assistenter.

| Fråga | Svar i det aktuella spelbygget |
| --- | --- |
| Kan en prop läsa av musen eller tangentbordet? | `UnityEngine.Input` fungerar bara i världar. Läs av `CVR.CVRInput`. I skrivbordsläge motsvarar vänster musknapp `InteractRight` och höger musknapp `GripRight`. Se [CVR:s insignaler](/wasm/api/cvr-input/). |
| Utlöses `OnMouseDown` och de andra `OnMouse*`-händelserna? | Nej, de utlöses aldrig, oavsett innehållstyp. Se [Händelser](/wasm/events/). |
| Kan en prop göra stråltest? | Ja. Alla fysiktest i `Physics` har bindningar för props, inklusive överlagringarna med `Ray` och `QueryTriggerInteraction`. Det är bara ändringar av `Physics.gravity` som kräver en värld. |
| Vilken punkt utgår en prop från när den siktar? | Använd `Camera.main`, som är skrivskyddad, eller `LocalPlayer.PlayerObject.GetViewPoint()` som reserv. |
| Vem kör koden som läser insignaler? | Alla klienter kör skriptet. Läs bara av insignaler när `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`, vilket bara gäller spelaren som spawnade propen. |
| Kan en prop skapa objekt eller lägga till komponenter? | Nej. `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` och alla texturkonstruktorer är stubbar i props. Bygg in allt i propen och slå på eller av det vid behov. Små värdeobjekt som `new MaterialPropertyBlock()` och `new Keyframe(...)` fungerar. |
| Vilka anrop kan ett avatarskript göra? | Det kan bara anropa medlemmar utan åtkomstkontroll. Dit hör CVR:s läsmetoder (`Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal` och läsmetoderna i `CharacterController`), `Networking`, `WasmUtils.GetOwnerContext` och `Debug.Log*`. Allt annat, även `transform.position` och `SetActive`, kastar `WasmAccessDeniedException` i det aktuella spelbygget. `GetOwnerContext()` ger `None` och meddelanden från den lokala kopian hos den som bär avataren når aldrig andra klienter. Lägg därför logik som ska synas eller kommunicera över nätverket i en prop som är fäst vid avataren. Se [Visa och dölj tillbehör](/wasm/examples/avatar/accessory-toggle/). |
| Fungerar `Rigidbody.velocity`? | Nej. Det aktuella spelbygget har tagit bort de namn från Unity 2022 som CCK-modulen fortfarande erbjuder (`velocity`, `drag`, `angularDrag`, `Object.GetInstanceID`, `TMP_Text.enableWordWrapping` och omkring 110 till). Namnen från Unity 6, till exempel `linearVelocity`, saknar också bindningar. Anropen kompileras, men gör ingenting och returnerar standardvärden, även i världar. Läs hastigheten med `rb.GetPointVelocity(rb.worldCenterOfMass)` och ändra den med `AddForce(..., ForceMode.VelocityChange)`. Se [API:er som saknas](/wasm/api/not-exposed/#unity-2022-names-the-game-no-longer-binds). |
| Kan ett skript styra en CVR Wheel Hub Controller? | CCK:s fordonskomponenter saknar WASM-bindningar, så skriptet kan inte styra dem direkt. Styr deras insignaler via en Animator, läs av farten via en CVR Parameter Stream eller styr `WheelCollider` själv. Se [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller/#from-a-wasm-script). |
| Kan en värld spara filer? | Ja, med `FileStorage` när användaren har godkänt `FileStorageApiAllowed`. I det aktuella spelbygget krävs också `FileStorageReadRawFiles` för att skapa en fil. Testläget i redigeraren kör nyare lagringskod som döljer problemet. Se [Fillagring](/wasm/file-storage/#differences-in-the-current-game-build). |
| Får spelare som ansluter senare de tidigare nätverksmeddelandena? | Nej. Be ägaren om det aktuella tillståndet i `Start`. Se [Nätverk](/wasm/networking/). |

## Läs sidorna som ren text

Varje sida har en Markdown-kopia som du når genom att lägga till `.md` i sidans adress, till exempel https://cvr.wiki/wasm/events.md eller https://cvr.wiki/wasm/prop-scripting.md. Du får samma kopia om du hämtar den vanliga adressen med `Accept: text/markdown`. Alla sidor listas i https://cvr.wiki/llms.txt och hela avsnitt finns samlade i varsin fil på https://cvr.wiki/wasm/llms-full.txt och https://cvr.wiki/wasm/api/llms-full.txt. Använd de här kopiorna när ett verktyg bara ger en sammanfattning av sidan eller tappar kodblocken.

## Hitta rätt i avsnittet

### Börja här

I [Snabbstart](/wasm/quickstart/) får du igång ett "Hello, world!"-skript på fem minuter. Vill du ha hjälp av ett AI-verktyg kan du läsa [Skriv WASM-skript med AI-stöd](/wasm/ai-assisted-authoring/) och använda [Promptbyggaren](/wasm/prompt-builder/).

### Begrepp

| Sida | Innehåll |
| --- | --- |
| [API-konventioner](/wasm/api-conventions/) | Metodbaserat API, namnrymder och namngivning. |
| [Arkitektur](/wasm/architecture/) | Hur Wasmtime kopplas in, världslänkaren och prop-länkaren samt en Store per innehållsrot. |
| [Modulens livscykel](/wasm/runtime-lifecycle/) | Inläsning, instansiering, hur händelser skickas och hur modulen städas bort. |
| [Arbeta med skript](/wasm/authoring/) | Underklasser till `WasmBehaviour`, detektering av händelser och `CCKWasmProjectDescriptor`. |
| [Händelser](/wasm/events/) | Unity-händelser, fysikhändelser och spelhändelser. |
| [Behörigheter](/wasm/permissions/) | Uppdelningen mellan världslänkaren och prop-länkaren och kontroller av ägare och åtkomstomfång. |
| [Världsbehörigheter](/wasm/world-permissions/) | Funktioner som användaren godkänner (identitet, lagring och HTTP-domäner). |
| [Serialisering](/wasm/serialization/) | `[WasmSerialized]`, `[NonWasmSerialized]` och standardvärden. |
| [Begränsningar](/wasm/limits/) | Beräkningsbudget, skyddskontroller och kvoter. |
| [Omkoppling av Unity-händelser](/wasm/unity-events-rewiring/) | Hur `Button.onClick` når ditt skript. |

När något går fel kan du läsa [Felsökning](/wasm/troubleshooting/) och [Kompileringsfel och felsökning](/wasm/errors-and-debugging/) eller använda [Valideraren](/wasm/validator/). Om du är van vid VRChat, läs [Motsvarigheter till UdonSharp](/wasm/udonsharp-mapping/).

### Bygge

[Byggprocessen](/wasm/build-pipeline/) förklarar hur `WasmModule.csproj` genereras, vad steget `dotnet publish` gör och hur verktygen installeras vid behov.

### In- och utdata

[Nätverk](/wasm/networking/) förklarar `SendType`, paketering, budgetar och testmeddelanden. [Fillagring](/wasm/file-storage/) förklarar hur filer lagras per värld som nyckel-värdepar och vilka lagringskvoter som gäller.

### Prestanda

[Prestanda](/wasm/performance/) handlar om kostnaden för att anropa värden, cachning, hur du samlar arbete i omgångar och hur du minskar antalet allokeringar.

### API-referens

Börja med [API-referensen](/wasm/api/).

| Sida | Innehåll |
| --- | --- |
| [Bindningsöversikten](/wasm/api/bindings-surface/) | Alla bundna Unity-typer, med markering för typer som bara fungerar i världar. |
| [CVR:s värdfunktioner](/wasm/api/cvr-bindings/) | Importmodulen `CVR` (`Player_fn_GetUserId_1` och liknande anrop). |
| [LocalPlayer.CharacterController](/wasm/api/character-controller/) | Den lokala spelarens rörelse och fysik. |
| [Tillgängliga delar av UnityEngine](/wasm/api/unity-surface/) | Hur Unity-bindningarna genereras, delas upp och kontrolleras. |
| [API:er som saknas](/wasm/api/not-exposed/) | Vilka funktioner som saknas i sandlådan och vad du kan använda i stället. |

### Exempel

I [exempelöversikten](/wasm/examples/) finns exempel per kontext för [avatarer](/wasm/examples/avatar/), [props](/wasm/examples/prop/) och [världar](/wasm/examples/world/) samt [porteringar från UdonSharp](/wasm/examples/ports/). Skript skrivna av andra skapare finns under [Exempel från communityn](/wasm/community-examples/).

## Källor

I spelet finns värdens körmiljö i namnrymden `WasmScripting` i `Assembly-CSharp.dll` (virtuell maskin, bindningar och skyddskontroller) och i `ABI_RC.Systems.WasmScripting` (kopplingen till innehållsinläsningen och sidan för behörigheter). De genererade Unity-bindningarna finns under `WasmScripting.Bindings.*`.

I CCK kompileras redigerar- och byggkoden till `Assembly-CSharp-Editor.dll` (`WasmBuildProcessor`, `WasmBuildUtility`, `CCKWasmProjectDescriptorEditor`). Körmiljöns motsvarighet i CCK, attribut, uppräkningstyper, stubbar och bindningar kompileras till `Assembly-CSharp.dll`, främst i namnrymderna `WasmScripting`, `WasmScripting.Bindings.*`, `WasmScripting.Enums` och `CVR`.

Wasmtime följer med CCK i `Assets/CVR.CCK.Wasm/Wasmtime/` som `CVR.Wasmtime.dll` tillsammans med plattformsspecifika körmiljöer för `win-x64` och `android-aarch64`.
