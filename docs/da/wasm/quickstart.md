---
title: Det første WASM-script
description: 'Skriv, byg og kør dit første WASM-script i ChilloutVR, så der står "Hello, world!" i spillets log.'
tags: [wasm, quickstart, tutorial]
sourceHash: "b4f1d141b8e6"
---

I denne vejledning går du fra et tomt script til en besked i spillets log. Du opretter en `WasmBehaviour`, tilføjer den til et objekt i en verden, bygger med Build & Test og finder din besked i loggen. Hvis du har skrevet et Unity-script før, tager det få minutter plus den tid, det tager at hente værktøjerne første gang.

## Forudsætninger [#what-you-need]

ChilloutVR skal køre på betagrenen public-scripting (public-nightly virker også). På standardgrenen fjerner spillet WASM-scripts fra alle verdener, props og avatarer, det indlæser, så dit script aldrig kører. I Unity skal du have et projekt med ChilloutVR CCK og WASM-pakken til scriptudvikling. Brug en editor fra 2021.3.19f1 til 2022.3.61f1 på Windows eller Linux, og vælg Windows som målplatform. CCK afviser versioner uden for dette interval med fejlmeddelelsen "Unity version '...' is not supported." På Linux skal du tilføje Windows Build Support som beskrevet på siden om [Linux](/linux). CCK-udgaven til WASM er stadig i lukket test, og dens API ændrer sig fortsat fra version til version.

Det første build henter kompilatorværktøjerne og kræver derfor en internetforbindelse og nogle minutters ventetid. Efterfølgende builds tager få sekunder.

## Trin 1. Oprettelse af scriptet [#step-1-create-the-script]

Vælg Create > CVR Wasm Behavior (C#) i Project-vinduet, og navngiv filen `HelloWorld`. Åbn filen, og tilføj et logkald i `Start` som vist her.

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

Tre dele af skabelonen er vigtige. `using WasmScripting;` giver adgang til `WasmBehaviour` og attributterne. `: WasmBehaviour` erstatter `MonoBehaviour`, som scriptene ikke kan bruge. Nøgleordet `partial` er påkrævet, fordi den anden halvdel af klassen genereres under build. Mærket `[HelloWorld]` først i beskeden gør det nemt at finde den i loggen, da loggen ikke angiver, hvilket script der skrev en linje.

## Trin 2. Tilknytning til indholdet [#step-2-put-it-in-your-content]

Brug en verden til din første test. I det nuværende klientbuild spawner Build & Test ingen props (ChilloutVR viser "Loading local test prop", og der dukker ikke noget op), og næsten alle kald fra avatarscripts udløser en undtagelse (se [Avatarscripts](permissions.md#avatar-scripts)). Upload proppen, og spawn den for at afprøve et propscript.

1. Markér et objekt i din verdensscene. Et tomt objekt er tilstrækkeligt.
2. Vælg Add Component i Inspector, søg efter `HelloWorld`, og tilføj scriptet.

CCK finder selv scriptet under build. Der kræves ingen yderligere opsætning.

## Trin 3. Build og test [#step-3-build-and-test]

1. Åbn CCK-kontrolpanelet, og vælg din verden.
2. Skift buildtilstand til Local Test, og tryk på Build & Test.
3. Vent ved første build, mens statusbjælken viser "Installing .NET SDK", "Installing WASI SDK" og "Installing CCK Wasm Module". Derefter vises "Compiling Wasm", og ChilloutVR starter med dit indhold.

Hvis buildet mislykkes, angiver de røde linjer i Unitys Console årsagen. Siden om [WASM-buildforløbet](build-pipeline.md#where-build-errors-appear) forklarer, hvordan du læser dem.

## Trin 4. Kontrol af loggen [#step-4-find-your-message]

ChilloutVR forlader automatisk den instans, du befinder dig i, og indlæser verdenen i en lokal testinstans, hvor du er alene. Spillet viser "Loading local test world". Scriptet kører `Start`, så snart verdenen er indlæst. Åbn spillets log, og søg efter `[HelloWorld]`.

```text
[HelloWorld] Hello, world!
```

På Windows er logfilen `Player.log` i mappen `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\`. Under Proton ligger den i den tilsvarende mappe i spillets Proton-præfiks, `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/`. I spillet kan du åbne mappen via Settings > Support > Open Logs Folder. Spillet opretter en ny log ved hver start, så læs den, inden du genstarter spillet. Siden om [Kompileringsfejl og fejlfinding](errors-and-debugging.md) beskriver, hvordan du læser loggen.

## Relaterede sider [#what-to-read-next]

[Udvikling af et WASM-script](authoring.md) gennemgår reglerne for scriptklasser og samspillet mellem scripts. [Hændelser](events.md) viser, hvad et script kan reagere på, f.eks. `Update`, `OnPlayerJoined` og triggerhændelser, mens [Scriptets adgang til objekter](permissions.md) forklarer, hvorfor nogle kald udløser undtagelser. [Kørselsforløb](runtime-lifecycle.md) viser, hvad der kører hvornår og på hvilke klienter.

[Eksempler](/wasm/examples/) bygger videre på det enkle eksempel frem til et komplet racersystem. [Fejlfinding](troubleshooting.md) gennemgår de typiske problemer med det første script, hvor første build ser ud til at være gået i stå, en type kompilerer i Unity, men ikke i buildet, eller et script kompilerer uden at gøre noget.
