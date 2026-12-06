---
title: Introduktion till WASM
description: 'Så skrivs, byggs och körs ett första WASM-skript som loggar "Hello, world!" i CVR.'
tags: [wasm, quickstart, tutorial]
sourceHash: "75bf8356393a"
---

Genomgången börjar med att paketet CCK Wasm installeras och komponenten `CCKWasmProjectDescriptor` läggs till på innehållets rotobjekt. Därefter skrivs ett skript som ärver från `WasmBehaviour` och loggar ”Hello, world!”, innan innehållet byggs och laddas upp. För den som tidigare har skrivit ett Unity-skript tar hela genomgången mindre än fem minuter.

## Förutsättningar [#what-you-need]

Projektet behöver den Unity-version som är avsedd för CVR:s CCK, med paketet `CVR.CCK.Wasm` importerat. Den första builden kräver internetanslutning eftersom byggprocessen hämtar förhandsversionen av .NET 10 SDK, WASI SDK 25 och CCK:s WASM-modul 0.0.86 till `ChilloutVR/CVRBuildTools/` under den lokala mappen för programdata.

## Stöd för WASM [#status]

Spelet kör redan WASM-skript på både public-scripting, som följer den stabila utgåvan, och public-nightly. Den CCK-version som krävs för att bygga skripten testas fortfarande i en sluten grupp som bara tar emot inbjudna deltagare. Planen är att WASM på sikt ska ersätta Lua-skriptningen i CVR.

## Steg 1. Skriptfilen [#step-1-create-the-script]

Skapa skriptet i Unity via `Assets > Create > CVR Wasm Behavior (C#)` och ge filen namnet `HelloWorld.cs`. Unity fyller filen med följande kod från mallen.

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

Tre delar av mallen styr hur skriptet byggs och serialiseras.

| Del | Funktion |
| --- | --- |
| `using WasmScripting;` | Gör namnrymden med `WasmBehaviour` och serialiseringsattributen tillgänglig. |
| `: WasmBehaviour` | Alla skript för WASM ärver från den här basklassen i stället för direkt från `MonoBehaviour`. |
| `partial` | Obligatoriskt eftersom kodgeneratorn för serialisering lägger till en andra del av klassen när skriptet byggs. |

## Steg 2. Loggmeddelandet [#step-2-say-hello]

Lägg till anropet som skriver hälsningen i `Start()`.

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    void Start()
    {
        Debug.Log("Hello, world!");
    }

    void Update() { }
}
```

`Debug.Log(string)` är kopplat till CVR:s loggsystem, som skickar meddelandet till Unitys Console i Play Mode och till CVR:s logg när skriptet körs i spelet.

## Steg 3. Skriptkomponenten på ett GameObject [#step-3-attach-to-a-gameobject]

1. Lägg till en kub från Unitys primitiva objekt via `GameObject > 3D Object > Cube`.
2. Markera kuben i scenen.
3. Öppna Add Component i Inspector, sök efter `HelloWorld` och lägg till komponenten.

## Steg 4. Projektbeskrivaren [#step-4-wire-a-content-descriptor]

Komponenten `CCKWasmProjectDescriptor` måste sitta på avatarens, propens eller världens rotobjekt. Använd en prop eller en värld för det första testet, eftersom avatarskript i den nuvarande klienten kastar undantag vid varje anrop med åtkomstkontroll, vilket omfattar nästan alla Unity-anrop (se [Behörigheter](permissions.md#layer-2-the-script-context)). Just det här exemplet fungerar även på en avatar eftersom `Debug.Log` saknar åtkomstkontroll, men nästa anrop som provas skulle sannolikt ge ett undantag.

1. Markera innehållets rotobjekt.
2. Lägg till projektbeskrivaren via Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor.
3. Behåll alla standardvärden, eftersom byggprocessorn hittar komponenterna av typen `WasmBehaviour` automatiskt.

Flytta vid behov objektet med `HelloWorld` så att det blir ett barnobjekt till innehållets rotobjekt.

## Steg 5. Build och uppladdning [#step-5-build]

Följ det vanliga arbetsflödet i CCK. För en prop väljs komponenten `CVRSpawnable` och sedan knappen Upload, medan avatarer och världar har motsvarande uppladdningsknappar. Under den första builden visar Unitys Console förloppsindikatorerna `Installing .NET SDK` och `Installing WASI SDK`. Installationen tar några minuter och behöver bara göras en gång. Därefter återanvänder byggprocessen det som finns i cachen, så en build blir klar på några sekunder.

CCK sparar modulen som `Assets/WasmModule.wasm` och lägger till en `WasmVMAnchor` på innehållets rotobjekt med en referens till modulen.

## Steg 6. Kontroll av loggen [#step-6-see-the-log]

När en spelare ansluter till en instans med det färdigbyggda innehållet läser CVR in WASM-modulen och anropar `Start`. Följande rad ska då visas i klientloggen. Vid test i Play Mode visas den i Unitys Console.

```text
Hello, world!
```

## Vidare läsning [#what-to-read-next]

Hela arbetsflödet, serialiseringsattributen och projektbeskrivarens fält beskrivs i [Skriptarbete i WASM](authoring.md). [Händelser](events.md) listar fler händelser som skriptet kan reagera på, till exempel `Update`, `OnPlayerJoined` och händelser från utlösare. Vilka anrop som kastar undantag, varför det sker och hur koden kan anpassas till sandlådan beskrivs i [Behörigheter](permissions.md).

I [Exempel](/wasm/examples/) byggs ett komplett racingsystem upp steg för steg. [Prestanda](performance.md) visar hur skript kan hållas snabba när de växer.

## Felsökning [#if-something-went-wrong]

[Felsökning](troubleshooting.md) beskriver vanliga problem vid de första försöken. Nedladdningen kan fastna under den första builden, en typ som ser ut att vara importerad kan ge `error CS0103` och ett anrop kan ge `WasmAccessDeniedException`. Ett skript kan också kompileras och sedan köras utan synlig effekt eller felmeddelande.
