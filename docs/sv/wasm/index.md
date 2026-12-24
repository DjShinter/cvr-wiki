---
title: WASM-skriptning
description: WASM-skriptning i ChilloutVR med C#-skript som körs som WebAssembly i en sandlåda med Wasmtime, samt dokumentation om skriptarbete, arkitektur, behörigheter, API:et och exempel.
tags: [wasm, scripting]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "8b7df6cdf4ed"
---

CVR kör C#-skript som WebAssembly-moduler i den inbyggda körmiljön Wasmtime. CCK kompilerar skripten med NativeAOT-verktygskedjan i förhandsversionen av .NET 10 och med WASI SDK 25. Klienten läser in en modul för varje rotobjekt i innehållet, alltså en per värld, prop eller avatar. Världar har tillgång till hela API:et, medan props och avatarer saknar stöd för att skapa objekt, ändra globala inställningar och använda tjänsterna för världar.

Dokumentationen i det här avsnittet gäller CCK 4.0.3-Preview.2-WASM (WASM-modul 0.0.86) och spelbuilden public-scripting från 2026-12-08 (build-ID 27217775), den stabila versionen 2026.4.0 med skriptstöd.

> WASM-innehåll går redan att köra på public-scripting, som följer den stabila utgåvan, och på public-nightly. Den version av CCK som bygger WASM-innehållet testas fortfarande i en sluten grupp. Planen är att WASM ska ersätta Lua-skriptningen i CVR, och både de tillgängliga delarna av API:et och verktygskedjan ändras fortfarande mellan CCK-utgåvorna.

## Skript för världar, props och avatarer [#world-prop-and-avatar-scripts]

| | Värld | Prop | Avatar |
| --- | --- | --- | --- |
| Värdens länkare | Världslänkare | Proplänkare | Proplänkare |
| Beräkningsbudget per anrop | 10 till 200 ms | 2 till 50 ms | 2 till 50 ms |
| Anrop för att skapa objekt (`Instantiate`, `AddComponent`, `new GameObject`, `new Material`, `new Mesh`, `new RenderTexture` och de flesta överlagringar av `new Texture2D`) | Ja | Nej | Nej |
| Globala inställningar för rendering, fysik, tid och kvalitet | Ja | Nej | Nej |
| `Input`, beräkningsshaders, `Graphics` (utom en överlagring av `DrawMeshInstanced`) | Ja | Nej | Nej |
| `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | Ja | Nej | Nej |
| API:erna Player, Prop, Portal, Networking och LocalPlayer | Ja | Ja | Endast medlemmar utan åtkomstkontroll (läsmetoderna och `Networking`) |
| Unity-medlemmar med åtkomstkontroll (nästan alla, däribland `transform.position`) | Ja | Ja, om åtkomstkontrollen tillåter anropet för det aktuella målet | Nej, anropen kastar undantag |
| Ägarkontext | `Any` | `Self` för spelaren som spawnade propen, `Other` för övriga spelare | `None` i den här builden |

Ett skript för en prop eller avatar kan kompileras och läsas in även om det innehåller ett anrop som bara fungerar i världar, men anropet får ingen effekt vid körning. Avatarer omfattas av striktare regler. I den aktuella spelbuilden kastar varje anrop från ett avatarskript till en medlem med åtkomstkontroll ett undantag. Det gäller alla Unity-medlemmar utom `Debug.Log*`, `Object.ToString` och `Object.GetHashCode`. Omkring 137 medlemmar med bindningar fungerar i avatarskript, främst läsmetoder i CVR. [Arkitektur](architecture.md) och [Behörigheter](permissions.md) beskriver reglerna närmare.

[Guide till propskript](/wasm/prop-scripting/) är en introduktion till vilka anrop props kan göra, hur skriptet siktar och gör stråltest från spelarens vy och hur klick läses av. Guiden beskriver även vilka anrop som saknar effekt utan att ge något felmeddelande.

## Förutsättningar för skriptarbete [#before-you-write-code]

Vissa Unity-medlemmar saknar bindningar. Anrop till sådana medlemmar orsakar inget byggfel, och det gör inte heller anrop till medlemmar som bara är tillgängliga i världar. Anropet loggar inget fel och returnerar `0`, `false`, en nollvektor eller ett handtag som har ett annat värde än `null` men ger fel första gången det används. Stödet för varje medlem behöver därför kontrolleras på dess sida i [Typreferensen](/wasm/api/types/) eller [Bindningsöversikten](/wasm/api/bindings-surface/) och mot dokumentationen för den aktuella innehållstypen, eftersom beteendet kan avvika från det vanliga i Unity. Tabellen tar upp det som skapare och AI-assistenter oftast missförstår.

| Fråga | Svar i den aktuella spelbuilden |
| --- | --- |
| Kan ett propskript läsa av musen eller tangentbordet? | `UnityEngine.Input` är bara tillgängligt i världar. För props finns `CVR.CVRInput`, där vänster musknapp i skrivbordsläge motsvarar `InteractRight` och höger musknapp `GripRight`. Se [CVR:s insignaler](/wasm/api/cvr-input/). |
| Utlöses `OnMouseDown` eller någon annan `OnMouse*`-händelse? | Händelserna utlöses inte för någon innehållstyp. Se [Händelser](/wasm/events/). |
| Kan ett propskript göra stråltest? | Ja, props har bindningar för alla fysiktest i `Physics`, även överlagringarna med `Ray` och `QueryTriggerInteraction`. Endast skrivning till `Physics.gravity` kräver en värld. |
| Varifrån kan ett propskript sikta? | Skriptet kan utgå från den skrivskyddade `Camera.main`, med `LocalPlayer.PlayerObject.GetViewPoint()` som reserv. |
| Vilka klienter kör koden för insignaler? | Varje klient kör skriptet, så det behöver begränsa avläsningen till klienten där `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`, vilket bara gäller spelaren som spawnade propen. |
| Kan ett propskript skapa objekt eller lägga till komponenter? | Nej, i props går `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` och texturkonstruktorerna till stubbar. Objekten och komponenterna behöver byggas in i propen så att skriptet kan aktivera och inaktivera dem vid behov. Små värdeobjekt som `new MaterialPropertyBlock()` och `new Keyframe(...)` går att skapa. Spelets kompatibilitetsimporter för Unity 2022 ger även props tillgång till `new PhysicMaterial()` och överlagringen av `new Texture2D(...)` med åtta argument. |
| Vilka anrop är tillgängliga för avatarskript? | Bara medlemmar utan åtkomstkontroll är tillgängliga. Dit hör CVR:s läsmetoder (`Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal` och läsmetoderna i `CharacterController`), `Networking`, `WasmUtils.GetOwnerContext` och `Debug.Log*`. I den aktuella spelbuilden kastar övriga anrop, däribland `transform.position` och `SetActive`, undantaget `WasmAccessDeniedException`. Eftersom `GetOwnerContext()` ger `None` och meddelanden från skriptkopian hos spelaren som bär avataren aldrig når andra klienter behöver logik för synliga effekter eller nätverkskommunikation ligga i en prop som är fäst vid avataren. Se [Visa och dölj tillbehör](/wasm/examples/avatar/accessory-toggle/). |
| Går det att använda `Rigidbody.velocity`? | Ja, i världar och props. Spelet registrerar kompatibilitetsimporter för Unity 2022 i båda länkarna, så namnen i CCK-modulen leder till motsvarande medlemmar i Unity 6. Med `velocity` läses och skrivs `linearVelocity`, medan `drag` och `angularDrag` motsvarar `linearDamping` respektive `angularDamping`. Samma typ av bindning finns för `Object.GetInstanceID`, `TMP_Text.enableWordWrapping`, `PhysicMaterial` och omkring 60 andra medlemmar. Vid skrivning måste målobjektet tillhöra det egna innehållet, vilket även gäller anrop till `GetInstanceID`. I avatarskript kastar anropen undantag, precis som andra anrop med åtkomstkontroll. Se [API:er som saknas](/wasm/api/not-exposed/#unity-2022-names). |
| Kan ett skript styra komponenten CVR Wheel Hub Controller? | CCK:s fordonskomponenter saknar WASM-bindningar och går därför inte att styra direkt. Alternativen är att styra komponenternas insignaler via en Animator-komponent, läsa av farten via komponenten CVR Parameter Stream eller styra `WheelCollider` direkt. Se [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller/#from-a-wasm-script). |
| Kan ett världsskript spara filer? | Ja, med `FileStorage` när användaren har godkänt `FileStorageApiAllowed`. I den aktuella spelbuilden krävs dessutom `FileStorageReadRawFiles` för att skapa en fil, ett problem som inte märks i Unity-redigerarens testläge eftersom det kör en nyare version av lagringskoden. Se [Fillagring](/wasm/file-storage/#differences-in-the-current-game-build). |
| Får spelare som ansluter senare nätverksmeddelanden som redan har skickats? | Nej, skriptet behöver begära det aktuella tillståndet från ägaren i `Start`. Se [Nätverk](/wasm/networking/). |

## Sidorna som ren text [#reading-these-pages-as-plain-text]

Varje sida finns även som Markdown på den vanliga adressen med tillägget `.md`, till exempel https://cvr.wiki/wasm/events.md eller https://cvr.wiki/wasm/prop-scripting.md. En begäran till den vanliga adressen med `Accept: text/markdown` ger samma version. https://cvr.wiki/llms.txt listar alla sidor, medan https://cvr.wiki/wasm/llms-full.txt och https://cvr.wiki/wasm/api/llms-full.txt samlar hela avsnitt i varsin fil. Textversionerna kan användas när ett verktyg bara återger en sammanfattning av den visade sidan eller utelämnar kodblocken.

## Avsnittets innehåll [#how-this-section-is-organized]

### Introduktion [#start-here]

[Introduktion till WASM](/wasm/quickstart/) visar hur ett "Hello, world!"-skript kan köras på fem minuter. För arbete med AI-verktyg finns [AI-stöd för WASM-skript](/wasm/ai-assisted-authoring/) och [Promptbyggaren](/wasm/prompt-builder/).

### Begrepp [#concepts]

| Sida | Innehåll |
| --- | --- |
| [API-konventioner](/wasm/api-conventions/) | API byggt kring metoder, med konventioner för namnrymder och namngivning. |
| [Arkitektur](/wasm/architecture/) | Kopplingen till Wasmtime, världslänkaren och proplänkaren samt en Store-instans per rotobjekt. |
| [Modulens livscykel](/wasm/runtime-lifecycle/) | Inläsning, instansiering, utskick av händelser och avveckling. |
| [Skriptarbete i WASM](/wasm/authoring/) | Underklasser till `WasmBehaviour`, hur händelser identifieras och användning av `CCKWasmProjectDescriptor`. |
| [Händelser](/wasm/events/) | Unity-händelser, fysikhändelser och spelhändelser. |
| [Behörigheter](/wasm/permissions/) | Uppdelning mellan världslänkaren och proplänkaren samt kontroller av ägare och åtkomstomfång. |
| [Världsbehörigheter](/wasm/world-permissions/) | Funktioner som kräver användarens godkännande (identitet, lagring och HTTP-domäner). |
| [Serialisering](/wasm/serialization/) | `[WasmSerialized]`, `[NonWasmSerialized]` och standardvärden. |
| [Begränsningar](/wasm/limits/) | Beräkningsbudget, skyddskontroller och kvoter. |
| [Omkoppling av Unity-händelser](/wasm/unity-events-rewiring/) | Kopplingen från `Button.onClick` till skriptet. |

Vid problem finns [Felsökning](/wasm/troubleshooting/), [Kompileringsfel och felsökning](/wasm/errors-and-debugging/) och [Skriptvalideraren](/wasm/validator/). För skapare med erfarenhet av VRChat finns även [Motsvarigheter till UdonSharp](/wasm/udonsharp-mapping/).

### Byggprocess [#build]

[Byggprocessen](/wasm/build-pipeline/) beskriver hur `WasmModule.csproj` genereras, hur steget `dotnet publish` fungerar och hur verktygen installeras vid behov.

### In- och utdata [#io]

[Nätverk](/wasm/networking/) beskriver `SendType`, paketering, budgetar och testmeddelanden, medan [Fillagring](/wasm/file-storage/) går igenom hur varje värld lagrar filer som nyckel-värdepar och vilka lagringskvoter som gäller.

### Prestanda [#performance]

[Prestanda](/wasm/performance/) beskriver vad det kostar att göra värdanrop, hur värden kan cachas och arbete samlas i omgångar samt hur antalet minnesallokeringar kan minskas.

### API-referens [#api-reference]

[API-översikten](/wasm/api/) är ingången till referensen.

| Sida | Innehåll |
| --- | --- |
| [Bindningsöversikten](/wasm/api/bindings-surface/) | Samtliga Unity-typer med bindning, med markering för de typer som bara fungerar i världar. |
| [CVR:s värdfunktioner](/wasm/api/cvr-bindings/) | Importmodulen `CVR` med `Player_fn_GetUserId_1` och övriga värdfunktioner. |
| [LocalPlayer.CharacterController](/wasm/api/character-controller/) | Rörelse och fysik för den lokala spelaren. |
| [Tillgängliga delar av UnityEngine](/wasm/api/unity-surface/) | Generering, uppdelning och skyddskontroll av Unity-bindningar. |
| [API:er som saknas](/wasm/api/not-exposed/) | Funktioner som sandlådan inte erbjuder och vilka alternativ som finns. |

### Exempel [#examples]

[Exempelöversikten](/wasm/examples/) samlar exempel för [avatarer](/wasm/examples/avatar/), [props](/wasm/examples/prop/) och [världar](/wasm/examples/world/) samt [porteringar från UdonSharp](/wasm/examples/ports/). Under [Exempel från communityn](/wasm/community-examples/) finns skript som andra skapare har skrivit.

## Källor [#reference-sources]

I spelets `WasmScripting` i `Assembly-CSharp.dll` finns den virtuella maskinen, bindningarna och skyddskontrollerna för värdens körmiljö. Till körmiljön hör också `ABI_RC.Systems.WasmScripting`, där kopplingen till innehållsinläsningen och sidan för behörigheter finns. De genererade Unity-bindningarna ligger under `WasmScripting.Bindings.*`.

I CCK kompileras koden för Unity-redigeraren och byggprocessen till `Assembly-CSharp-Editor.dll` (`WasmBuildProcessor`, `WasmBuildUtility`, `CCKWasmProjectDescriptorEditor`). CCK:s motsvarighet till körmiljön kompileras tillsammans med attribut, uppräkningstyper, stubbar och bindningar till `Assembly-CSharp.dll`, framför allt i namnrymderna `WasmScripting`, `WasmScripting.Bindings.*`, `WasmScripting.Enums` och `CVR`.

CCK levereras med Wasmtime i `Assets/CVR.CCK.Wasm/Wasmtime/`, där `CVR.Wasmtime.dll` ligger tillsammans med nativa körmiljöer för `win-x64` och `android-aarch64`.
