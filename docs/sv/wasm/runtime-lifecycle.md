---
title: Modulens livscykel
description: "Start av WASM-skript i ChilloutVR: ordning för konstruktor, Awake, OnEnable och Start, körning per bildruta och följder vid borttagning eller omläsning."
tags: [wasm, lifecycle]
source: "WasmScripting.WasmRuntimeBehaviour (Assembly-CSharp.dll)"
sourceHash: "1db24a98b7f5"
---

Ett WASM-skript följer den vanliga körordningen i Unity (`Awake`, `OnEnable`, `Start` och därefter bildrutehändelser), med några extra steg först för att tilldela värdena från Inspector. Världsskript körs på alla klienter medan avatar- och propskript bara körs på klienter där innehållsfiltret Scripts tillåter dem. Här beskrivs skriptets livscykel från inläsning till borttagning och hur den kan testas.

## Skriptens start [#when-your-scripts-start]

| Innehåll | När modulen startar |
| --- | --- |
| Värld | Medan världsscenen läses in, innan något objekt i scenen kör `Awake`. |
| Prop | Medan propen läses in, innan den visas. |
| Avatar | Medan spelarens avatar läses in, innan den visas. |

Första gången en klient läser in en modul kompileras den och den kompilerade kopian sparas i cachen. Därför går det snabbare att läsa in samma innehåll senare.

När modulen startar skapar spelet alla skript i innehållet samtidigt, både på aktiva och inaktiva objekt. Därefter följer Unitys vanliga återanrop när objekten blir aktiva.

1. Spelet skapar varje skriptobjekt med `new`, vilket kör konstruktorn och fältinitierarna. Värdena från Inspector har ännu inte tilldelats.
2. Spelet tilldelar i tur och ordning varje skript de värden från Inspector som sparades vid bygget. Direkt efter tilldelningen körs skriptets `OnAfterDeserialize`. Andra skript kan då fortfarande sakna sina värden, så undvik att läsa deras fält i `OnAfterDeserialize`.
3. För varje aktivt objekt körs `Awake`, följt av `OnEnable` om komponenten är aktiverad.
4. `Start` körs före skriptets första `Update` om komponenten är aktiverad.
5. Bildrutehändelserna börjar utlösas.

Eftersom steg 1 och 2 slutförs för alla skript innan något `Awake` körs kan varje skript tryggt använda referenser till andra skript i `Awake`. Deras fält har då redan fått värdena från Inspector. Ett skript på ett inaktivt objekt genomgår steg 1 och 2 vid inläsningen, men dess `Awake` körs först när objektet blir aktivt. En inaktiverad komponent på ett aktivt objekt får köra `Awake`, medan `OnEnable` och `Start` väntar tills komponenten aktiveras. När komponenten sedan inaktiveras och aktiveras igen anropas `OnDisable` och `OnEnable`, men `Awake` och `Start` körs aldrig en andra gång.

Ett undantag i konstruktorn, en fältinitierare eller `OnAfterDeserialize` stoppar hela modulen (se [Skriptens körning](architecture.md#when-your-script-throws)). Håll dessa delar enkla och utför det egentliga arbetet i `Awake` eller `Start`.

Det här skriptet loggar varje steg så att körordningen syns i spelloggen.

```csharp
using UnityEngine;
using WasmScripting;

public partial class LifecycleLogger : WasmBehaviour
{
    public string label = "A";
    private int frames;

    public LifecycleLogger()  { Debug.Log("[Life] constructor, label is still the default"); }
    void OnAfterDeserialize() { Debug.Log("[Life] OnAfterDeserialize, label = " + label); }
    void Awake()              { Debug.Log("[Life] Awake " + label); }
    void OnEnable()           { Debug.Log("[Life] OnEnable " + label); }
    void Start()              { Debug.Log("[Life] Start " + label); }

    void Update()
    {
        if (frames++ < 2) Debug.Log("[Life] Update " + label);
    }

    void OnDisable()          { Debug.Log("[Life] OnDisable " + label); }
    void OnDestroy()          { Debug.Log("[Life] OnDestroy " + label); }
}
```

## Bildrutehändelser [#every-frame]

Varje aktiverat skript på ett aktivt objekt tar emot de bildrutehändelser som skriptet definierar.

| Händelse | Tidpunkt |
| --- | --- |
| `FixedUpdate` | Noll eller flera gånger per bildruta, vid fysiksteget. Stegets längd beror på spelarens inställning för bildfrekvens eller headsetets uppdateringsfrekvens. Läs därför `Time.fixedDeltaTime` i stället för att förutsätta 0,02 s. |
| `PostFixedUpdate` | Efter varje fysiksteg, när spelet och alla andra skript har slutfört sina `FixedUpdate`. |
| `Update` | En gång per bildruta. |
| `PostUpdate` | När spelet och alla andra skript har slutfört `Update`. |
| `LateUpdate` | En gång per bildruta, efter animationen. |
| `PostLateUpdate` | Efter `LateUpdate`, när spelet har beräknat alla spelares poser för bildrutan. Läs de slutliga benpositionerna och vypunkternas positioner här. |
| `OnInputReady` | En gång per bildruta, när spelet har samlat in bildrutans insignaler. |

Spelhändelser som `OnPlayerJoined`, `OnPropSpawned` och nätverksmeddelanden kommer mellan dessa händelser när spelet utlöser dem. Bildrutehändelser och de flesta spelhändelser når bara aktiverade skript på aktiva objekt. `OnWorldPermissionsChanged` når alla skript i en värld, och utlösar- och kollisionshändelser når även inaktiverade skript, precis som i Unity. [Händelser](events.md) listar alla händelser och när de inträffar.

Det finns ingen fast körordning mellan skripten inom en och samma händelse. `[DefaultExecutionOrder]` kompileras men har ingen effekt i nuvarande CCK (se [Körordning](events.md#execution-order)).

## Klienter som kör skripten [#who-runs-your-code]

Varje klient i instansen läser in världen och alla props och avatarer som spelarens filter inte blockerar. Världsskript körs på varje klient. Avatar- och propskript körs bara där spelarens innehållsfilter Scripts tillåter dem. Varje spelare ställer in filtret separat för avatarer och props under Settings, på fliken Content Filters. Som standard tillåts skript på spelarens egen avatar och egna props samt på vänners avatarer och props. En spelare som inte är vän med den som bär avataren eller spawnade propen har därför ingen kopia av skriptet alls. Om en spelare väljer att tvinga fram visning av en avatar genom individuell moderering körs dess skript oavsett filterinställningen. Samma sak gäller inte när en prop tvingas visas. Världar filtreras aldrig.

Varken skriptskaparen eller spelaren får någon avisering om att ett skript har tagits bort. På den klienten fungerar avataren eller propen helt enkelt utan skriptet och varken tar emot eller skickar dess nätverksmeddelanden. Utforma därför innehållet så att det ser ut och fungerar tillräckligt bra även utan skriptet. Med Enable Verbose Logging aktiverat under Content Filter (Experimental settings) visas rader som `Destroying WasmRuntimeBehaviour on <name>.` och `Destroying WasmVMAnchor on <name>.` i spelarens logg.

Ändringar i en klients kopia når övriga klienter bara om de skickas med [Nätverk](networking.md). `WasmUtils.GetOwnerContext()` visar vilken ägarkontext en kopia har.

| Innehåll | `GetOwnerContext()` på ägarens klient | På alla andra klienter |
| --- | --- | --- |
| Värld | `Any` | `Any` |
| Prop | `Self` på klienten hos spelaren som spawnade propen | `Other` |
| Avatar | `None` i nuvarande spelbuild, även för den som bär avataren | `None` |

För en prop bör kopian hos spelaren som spawnade propen fatta besluten och meddela de andra. I en värld kör varje klient samma skript, så skriptet behöver själv välja vem som får skrivrätt. Vanligtvis väljs spelaren med lägst nätverks-ID, eftersom alla klienter kan komma fram till samma spelare (se [Mönster för skrivrätt](networking.md#authority-patterns)). `Networking.GetInstanceOwner()` returnerar ingen faktisk spelare i nuvarande spelbuild och bör därför inte användas som grund för beslutet.

När en spelare ansluter senare läses innehållet in från början. Kopian börjar vid steg 1 med värdena från Inspector och saknar därför det tillstånd som de andra klienterna har hunnit bygga upp. Låt därför nya spelare begära det aktuella tillståndet från spelaren med skrivrätt. I en värld utlöses `OnPlayerJoined` även för alla spelare som redan befinner sig i instansen, eftersom klienten läser in världen innan den ansluter till instansen. En prop eller avatar läses in när dessa spelare redan finns där och får därför inte `OnPlayerJoined` för dem. Skapa den första spelarlistan med `Player.GetAllPlayers()` i `Start`. Hoppa i båda fallen över spelare som redan finns i listan.

## Skript som skapas vid körning [#scripts-created-while-running]

Ett världsskript kan kopiera objekt med `Instantiate`. Varje skript på kopian skapas och får de värden från Inspector som sparades vid bygget, utan originalets aktuella fältvärden, och kör sedan `Awake`, `OnEnable` och `Start` som andra skript. Originalet måste vara ett objekt i innehållet. En prefabresurs från projektet kan inte användas.

`gameObject.AddComponent<MyScript>()` med en egen skriptklass kastar undantag i världs- och propskript i nuvarande spelbuild (det fungerar bara i CCK:s testläge i redigeraren). Lägg skriptet på objektet i Unity med komponenten inaktiverad och aktivera den vid behov. Då körs `OnEnable` och sedan `Start` före nästa `Update`.

## Avslutning av skript [#when-scripts-stop]

`SetActive(false)` på ett objekt eller `enabled = false` på ett skript anropar `OnDisable` och bildrutehändelserna upphör för skriptet tills det aktiveras igen. `Destroy` på ett objekt i innehållet (världs- och propskript) anropar `OnDisable` och `OnDestroy` på objektets skript i slutet av bildrutan.

Hela innehållet tas bort i följande fall.

| Innehåll | Tas bort när |
| --- | --- |
| Prop | Propen raderas av spelaren som spawnade den, av ett skript som anropar `Prop.Destroy()` eller av spelet, samt när spelaren lämnar instansen. |
| Avatar | Spelaren som bär avataren byter avatar eller lämnar instansen. På en betraktares klient även när avataren har varit dold på grund av avståndet eller betraktarens gräns för antalet visade avatarer i 60 sekunder (standardvärdet). Avataren läses in på nytt från steg 1 när den visas igen. |
| Värld | Spelaren lämnar världen, ansluter till en annan instans eller läser in världen på nytt. |

Unity förstör då innehållets objekt och spelet tar bort modulen i samma steg. Använd `OnDisable` och `OnDestroy` vid den tidpunkten för att städa upp inom modulen. Meddelanden som fortfarande väntar i sändningskön när modulen tas bort kasseras, så viktiga meddelanden till andra spelare behöver skickas tidigare. Fältvärden och `static`-fält försvinner med modulen. För att bevara data till nästa besök måste ett världsskript spara dem med [Fillagring](file-storage.md).

När en värld tas ur minnet återställer spelet också de globala inställningar som världsskripten kan ha ändrat, som `Time.timeScale`, gravitation, skugginställningar, globala shadervärden och NavMesh-data (se [Begränsningar](limits.md#guards)). När världen läses in på nytt startar dess modul från steg 1 med värdena från Inspector, som vid första besöket. Spelarens tidigare val i behörighetsförfrågan för världen bevaras mellan besöken (se [Världsbehörigheter](world-permissions.md)).

## Testning av livscykeln [#testing-the-lifecycle]

Använd Build & Test i kontrollpanelen för CCK för att bygga en värld eller avatar och läsa in den i ChilloutVR på den lokala klienten, där spelets faktiska regler gäller. I den nuvarande spelbuilden spawnar Build & Test inga props. Ladda därför upp propen och spawna den för att testa dess skript. Skripten körs även i CCK:s testläge i Unity-redigeraren. På fliken Builder i kontrollpanelen för CCK finns en liten pilknapp till höger om rullgardinsmenyn Selected Content. Klicka på den och välj Test in PlayMode, eller välj Exit PlayMode i samma meny för att avsluta testet. Skriptens meddelanden från `Debug.Log` visas i Unitys Console, men där körs varje skript som ägare med full åtkomst. Därför syns varken åtkomstfel eller undantag som avatarskript kastar i spelet i redigeraren.

Innehåll från Build & Test finns bara på den lokala klienten. En testvärld placerar spelaren ensam i en lokal testinstans och andra spelare får aldrig en testavatar. För att testa funktioner som beror på vem som kör koden behöver innehållet laddas upp och en andra klient ansluta till samma instans, till exempel via ett andra konto eller med hjälp av en vän. En prop rapporterar `Self` på klienten hos spelaren som spawnade den och `Other` på den andra klienten. Bara den andra klienten visar vad en spelare som ansluter senare ser. Med standardinställningen för Scripts kör en väns klient spelarens avatar- och propskript, medan en främmande spelares klient inte gör det. Testa de andra kopiorna från en väns klient (eller en klient där Scripts är inställt på Show) och kontrollera vad övriga spelare ser från en klient som tillhör någon utanför vänlistan eller där Scripts är inställt på Hide.

Spara spelloggen innan spelet startas om eftersom den ersätts vid varje start. [Kompileringsfel och felsökning](errors-and-debugging.md) beskriver var den finns och vilka rader som är viktiga.

## Vidare läsning [#related]

[Händelser](events.md) listar alla händelser och deras signaturer, [Skriptens körning](architecture.md) beskriver vad skripten delar och hur undantag fungerar, [Serialisering](serialization.md) visar vilka värden från Inspector som når fälten och [Nätverk](networking.md) förklarar hur klienterna hålls synkroniserade.
