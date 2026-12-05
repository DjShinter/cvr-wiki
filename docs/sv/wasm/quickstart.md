---
title: Kom igång
description: 'Skriv, bygg och kör ditt första WASM-skript för CVR och se "Hello, world!" i loggen.'
tags: [wasm, quickstart, tutorial]
sourceHash: "75bf8356393a"
---

Installera CCK Wasm-paketet, lägg till en `CCKWasmProjectDescriptor` på innehållsroten och skriv ett `WasmBehaviour` som loggar "Hello, world!". Bygg och ladda sedan upp innehållet. Om du har skrivit ett Unity-skript förut tar det mindre än fem minuter.

## Det här behöver du

Använd den Unity-version som passar CVR:s CCK och importera paketet `CVR.CCK.Wasm` i projektet. Första gången du bygger behöver du också en internetanslutning. Byggprocessen hämtar förhandsversionen av .NET 10 SDK, WASI SDK 25 och CCK:s WASM-modul 0.0.86 till `ChilloutVR/CVRBuildTools/` i den lokala mappen för programdata.

## Status

WASM-skript körs redan i spelet på grenen public-scripting, som följer den stabila utgåvan, och på public-nightly. Den version av CCK som du behöver för att bygga dem testas fortfarande i en sluten grupp som kräver inbjudan. På sikt är tanken att WASM ska ersätta Lua-skriptningen i CVR.

## Steg 1. Skapa skriptet

Välj `Assets > Create > CVR Wasm Behavior (C#)` i Unity och döp filen till `HelloWorld.cs`. Unity skapar följande mall.

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

Tre delar av mallen är viktiga.

| Del | Vad den gör |
| --- | --- |
| `using WasmScripting;` | Namnrymden där `WasmBehaviour` och serialiseringsattributen finns. |
| `: WasmBehaviour` | Alla skript som ska byggas för WASM ärver från den här klassen, utan att ärva direkt från `MonoBehaviour`. |
| `partial` | Krävs för att serialiseringsgeneratorn ska kunna skapa ytterligare en del av klassen vid bygget. |

## Steg 2. Skriv en hälsning i loggen

Lägg in ett logganrop i `Start()`.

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

`Debug.Log(string)` är bundet till CVR:s loggsystem. I Play Mode visas strängen i Unity-konsolen, och i spelet skrivs den till CVR:s logg.

## Steg 3. Lägg skriptet på ett GameObject

1. Lägg till en kub i scenen med `GameObject > 3D Object > Cube`.
2. Markera kuben.
3. Klicka på Add Component i Inspector, sök efter `HelloWorld` och lägg till komponenten.

## Steg 4. Lägg till en projektbeskrivare

Rotobjektet för avataren, propen eller världen behöver en `CCKWasmProjectDescriptor`. Använd en prop eller en värld till ditt första test. I den nuvarande klienten kastar avatarskript undantag vid alla anrop med åtkomstkontroll, vilket gäller nästan alla Unity-anrop (se [Behörigheter](permissions.md#layer-2-the-script-context)). `Debug.Log` saknar åtkomstkontroll, så just det här exemplet går att köra på en avatar. Nästa sak du provar lär däremot stöta på en åtkomstkontroll.

1. Markera innehållsroten.
2. Välj Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor.
3. Behåll standardvärdena. Byggprocessorn hittar dina `WasmBehaviour`-komponenter automatiskt.

Se till att spelobjektet med `HelloWorld` är ett barnobjekt till innehållsroten.

## Steg 5. Bygg

Bygg som vanligt med CCK. För en prop markerar du `CVRSpawnable` och klickar på Upload. För en avatar eller en värld använder du motsvarande uppladdningsknapp. Vid det första bygget visar Unity-konsolen förloppsindikatorerna `Installing .NET SDK` och `Installing WASI SDK`. Installationen tar några minuter och görs bara en gång. Därefter används det som redan cachats och bygget tar några sekunder.

Den färdiga modulen sparas som `Assets/WasmModule.wasm`. CCK lägger sedan till en `WasmVMAnchor` på innehållsroten som pekar på modulen.

## Steg 6. Läs loggen

När du går in i en instans med innehållet du har byggt laddar CVR WASM-modulen och anropar `Start`. Följande rad ska visas i klientloggen, eller i Unity-konsolen om du testade i Play Mode.

```text
Hello, world!
```

## Läs vidare

[Arbeta med skript](authoring.md) går igenom hela arbetsflödet, serialiseringsattributen och fälten i projektbeskrivaren. På [Händelser](events.md) ser du vad mer skriptet kan reagera på, till exempel `Update`, `OnPlayerJoined` och händelser från utlösare. [Behörigheter](permissions.md) förklarar varför vissa anrop kastar undantag och hur du anpassar koden till sandlådan.

I [Exempel](/wasm/examples/) bygger du steg för steg upp ett komplett racingsystem. [Prestanda](performance.md) visar hur du håller skriptet snabbt när det växer.

## Om något gick fel

[Felsökning](troubleshooting.md) tar upp vanliga problem när du bygger för första gången. Nedladdningen kan fastna, du kan få `error CS0103` för en typ som verkar vara importerad eller stöta på `WasmAccessDeniedException`. Ibland går skriptet att kompilera men gör ingenting och visar inget fel.
