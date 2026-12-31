---
title: Begränsningar
description: "Tilldelad körtid, minne, lagring och bandbredd för WASM-skript i ChilloutVR, följder vid överskridande och vilka Unity-anrop som begränsas eller nekas."
tags: [wasm, limits]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "10ec856e43ee"
---

Alla skript omfattas av ett antal begränsningar. Varje skriptanrop får en tilldelad körtid, Unity-anrop som medför större risker omfattas av skyddskontroller, varje värld har en lagringskvot och varje innehållsobjekt har en nätverksbudget. Här beskrivs gränsvärdena, vad som händer när de överskrids och hur skript kan hålla sig inom gränserna.

## Beräkningsbudget [#compute-budget]

Varje inläst kopia av innehållet (världen, varje spawnad prop och varje avatar) har en tidspott som delas av alla dess skriptkomponenter. Varje skriptanrop belastar potten, oavsett om det gäller ett `Update`, ett fysikåteranrop, en spelarhändelse eller ett mottaget meddelande. Hela den faktiska tiden från det att skriptkoden börjar köras tills den returnerar räknas in, inklusive tiden för anrop till Unity och CVR.

| Inställning | Värld | Prop eller avatar |
| --- | --- | --- |
| Full tidspott | 10000 ms | 500 ms |
| Påfyllningstakt | 200 ms per sekund | 50 ms per sekund |
| Minsta tilldelade tid per anrop | 10 ms | 2 ms |
| Längsta tillåtna körtid per anrop | 200 ms | 50 ms |

Inför varje anrop fylls potten på i proportion till tiden som gått sedan förra anropet, upp till pottens kapacitet. Anropet får sedan pågå så länge tiden i potten räcker, med den kortaste tiden som nedre gräns och den längsta som övre gräns. Efteråt dras den förbrukade tiden från potten. I praktiken kan ett världsskript använda ungefär 200 ms beräkningstid per sekund i realtid (20 %), medan ett propskript eller avatarskript kan använda ungefär 50 ms (5 %). Vid högre förbrukning töms potten och varje efterföljande anrop får bara den kortaste tiden.

Den första bildrutan är ett undantag. Fram till dess att innehållets första fysikbildruta har körts får ett anrop använda hela potten utan övre gräns per anrop. Det innebär att skapandet av skriptkomponenterna, återställningen av deras fältvärden och den första omgången händelser kan ta upp till 10 s i en värld eller 0,5 s i en prop eller avatar.

### Följder när ett anrop överskrider tidsgränsen [#what-a-call-that-runs-over-does]

Spelet avbryter anropet där det befinner sig och loggen visar ett `TrapException`. Vad som händer därefter beror på när avbrottet inträffade.

| Tidpunkt | Följd |
| --- | --- |
| Medan skriptkomponenterna skapas och deras sparade fältvärden återställs | Loggen visar `WasmVM threw a trap exception:` med orsaken. Innehållets skript markeras som kraschade och ingen skriptkomponent i innehållet får fler händelser. |
| Under en senare händelse | Loggen visar ett `TrapException`. Spelet fortsätter att anropa innehållet, men en modul som avbrutits mitt i skriptkoden återhämtar sig inte. Varje efterföljande anrop till innehållet misslyckas omedelbart med ännu ett `TrapException`, så inget av dess skript körs igen förrän innehållet läses in på nytt. Det som det avbrutna anropet höll på att uppdatera förblir ofullständigt uppdaterat. |

Ett ohanterat undantag i skriptkoden får andra följder. Spelet fångar undantaget när händelsen avslutas, loggar det och fortsätter (se [Kompileringsfel och felsökning](errors-and-debugging.md#exceptions-in-your-script)). För att avsiktligt stoppa innehållets skript kan `CVRUtils.CrashVM()` från namnrymden `CVR` anropas. Loggen visar `Purposely crashing the WasmVM.` och ingen skriptkomponent i innehållet får fler händelser. `CVRUtils` finns bara i WASM-builden och saknas i den CCK-version av API:t som Unity kompilerar skripten mot. Anropet behöver därför ligga innanför `#if CVR_SCRIPTING_ENVIRONMENT` enligt följande:

```csharp
using CVR;
using WasmScripting;

public partial class CrashOnPurpose : WasmBehaviour
{
    [ExternallyVisible]
    public void StopScripts()
    {
#if CVR_SCRIPTING_ENVIRONMENT
        CVRUtils.CrashVM(); // exists only in the WASM build, not in the CCK copy Unity compiles
#endif
    }
}
```

### Fysikens uppdateringsfrekvens [#physics-rate]

`FixedUpdate` körs med en annan frekvens än Unitys vanliga 50 steg per sekund. Spelet ställer in `Time.fixedDeltaTime` utifrån headsetets uppdateringsfrekvens i VR och bildfrekvensgränsen i skrivbordsläge (144 om det saknas en gräns). Frekvensen ligger mellan 30 och 144 steg per sekund och sänks stegvis när bildrutorna tar längre tid. Den varierar mellan spelare och kan ändras medan spelet körs, så skriptet behöver läsa `Time.fixedDeltaTime` för att få det aktuella värdet.

## Trådar och minne [#threads-and-memory]

Skript körs i en enda tråd. Det finns inga arbetstrådar och `async`-kod fortsätter i samma tråd, så `await` ger ingen parallell körning.

Spelet sätter ingen egen minnesgräns för ett skript. Minnet som skriptet allokerar lämnas inte tillbaka så länge innehållet är inläst, även om skräpinsamlaren frigör det inom skriptet. En stor array som allokeras en gång håller därför kvar minnet under hela sessionen.

## Skyddskontroller [#guards]

Spelet kontrollerar argumenten till vissa Unity-anrop som kan påverka spelet eller annat innehåll negativt. Ett avvisat anrop kastar ett undantag i skriptet med något av meddelandena nedan. Loggen anger `InvalidOperationException` (se [Undantag i skriptet](errors-and-debugging.md#exceptions-in-your-script) för hur undantaget fångas). När ett värde begränsas ändras det utan att något fel rapporteras. De flesta av dessa anrop är ändå bara tillgängliga i världsskript.

| Anrop | Gräns | Meddelande vid avvisat anrop |
| --- | --- | --- |
| Skapande av texturer och renderingstexturer | Högst 16384 pixlar per sida och 1 GiB per textur | `Texture dimensions are out of range: ...`, `Texture size is too large to be constructed at runtime: ...` eller `RenderTexture size is too large: ...` |
| Skapande av texturer med `createUninitialized: true` | Avvisas | `Uninitialized texture creation is not allowed (uninitialized GPU memory may hold stale data).` |
| `Shader.SetGlobal*` | Bara ID:n som `Shader.PropertyToID` returnerat för namn som börjar med `_CCK`, `_AudioTexture` eller `_Udon` | `Global shader properties must use an id returned by Shader.PropertyToID for a name starting with _CCK/_AudioTexture/_Udon.` |
| Inställning av `Physics.gravity` eller `Physics2D.gravity` | Beloppet får vara högst 1000 och måste vara ändligt | `Physics.gravity magnitude is capped at 1000.` (eller `Physics2D`) |
| `QualitySettings.shadowDistance`, `shadowCascade2Split`, `shadowCascade4Split`, områdeskostnader för NavMesh och `NavMesh.avoidancePredictionTime` | Värdena måste vara ändliga. Skuggavståndet begränsas till 0 till 10000, kaskadgränserna till 0 till 1 och prediktionstiden till 0 till 60 | `<setting> must be a finite number.` |
| `Physics2D.SetLayerCollisionMask`, `NavMesh.SetAreaCost` | Lager- eller områdesindex från 0 till 31 | `Layer index must be 0..31.` eller `Area index must be 0..31.` |
| `NavMesh.RemoveSettings` | Bara agentinställningar som världens skript har skapat | `Only agent settings created by this world's scripts can be removed.` |
| `Light.cullingMask` | Lager 13 till 15 tas alltid bort från masken | Inget, värdet ändras |
| `AudioClip.Create` | 1 till 8 kanaler, 1000 till 192000 Hz, minst ett sampel och högst 48 000 000 som produkt av antalet sampel och antalet kanaler | `AudioClip.Create: invalid length/channels/frequency.` eller `AudioClip.Create: clip is too large to be created at runtime.` |

Ljudkällor som ett skript lägger till med `AddComponent` leds genom spelets mixer för världsljudeffekter. Ljud från `AudioSource.PlayClipAtPoint` räknas som världsljud i ett världsskript och annars som propljud.

När världen tas ur minnet återställer spelet de globala ändringar som världsskripten gjort. `Time.timeScale` återgår till 1, gravitationen till `(0, -9.81, 0)` och 2D-lagrens kollisionsmasker och skugginställningarna till sina standardvärden. Globala shaderegenskaper som skriptet skrivit återställs, tillfälliga renderingstexturer som det behållit frigörs och NavMesh-data, länkar och agentinställningar som skriptet skapat tas bort.

## Fillagring [#file-storage]

Den fullständiga API-beskrivningen finns i [Fillagring](file-storage.md).

| Gräns | Värde |
| --- | --- |
| Kvot | Enligt spelarens val på behörighetssidan. Kvoten är 4 MB om spelaren godkänt det föreslagna standardvärdet i begäran och 0 om spelaren aldrig svarat. Varje sparad fil belastar kvoten med storleken på filens data plus 129 byte samt filnamnets storlek. En skrivning som överskrider kvoten kastar ett undantag utan att skriva något. |
| Filer | 1000 per värld, inklusive spelets egen indexfil. |
| Filnamn | Högst 100 tecken, endast ASCII och utan tecken som Windows förbjuder i filnamn. |
| Innehållstyper | Bara världsskript, efter att spelaren godkänt File Storage. För att skapa en fil i den aktuella spelbuilden krävs även Read User Files. |

## Nätverk [#networking]

I [Nätverk](networking.md) beskrivs hur gränsvärdena används vid köhantering och paketering. Varje inläst kopia av innehållet har en egen budget.

| Gräns | Värde | Vid överskridande |
| --- | --- | --- |
| Meddelandestorlek | 8113 byte meddelandedata | Meddelandet kasseras vid anrop till `SendMessage` utan att något fel rapporteras |
| Sändningstakt över tid | 8 KB per sekund | Meddelandena väntar i kön |
| Sändningstopp | 32 KB | Meddelandena väntar tills sändningsutrymmet fylls på igen |
| Kö | 256 KB | Nya meddelanden kasseras utan att något fel rapporteras |

## Kostnad vid första builden och modulinläsningen [#startup-cost]

Vid den första CCK-builden på en dator hämtas .NET SDK, WASI SDK och CCK:s WASM-modul till mappen för CVR:s byggverktyg, så att senare builds kan återanvända dem. Spelet fungerar på liknande sätt. Första gången innehållet läses in kompilerar spelet modulen och cachar resultatet. Senare inläsningar använder cachen, vilket går mycket snabbare.

## Åtgärder för att hålla skript inom gränserna [#staying-inside-the-limits]

| Att undvika | Orsak och möjliga åtgärder |
| --- | --- |
| Långa loopar under en och samma händelse | För props och avatarer är den absoluta övre gränsen per anrop 50 ms, och med tom tidspott tilldelas bara 2 ms. Fördela arbetet över flera bildrutor. |
| Allokering av stora arrayer i varje bildruta | Minnesförbrukningen växer och minnet lämnas inte tillbaka. Allokera en gång och återanvänd arrayerna. |
| Många Unity- eller CVR-anrop per bildruta och skriptkomponent | Varje anrop innebär en övergång till spelet. Cacha värden och samla arbetet i omgångar (se [Prestanda](performance.md)). |
| Avläsning av alla spelare i varje bildruta | Håll en egen lista uppdaterad med `OnPlayerJoined` och `OnPlayerLeft`. |
| Sändning av tillstånd i varje bildruta | Skicka tillstånd när det ändras och håll meddelanden som skickas ofta små. |

## Vidare läsning [#related]

[Prestanda](performance.md) beskriver hur skript kan hålla sig inom beräkningsbudgeten, [Modulens livscykel](runtime-lifecycle.md) anger vilka anrop som belastar den och [Kompileringsfel och felsökning](errors-and-debugging.md) visar vilka loggrader som gränserna ger upphov till.
