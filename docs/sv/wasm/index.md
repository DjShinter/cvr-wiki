---
title: WASM-skriptning
description: "WASM-skriptning i ChilloutVR: vad den är, vad världs-, prop- och avatarskript kan göra, vanliga missförstånd samt guider, API och exempel."
tags: [wasm, scripting]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "fee85c1e1a73"
---

Med WASM-skriptning går det att använda C#-skript i världar, props och avatarer. En `WasmBehaviour` skrivs ungefär som en `MonoBehaviour` i Unity. När innehållet byggs kompilerar CCK alla dess skript till en WebAssembly-modul som spelet kör i en sandlåda på varje klient som läser in innehållet.

Dokumentationen i detta avsnitt gäller CCK 4.0.3-Preview.2-WASM (WASM-modul 0.0.86) och spelbuilden public-scripting från 2027-01-01 (build 27823568).

> Status: WASM-innehåll går redan att köra på grenen public-scripting, som följer den stabila utgåvan, och på public-nightly. Den version av CCK som bygger WASM-innehållet testas fortfarande i en sluten grupp. Planen är att WASM ska ersätta Lua-skriptningen i CVR, och både API:et och verktygskedjan ändras fortfarande mellan CCK-utgåvorna.

## Skript för världar, props och avatarer [#world-prop-and-avatar-scripts]

| | Värld | Prop | Avatar |
| --- | --- | --- | --- |
| Maximal tid per enskilt anrop | 200 ms | 50 ms | 50 ms |
| Ändring av objekt i det egna innehållet | Ja | Ja | Nej, anropen kastar undantag i den aktuella spelbuilden |
| Läsning av andra objekt, spelare och props | Ja | Ja | Bara via CVR:s läsmetoder utan åtkomstkontroll |
| Skapande av objekt (`Instantiate`, `new GameObject`, `new Material`, Unitys `AddComponent`) | Ja | Nej | Nej |
| Tillägg av egna skriptklasser med `AddComponent<T>()` | Nej, anropet kastar ett undantag i den aktuella spelbuilden | Nej, anropet kastar ett undantag | Nej |
| Globala inställningar (rendering, fysik, tid, kvalitet), `Input`, beräkningsshaders | Ja | Nej | Nej |
| `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | Ja | Nej | Nej |
| `Player`, `Prop`, `Portal`, `Networking`, `LocalPlayer` | Ja | Ja | Bara de flesta läsmetoderna och `Networking` |
| `WasmUtils.GetOwnerContext()` | `Any` på varje klient | `Self` på klienten hos spelaren som spawnade propen, `Other` på övriga klienter | `None` |

Anrop som bara fungerar i världar går att kompilera och läsa in även från en prop eller avatar, men de får ingen effekt och returnerar ett standardvärde. För avatarskript gäller striktare regler. I den aktuella spelbuilden kastar alla medlemmar med åtkomstkontroll ett undantag vid anrop från avatarskript. Det gäller nästan alla Unity-medlemmar, även `transform.position` och `Time.deltaTime`. [Skriptens körning](architecture.md) och [Skriptets åtkomst](permissions.md) beskriver reglerna.

[Guide till propskript](/wasm/prop-scripting/) ger en introduktion till vilka anrop props kan göra, hur skript siktar och gör stråltest från spelarens vy, hur musklick läses av och vilka anrop som saknar effekt utan att ge något felmeddelande.

## Förutsättningar för skriptarbete [#before-you-write-code]

Alla Unity-medlemmar är inte tillgängliga, vilket ger upphov till två typer av fel. Om en medlem saknas i CCK-modulen misslyckas bygget, oftast med `CS1061`, `CS0117`, `CS0103` eller `CS0246`. En medlem som går att kompilera men inte fungerar med den aktuella innehållstypen, som ett anrop från en prop till en funktion som bara finns tillgänglig för världar, ger inget felmeddelande. Anropet returnerar `0`, `false`, en nollvektor, `null` eller en objektreferens som inte är `null` men orsakar fel första gången den används. Inget av detta loggas som ett fel. Kontrollera varje medlem på dess sida i [Typreferensen](/wasm/api/types/) eller [Bindningsöversikten](/wasm/api/bindings-surface/) innan den används. Tabellen tar upp det som skapare och AI-assistenter oftast missförstår.

| Fråga | Svar i den aktuella spelbuilden |
| --- | --- |
| Kan ett propskript läsa av musen eller tangentbordet? | `UnityEngine.Input` är bara tillgängligt i världar. Använd `CVR.CVRInput`. I skrivbordsläge motsvarar vänster musknapp `InteractRight` och höger musknapp `GripRight`. Se [CVR:s insignaler](/wasm/api/cvr-input/). |
| Utlöses `OnMouseDown` och övriga `OnMouse*`-händelser? | Nej, de utlöses inte för någon innehållstyp. Se [Händelser](/wasm/events/#mouse-events). |
| Kan ett propskript göra stråltest? | Ja. Props har bindningar för alla fysiktest i `Physics`, även överlagringarna med `Ray` och `QueryTriggerInteraction`. Endast skrivning till `Physics.gravity` kräver en värld. |
| Varifrån kan ett propskript sikta? | Från den skrivskyddade `Camera.main` eller, som reserv, från `LocalPlayer.PlayerObject.GetViewPoint()`. |
| Vilka klienter kör koden för insignaler? | Varje klient som kör skriptet, vilket i en värld innebär alla klienter och för en prop de klienter vars innehållsfilter Scripts tillåter skriptet. I en prop behöver avläsningen begränsas till `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`, vilket bara gäller spelaren som spawnade propen. I en värld ger `GetOwnerContext()` värdet `Any` på alla klienter, så låt varje klient läsa av den lokala spelarens insignaler och skicka nödvändiga data till övriga klienter. |
| Kan ett propskript skapa objekt eller lägga till komponenter? | Unity-objekt kan inte skapas. `Instantiate`, `AddComponent` för Unity-komponenter, `new GameObject()`, `new Material(...)`, `new Mesh()` och texturkonstruktorerna får ingen effekt på props. Bygg in allt i propen och aktivera eller inaktivera objekten vid behov. Små värdeobjekt som `new MaterialPropertyBlock()` och `new Keyframe(...)` fungerar, liksom `new PhysicMaterial()` och överlagringen av `new Texture2D(...)` med åtta argument. Tillägg av en egen skriptklass med `AddComponent<T>()` kastar också ett undantag i den aktuella spelbuilden (det fungerar bara i CCK:s testläge i redigeraren). Lägg därför skriptet på objektet i Unity, inaktivera det vid behov och aktivera det med `enabled`. |
| Vilka anrop är tillgängliga för avatarskript? | Bara medlemmar utan åtkomstkontroll, däribland CVR:s läsmetoder (`Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal` och läsmetoderna i `CharacterController`), `Networking`, `WasmUtils.GetOwnerContext` och `Debug.Log*`. Alla övriga anrop kastar undantag, inklusive `transform.position`, `SetActive`, `Time.deltaTime` och `Player.GetUsername()`. Lägg logik för synliga effekter eller nätverkskommunikation i en prop som är fäst vid avataren. Se [Avatarskript](/wasm/permissions/#avatar-scripts) och [Visa och dölj tillbehör](/wasm/examples/avatar/accessory-toggle/). |
| Går det att fånga `WasmAccessDeniedException`? | Nej. Alla fel från spelet når skriptet som `WasmScripting.WasmRemoteException` med spelets felmeddelande. Fånga `Exception` och läs meddelandet. Se [Undantag i skriptet](/wasm/architecture/#when-your-script-throws). |
| Bevarar `[WasmSerialized]` ett värde mellan sessioner? | Nej. Attributet överför bara värdet från redigeraren till builden. Inga ändringar som skriptet gör vid körning sparas. En värld kan spara data med `FileStorage`. Se [Serialisering](/wasm/serialization/). |
| Fungerar `Rigidbody.velocity`? | Ja, i världar och props under namnet från Unity 2022. Använd `velocity`, `drag` och `angularDrag`. CCK-modulen saknar namnen från Unity 6, `linearVelocity`, `linearDamping` och `angularDamping`, som därför ger kompileringsfelet `CS1061`. Spelet kopplar de gamla namnen till motsvarande medlemmar i Unity 6. Samma sak gäller `Object.GetInstanceID`, `TMP_Text.enableWordWrapping`, `PhysicMaterial` och omkring 60 andra medlemmar. Liksom för alla skrivmetoder måste målobjektet tillhöra det egna innehållet vid skrivning. Se [API:er som saknas](/wasm/api/not-exposed/#unity-2022-names). |
| Kan ett skript styra en CVR Wheel Hub Controller? | Inte direkt, eftersom CCK:s fordonskomponenter saknar WASM-bindningar. Styr komponenternas insignaler via en Animator-komponent, läs av farten via komponenten CVR Parameter Stream eller styr `WheelCollider` direkt. Se [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller/#from-a-wasm-script). |
| Kan ett propskript ändra en `AudioSource`-komponents `priority` eller `spatialize`? | Nej. Båda skrivmetoderna är bara tillgängliga i världar och får ingen effekt i props, men värdena går att läsa. `SetSpatializerFloat` saknar effekt för alla innehållstyper och returnerar `false`. Anpassa propens ljud med `spatialBlend`, `spread`, `minDistance` och `maxDistance`. Se [API:er som saknas](/wasm/api/not-exposed/#in-the-module-but-not-callable). |
| Kan ett världsskript spara filer? | Ja, med `FileStorage` när spelaren har godkänt `FileStorageApiAllowed`. I den aktuella spelbuilden krävs dessutom `FileStorageReadRawFiles` för att skapa en fil. Problemet märks inte i redigerarens testläge, som kör en nyare version av lagringskoden. Se [Fillagring](/wasm/file-storage/#differences-in-the-current-game-build). |
| Får spelare som ansluter senare tidigare nätverksmeddelanden? | Nej. Begär det aktuella tillståndet från klienten med skrivrätt i `Start`. Se [Nätverk](/wasm/networking/). |

## Sidorna som ren text [#reading-these-pages-as-plain-text]

Varje sida finns också som Markdown på den vanliga adressen med tillägget `.md`, till exempel https://cvr.wiki/wasm/events.md eller https://cvr.wiki/wasm/prop-scripting.md. En begäran till den vanliga adressen med `Accept: text/markdown` returnerar samma version. https://cvr.wiki/llms.txt listar alla sidor, medan https://cvr.wiki/wasm/llms-full.txt och https://cvr.wiki/wasm/api/llms-full.txt samlar hela avsnitt i varsin fil. Textversionerna är användbara när ett verktyg bara återger en sammanfattning av den visade sidan eller utelämnar kodblocken.

## Avsnittets innehåll [#how-this-section-is-organized]

### Introduktion [#start-here]

[Introduktion till WASM](/wasm/quickstart/) visar hur ett "Hello, world!"-skript kan köras på några minuter. För arbete med AI-verktyg finns [AI-stöd för WASM-skript](/wasm/ai-assisted-authoring/) och [Promptbyggaren](/wasm/prompt-builder/).

### Begrepp [#concepts]

| Sida | Innehåll |
| --- | --- |
| [API-konventioner](/wasm/api-conventions/) | Get- och Set-metoder, namnrymder att importera, listor som är kopior och medlemmar som bytt namn. |
| [Skriptens körning](/wasm/architecture/) | En modul per innehållsobjekt, objektreferenser, beräkningsbudget och undantag. |
| [Modulens livscykel](/wasm/runtime-lifecycle/) | Inläsningsordning, bildrutehändelser, vilka klienter som kör skriptet, borttagning och ominläsning. |
| [Skriptarbete i WASM](/wasm/authoring/) | Regler för skriptklasser, samverkan mellan skript och kompileringssymboler. |
| [Händelser](/wasm/events/) | Alla händelser med signatur, tidpunkt och vilka klienter de utlöses på. |
| [Skriptets åtkomst](/wasm/permissions/) | Det egna innehållet, anropet som bara ägaren kan göra, nekade anrop och begränsningar för avatarer. |
| [Världsbehörigheter](/wasm/world-permissions/) | Behörighetsförfrågan där spelare godkänner åtkomst till användar-ID:n, fillagring och webbförfrågningar. |
| [Serialisering](/wasm/serialization/) | Vilka värden från Inspector som överförs till skriptets fält, vilka typer som stöds och UnityEvent-fält. |
| [Begränsningar](/wasm/limits/) | Beräkningsbudget, skyddskontroller och kvoter. |
| [Skriptanrop från Unity-händelser](/wasm/unity-events-rewiring/) | Anrop till skriptmetoder från knappar, kryssrutor, reglage och CVR Interactables. |

Vid problem finns [Felsökning](/wasm/troubleshooting/), [Kompileringsfel och felsökning](/wasm/errors-and-debugging/) och [Skriptvalideraren](/wasm/validator/). För skapare med erfarenhet av VRChat finns [Motsvarigheter till UdonSharp](/wasm/udonsharp-mapping/).

### Byggprocess [#build]

[Byggprocessen](/wasm/build-pipeline/) beskriver vad som händer när Build & Test eller Build & Upload används, vad som installeras vid det första bygget, hur byggfel läses av och vilka inställningar som finns i projektbeskrivaren.

### In- och utdata [#io]

[Nätverk](/wasm/networking/) beskriver `SendType`, paketering, budgetar och testmeddelanden, medan [Fillagring](/wasm/file-storage/) går igenom världarnas separata fillagring och tillhörande lagringskvoter.

### Prestanda [#performance]

[Prestanda](/wasm/performance/) beskriver vad det kostar att göra anrop till spelet, hur värden kan cachas, hur arbete kan samlas i omgångar och hur antalet minnesallokeringar kan minskas.

### API-referens [#api-reference]

[API-översikten](/wasm/api/) är ingången till referensen.

| Sida | Innehåll |
| --- | --- |
| [Bindningsöversikten](/wasm/api/bindings-surface/) | Alla Unity-typer med bindning, med markering för de typer som bara fungerar i världar. |
| [CVR-API](/wasm/api/cvr-bindings/) | Alla anrop i CVR-API:et med uppgift om innehållstyperna där de fungerar och vilka åtkomstregler som gäller. |
| [LocalPlayer.CharacterController](/wasm/api/character-controller/) | Rörelse och fysik för den lokala spelaren. |
| [Tillgängliga delar av UnityEngine](/wasm/api/unity-surface/) | Vilka Unity-medlemmar som har bindning och vilka som bara fungerar i världar. |
| [API:er som saknas](/wasm/api/not-exposed/) | Funktioner som sandlådan inte erbjuder och vilka alternativ som finns. |

### Exempel [#examples]

[Exempelöversikten](/wasm/examples/) samlar exempel per kontext för [avatarer](/wasm/examples/avatar/), [props](/wasm/examples/prop/) och [världar](/wasm/examples/world/) samt [porteringar från UdonSharp](/wasm/examples/ports/). Under [Exempel från communityn](/wasm/community-examples/) finns skript som andra skapare har skrivit.
