---
title: Skriptens körning
description: "Körmiljön för WASM-skript i ChilloutVR, vad skripten delar, varför objektreferenser är handtag, tidsbudgeten per anrop och undantag."
tags: [wasm, architecture]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "a2be016b7f87"
---

När en värld, prop eller avatar byggs kompilerar CCK alla dess skript till en gemensam WebAssembly-modul som spelet kör i en sandlåda vid sidan av innehållet. Här beskrivs vad skripten delar, vad de har åtkomst till, varför objektreferenser fungerar lite annorlunda än i vanlig Unity, hur lång tid ett anrop får ta och vad spelet gör när skript kastar undantag.

## En modul per innehåll [#one-module-per-content]

Varje inläst exemplar av en värld, prop eller avatar får en egen körande kopia av sin modul.

| Innehåll | Körande kopior |
| --- | --- |
| Värld | En på varje klient så länge världen är inläst. |
| Prop | En för varje spawnad prop, på varje klient som läser in propen och tillåter att dess skript körs. Två exemplar av samma prop delar ingenting. |
| Avatar | En för varje spelare som bär avataren, på varje klient som läser in spelarens avatar och tillåter att dess skript körs. |

Alla skript inom ett och samma innehåll delar modul. De kan hålla referenser till varandra i fält, hitta varandra med `GetComponent<T>()`, anropa varandras publika metoder och dela `static`-fält. Sådana anrop stannar inom modulen och kostar därför inte mer än andra C#-anrop. Skript som tillhör olika innehåll kommer inte åt varandra. En prop kan alltså inte anropa ett världsskript, och `GetComponent<T>()` med en skripttyp hittar bara skript i det egna innehållet.

Spelarens innehållsfilter Scripts avgör om en avatars eller props skript över huvud taget körs på spelarens klient. Som standard kör klienten bara skript för spelarens och vännernas avatarer och props (se [Klienter som kör skriptet](runtime-lifecycle.md#who-runs-your-code)). Världsskript körs alltid.

Eftersom varje klient kör sin egen kopia körs `Start` en gång per klient, slumptalen varierar mellan klienterna och ändringar av fält påverkar bara den klient där koden kördes. Avgör vilken klient som har skrivrätt (se [Modulens livscykel](runtime-lifecycle.md#who-runs-your-code)) och använd [Nätverk](networking.md) för att meddela de andra.

## Skriptets åtkomst [#what-a-script-can-reach]

Tre regler avgör om ett anrop fungerar.

Innehållstypen avgör vilket API som finns tillgängligt. Världsskript får tillgång till hela API:t. Prop- och avatarskript får en mindre uppsättning som saknar möjligheten att skapa objekt, ändra globala inställningar, läsa insignaler och använda världstjänsterna som anges nedan. Anrop till dessa delar från en prop eller avatar går att kompilera och läsa in men får ingen effekt.

Reglerna för ägarskap avgör vilka objekt skriptet får ändra. De flesta läsmetoder fungerar på alla objekt som skriptet kan få en referens till, men skrivmetoder och metoder som ändrar något fungerar bara på objekt i skriptets eget innehåll. [Skriptets åtkomst](permissions.md) beskriver regeln och det undantag som kastas när regeln överträds.

Avatarskript är ett specialfall i den aktuella spelbuilden. Varje medlem som kontrollerar ägarskap kastar ett undantag där, vilket gäller nästan varje Unity-medlem. Se [Avatarskript](permissions.md#avatar-scripts).

### Anrop enbart för världsskript [#what-only-world-scripts-can-call]

| Grupp | Medlemmar |
| --- | --- |
| Insignaler och GPU-arbete | `Input`, `Graphics` (props behåller överlagringen av `Graphics.DrawMeshInstanced` med tolv argument som slutar med `Camera`, `LightProbeUsage` och `LightProbeProxyVolume`), `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`. |
| Skapande av objekt | `Object.Instantiate`, `GameObject.AddComponent` för Unity-komponenter samt konstruktorer som `new GameObject`, `new Material`, `new Mesh`, `new RenderTexture`, de flesta överlagringar av `new Texture2D`, `RenderTexture.GetTemporary`, `Sprite.Create`, `AudioClip.Create`. |
| Globala inställningar | Skrivmetoderna i `RenderSettings`, `Shader.SetGlobal*`, `Physics.gravity`, `Physics2D.gravity`, `Time.timeScale`, skugginställningarna i `QualitySettings`, `Random.InitState`, NavMesh-data och länkar, `NavMeshSurface.BuildNavMesh`. |
| Rendering på begäran | `Camera.Render` och dess varianter, kommandobuffertar för kameror, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels`, `GraphicsBuffer.SetData` och `GetData`. |
| CVR-tjänster | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage`. |

Försök att lägga till ett eget skript med `gameObject.AddComponent<MyScript>()` kastar ett undantag i världs- och propskript i den aktuella spelbuilden. Loggen visar `WasmUtils_fn_AddWasmBehaviour_1 threw NullReferenceException, dispatching to the wasm module to handle.` Lägg skriptet på objektet i Unity, inaktiverat vid behov, och aktivera det från koden. I [Bindningsöversikten](api/bindings-surface.mdx) finns uppgifter om varje typ.

Ett anrop som bara fungerar i världsskript returnerar i en prop eller avatar ett standardvärde som `0`, `false`, en nollvektor eller `null`. Om anropet returnerar ett objekt blir resultatet en objektreferens som inte är `null` men inte pekar på något användbart objekt. Det första anropet på referensen misslyckas eller påverkar fel objekt. Uteslut sådana anrop ur prop- och avatarbuilds med `#if CVR_SCRIPTING_CONTEXT_WORLD` (se [Skriptarbete i WASM](authoring.md#compile-defines)) i stället för att kontrollera resultatet.

## Objektreferenser som handtag [#object-references-are-handles]

Ett `GameObject`, `Transform`, `Player` eller annat spelobjekt i skriptet representeras av ett litet handtag som spelet slår upp vid varje anrop. Det får tre konsekvenser.

`obj == null` och `if (obj)` frågar spelet om objektet fortfarande finns. När objektet har förstörts blir alltså `obj == null` sant och `if (obj)` falskt, precis som i Unity. `obj is null`, `obj?.Member` och `obj ?? other` kontrollerar bara C#-referensen och upptäcker inte att objektet har förstörts. Varje `== null` på ett spelobjekt innebär ett anrop till spelet, så undvik att göra tusentals sådana kontroller per bildruta.

Två referenser till samma objekt jämförs som lika med `==`, även om de hämtats genom olika anrop. `ReferenceEquals` fungerar inte för den jämförelsen.

Ett handtag har bara en betydelse i den körande modul som tog emot det. Spara det inte med `FileStorage` och skicka inte dess värde i ett nätverksmeddelande. En annan klient, eller samma klient efter en ny inläsning, har andra handtag. Skicka i stället ett stabilt värde, till exempel `player.GetNetworkId()`, ett barnobjekts index eller ett index i ett arrayfält.

Följande prop- eller världsskript behåller en `Player`-referens medan det körs och skickar bara spelarens nätverks-ID.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class LastPresser : WasmBehaviour
{
    public GameObject marker;    // a child of this prop or world
    private Player lastPresser;  // fine to keep while the module runs

    [ExternallyVisible]
    public void Press()
    {
        lastPresser = LocalPlayer.PlayerObject;

        // Send a stable id, never the Player or GameObject reference itself.
        BufferWriter writer = new BufferWriter();
        writer.Write(lastPresser.GetNetworkId());
        Networking.SendMessage(writer, null, SendType.Reliable);
    }

    void Update()
    {
        // == null asks the game, so it is also true once the object is destroyed.
        if (marker == null) return;
        marker.SetActive(lastPresser != null);
    }
}
```

## En tråd med ett anrop i taget [#one-thread-one-call-at-a-time]

Spelet anropar modulen från Unitys huvudtråd, ett anrop i taget, och modulen saknar egna trådar. Det behövs aldrig några trådlås, men ett pågående anrop kan heller inte vänta. `StartCoroutine`, `Invoke` och `InvokeRepeating` finns inte och ger kompileringsfel. En `async`-metod som behöver vänta vid ett `await` kan inte återupptas senare, eftersom spelet bara kör modulen när det skickar en händelse. Fördela i stället arbetet över flera bildrutor från `Update` med egna tidtagare.

Varje anrop till en medlem med bindning kontrollerar att det körs på huvudtråden och kastar annars `InvalidOperationException` med meddelandet `<member> must be called from the main thread.` Det här felet uppstår inte vid vanlig händelsehantering.

## Tidsbudget [#the-time-budget]

Varje anrop till modulen, exempelvis ett `Update` för alla skript eller en utlösarhändelse, har en tidsgräns. Gränsen bestäms av en tidspott som fylls på efter hand.

| | Värld | Prop eller avatar |
| --- | --- | --- |
| Längsta enskilda anrop | 200 ms | 50 ms |
| Kortaste tidsgräns när potten är förbrukad | 10 ms | 2 ms |
| Påfyllning av tidspotten | 200 ms per sekund | 50 ms per sekund |
| Tidspottens storlek | 10 s | 0,5 s |

Ett världsskript kan alltså i genomsnitt använda 20 % av den verkliga tiden och ett prop- eller avatarskript 5 %. Innan innehållets första bildruta har körts får ett anrop använda hela tidspotten, så inläsningen och de första `Start`-anropen får mer tid. Tiden mäts från det att spelet anropar modulen tills anropet återvänder, vilket innebär att tiden i anrop till spelet också räknas. Se [Begränsningar](limits.md#compute-budget) för detaljer.

När ett anrop överskrider tidsgränsen avbryter spelet det omedelbart. Ingen kod efter den punkten körs, varken `catch` eller `finally`, och skript som ännu inte hunnit köras i det anropet går miste om det. Spelet loggar ett `TrapException` och fortsätter att skicka händelser. En modul som avbrutits mitt i ett skript kan dock inte återhämta sig. Varje efterföljande anrop till innehållet misslyckas direkt med ytterligare ett `TrapException`, så inget av dess skript körs igen förrän innehållet läses in på nytt. Tidsgränsen är alltså absolut och följden är mer än en utebliven bildruta. Om gränsen nås medan spelet skapar skripten och tilldelar deras värden från Inspector slutar det även att skicka händelser (se nedan).

## Undantag i skript [#when-your-script-throws]

Vad som händer med ett undantag som inte fångas beror på var det kastas.

| Plats | Följd |
| --- | --- |
| En enskild händelse som `Start`, `OnTriggerEnter` eller en metod som anropas av en knapp | Anropet avslutas, modulen loggar undantaget som ett fel och skriptet fortsätter att köras. |
| En bildrutehändelse som `Update`, `LateUpdate`, `FixedUpdate` eller en `Post`-händelse, eller en händelse som skickas till alla skript samtidigt, som `OnPlayerJoined`, `OnPropSpawned` eller `OnInputReady` | Anropet avslutas för alla skript samtidigt. Skript som ännu inte hunnit köras går miste om händelsen under den aktuella bildrutan (se [Körordning](events.md#execution-order)). Alla körs igen vid nästa tillfälle. |
| En konstruktor, en fältinitierare eller `OnAfterDeserialize` | Hela modulen stannar. Loggen visar `WasmVM threw a trap exception:` och inget skript i innehållet får fler händelser förrän innehållet läses in på nytt. |

Skriptkomponenterna förblir aktiverade i alla tre fallen och inget visas för spelarna. Använd `try` och `catch` kring kod som kan kasta undantag, håll konstruktorer och fältinitierare enkla och gör själva initieringsarbetet i `Awake` eller `Start`.

När ett anrop till spelet misslyckas, exempelvis vid skrivning till ett objekt som inte tillhör det egna innehållet, loggar spelet `<member> threw <ExceptionType>, dispatching to the wasm module to handle.` och kastar sedan ett undantag i skriptet. I den aktuella spelbuilden är undantaget alltid ett `WasmScripting.WasmRemoteException` oavsett vilket undantag spelet kastade, så `catch (WasmAccessDeniedException)` kan aldrig fånga det. Koden går inte ens att kompilera eftersom klassen inte finns i namnrymden `WasmScripting` i WASM-builden. CCK-builden misslyckas därför med `CS0246`. `WasmRemoteException` finns bara i modulen, så Unitys egen kompilering misslyckas om typen anges. Fånga `Exception` och läs meddelandet från spelet, till exempel `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` I en Debug-build når varje undantag i ett `try`-block motsvarande `catch` omslutet av ett annat undantag (se [Byggprocessen](build-pipeline.md#debug-and-release-builds)). Läs därför `e.GetBaseException()`, som ger samma undantag i båda bygglägena.

```csharp
using System;
using UnityEngine;
using WasmScripting;

public partial class SafeCall : WasmBehaviour
{
    public Transform target;

    void Start()
    {
        try
        {
            target.position += Vector3.up;
        }
        catch (Exception e)
        {
            // The same exception in Debug and Release builds.
            Exception cause = e.GetBaseException();
            Debug.LogWarning("[SafeCall] could not move " + target.name + ": " + cause.Message);
        }
    }
}
```

Anropa `CVR.CVRUtils.CrashVM()` för att avsiktligt stoppa modulen. Spelet loggar `Purposely crashing the WasmVM.` och skickar inga fler händelser till innehållet. Klassen finns bara i modulen och saknas i Unity-redigeraren, så lägg anropet inuti `#if CVR_SCRIPTING_ENVIRONMENT`.

## Avstängd reflektion [#reflection-is-off]

CCK bygger modulen utan metadata för reflektion så att modulen blir liten. Kod som slår upp typer eller medlemmar efter namn vid körning, som `Type.GetType`, `GetMethod` eller `Activator.CreateInstance`, fungerar därför inte. Använd i stället `switch` eller en tabell med delegater, eller aktivera Enable Reflection på projektbeskrivaren och räkna då med en betydligt större modul (se [Byggprocessen](build-pipeline.md#project-descriptor)).

## Vidare läsning [#related]

[Modulens livscykel](runtime-lifecycle.md) beskriver när varje del av skriptet körs, [Skriptets åtkomst](permissions.md) förklarar reglerna för ägarskap, [Händelser](events.md) listar alla händelser som skript kan ta emot och [Begränsningar](limits.md) anger gränsvärden för tid, lagring och nätverk.
