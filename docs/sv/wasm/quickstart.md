---
title: Introduktion till WASM
description: 'Skriv, bygg och kör ett första WASM-skript för ChilloutVR som skriver "Hello, world!" i spelloggen.'
tags: [wasm, quickstart, tutorial]
sourceHash: "b4f1d141b8e6"
---

I den här genomgången skapas en `WasmBehaviour` som läggs på ett objekt i en värld, byggs med Build & Test och skriver ett meddelande i spelloggen. För den som tidigare har skrivit ett Unity-skript tar genomgången några minuter, utöver den första nedladdningen av byggverktygen.

## Förutsättningar [#what-you-need]

ChilloutVR måste köras på den publika betagrenen public-scripting (public-nightly fungerar också). På standardgrenen tar spelet bort WASM-skript från alla världar, props och avatarer som läses in, så skripten körs aldrig. Unity-projektet behöver ChilloutVR:s CCK och dess paket för WASM-skriptning, i en Unity-redigerare från 2021.3.19f1 till 2022.3.61f1 på Windows eller Linux, med Windows som målplattform. CCK godtar inte versioner utanför intervallet och visar felmeddelandet "Unity version '...' is not supported." På Linux behöver Windows Build Support läggas till enligt beskrivningen på sidan [Linux](/linux). CCK för WASM testas fortfarande i en sluten grupp och dess API ändras fortfarande mellan utgåvorna.

Den första builden behöver en internetanslutning och tar några minuter eftersom kompileringsverktygen hämtas. Senare builds tar några sekunder.

## Steg 1. Skriptfilen [#step-1-create-the-script]

Välj Create > CVR Wasm Behavior (C#) i fönstret Project och ge filen namnet `HelloWorld`. Öppna filen och lägg till ett loggmeddelande i `Start`.

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        Debug.Log("[HelloWorld] Hello, world!");
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
```

Tre delar av mallen är viktiga. `using WasmScripting;` gör `WasmBehaviour` och attributen tillgängliga. `: WasmBehaviour` ersätter `MonoBehaviour`, som skripten inte kan använda. `partial` krävs eftersom byggprocessen genererar den andra halvan av klassen. Taggen `[HelloWorld]` i början av meddelandet gör raden lätt att hitta eftersom loggen inte visar vilket skript som skrev den.

## Steg 2. Skriptkomponenten [#step-2-put-it-in-your-content]

En värld passar bäst för det första testet. I den nuvarande spelbuilden spawnar Build & Test inga props (ChilloutVR visar "Loading local test prop" men ingen prop dyker upp), och avatarskript kastar undantag vid nästan alla anrop (se [Avatarskript](permissions.md#avatar-scripts)). För att testa ett propskript behöver propen laddas upp och spawnas.

1. Markera ett objekt i världsscenen. Ett tomt objekt fungerar bra.
2. Välj Add Component i Inspector, sök efter `HelloWorld` och lägg till komponenten.

Ingen ytterligare konfiguration behövs. CCK hittar skriptet när världen byggs.

## Steg 3. Build och testning [#step-3-build-and-test]

1. Öppna kontrollpanelen för CCK och välj världen.
2. Byt byggläge till Local Test och tryck på Build & Test.
3. Vänta vid första builden medan förloppsindikatorn visar "Installing .NET SDK", "Installing WASI SDK" och "Installing CCK Wasm Module". Därefter visas "Compiling Wasm" och sedan startar ChilloutVR med innehållet.

Om bygget misslyckas visar de röda raderna i Unitys Console orsaken. I [Byggprocessen](build-pipeline.md#where-build-errors-appear) beskrivs hur raderna tolkas.

## Steg 4. Kontroll av loggen [#step-4-find-your-message]

ChilloutVR lämnar automatiskt den aktuella instansen och läser in världen i en lokal testinstans där spelaren är ensam. Under inläsningen visas "Loading local test world". Skriptet kör `Start` så snart världen har lästs in. Öppna spelloggen och sök efter `[HelloWorld]`.

```text
[HelloWorld] Hello, world!
```

På Windows heter loggfilen `Player.log` och finns i `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\`. Under Proton ligger den i motsvarande mapp i spelets Proton-prefix, `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/`. I spelet öppnas mappen via Settings > Support > Open Logs Folder. Spelet skapar en ny logg vid varje start, så kontrollera loggen före omstart. I [Kompileringsfel och felsökning](errors-and-debugging.md) finns mer information om hur loggen tolkas.

## Vidare läsning [#what-to-read-next]

[Skriptarbete i WASM](authoring.md) beskriver reglerna för skriptklasser och hur skript samverkar. [Händelser](events.md) listar alla händelser som skript kan reagera på, som `Update`, `OnPlayerJoined` och utlösarhändelser, och [Skriptets åtkomst](permissions.md) förklarar varför vissa anrop kastar undantag. [Modulens livscykel](runtime-lifecycle.md) visar vad som körs, när och på vilka klienter.

I [Exempel](/wasm/examples/) byggs ett komplett racingsystem upp steg för steg. [Felsökning](troubleshooting.md) tar upp vanliga problem vid de första försöken, till exempel en första build som verkar ha fastnat, en typ som kompileras i Unity men inte i builden och ett skript som kompileras men inte gör något.
