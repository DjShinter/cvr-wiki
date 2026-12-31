---
title: Byggprocessen
description: "WASM-skript vid Build & Test och Build & Upload: vad som installeras vid första bygget, hur byggfel läses samt Debug- och Release-builds."
tags: [wasm, build]
source: "WasmBuildUtility (Assembly-CSharp-Editor.dll)"
sourceHash: "6bd203f7a9c0"
---

CCK kompilerar skripten varje gång en värld, prop eller avatar byggs, oavsett om Build & Test eller Build & Upload används i CCK:s kontrollpanel. Här beskrivs hur skripten bearbetas, vad som installeras vid första bygget, hur felmeddelanden läses och vilka inställningar som finns i CCK Wasm Project Descriptor.

## Byggets förlopp [#what-happens-when-you-build]

CCK arbetar på en kopia av innehållet, så skripten och inställningarna i scenen finns kvar.

1. Samla in alla skriptkomponenter i innehållet, både på aktiva och inaktiva objekt, samt skripten i Included Scripts i projektbeskrivaren.
2. Spara varje skripts värden från Inspector (se [Serialisering](serialization.md)) och koppla om UnityEvent-anropen som riktas till skripten (se [Anrop till skript från Unity-händelser](unity-events-rewiring.md)).
3. Installera byggverktygen om de saknas eller är för gamla.
4. Kompilera alla insamlade skriptfiler tillsammans till en modul. Förloppsindikatorn visar ”Compiling Wasm” och ”Compiling Scripts”.
5. Importera resultatet som `Assets/WasmModule.wasm` (”Importing Compiled Wasm Module”) och paketera det med innehållet.

För innehåll utan skript hoppas kompileringen över. Efter ett lyckat bygge startar Build & Test ChilloutVR med innehållet lokalt, medan Build & Upload fortsätter till uppladdningen.

## Första bygget [#the-first-build]

Vid första bygget på en dator hämtas tre verktyg till mappen CVRBuildTools. Verktygen återanvänds sedan vid varje bygge.

| Mapp | Innehåll | Hämtningskälla |
| --- | --- | --- |
| `local-dotnet` | .NET SDK 10.0.100-preview.5.25277.114, kompilatorn | `dot.net` |
| `wasi-sdk` | WASI SDK 25.0, verktygskedjan för WebAssembly | `github.com` |
| `CCKWasmModule` | CCK:s WASM-modul 0.0.86, som innehåller de Unity- och CVR-API:er som skripten kompileras mot | `files.chilloutvr.net` |

Mappen ligger på `%LOCALAPPDATA%\ChilloutVR\CVRBuildTools` i Windows och `~/.local/share/ChilloutVR/CVRBuildTools` i Linux. Förloppsindikatorn visar ”Installing .NET SDK”, ”Installing WASI SDK” och ”Installing CCK Wasm Module” under hämtningen. Vid första kompileringen hämtas även kompilatorpaketen: WebAssembly-kompilatorn från Microsofts paketkälla `dotnet-experimental` på `pkgs.dev.azure.com` och resten från `nuget.org`. Det första bygget tar därför några minuter och kräver en internetanslutning som når båda källorna. När en CCK-uppdatering anger nyare verktygsversioner hämtas de vid nästa bygge. CCK installerar verktygen enbart i Unity-redigeraren för Windows och Linux.

Om en installation misslyckas visar Console `Failed to install .NET SDK 10.0.100-preview.5.25277.114`, `Failed to install WASI SDK 25.0` eller `Failed to install latest CCK Wasm Module` tillsammans med felorsaken. Kontrollera att redigeraren når värdarna ovan, ta bort mappen för den misslyckade installationen i CVRBuildTools och bygg på nytt. Om den första kompileringen misslyckas när paketen återställs, kontrollera att redigeraren också når `pkgs.dev.azure.com` och `nuget.org`.

## Byggfel [#where-build-errors-appear]

Kompilatorns fel visas som röda rader i Unitys Console, en per problem, i följande format.

```text
<project>/Assets/Scripts/Door.cs(12,19): error CS1061: 'Transform' does not contain a definition for 'positon' and no accessible extension method 'positon' accepting a first argument of type 'Transform' could be found [<project>/Library/CCKWasmBuilds/<id>/WasmModule.csproj]
WasmCompilationException: Failed To Compile Wasm. dotnet publish exited with code 1.
```

Delen före `: error` anger filen samt rad- och kolumnnumret. Därefter följer felkoden och felmeddelandet. Bygget avbryts sedan med `WasmCompilationException`, som återger kompilatorns utdata, och en dialogruta med rubriken ”Script Compilation Failed” som bara visar ”Check logs for more info”. Bläddra därför alltid upp till de röda raderna. Gula varningsrader stoppar inte bygget.

Unity kompilerar också skripten, men använder hela Unity-API:t. Vid WASM-kompileringen används CCK:s mindre WASM-modul, så kod som Unity godkänner kan ändå ge fel här, oftast `CS0103` eller `CS0246` för en typ eller medlem som inte finns i sandlådan. Vissa fel pekar på genererade filer som `Door.WasmBehaviour.g.cs`. De kan bero på deklarationer som ett `public readonly`-fält (`CS0192`) eller en `private` händelsemetod i en basklass (`CS0122`). [Kompileringsfel och felsökning](errors-and-debugging.md) förklarar de vanligaste felkoderna, och [Skriptvalideraren](validator.mdx) rapporterar samma fel utan att innehållet behöver byggas i Unity.

Om kompileringen lyckas men modulen inte kan importeras avbryts bygget med `FileNotFoundException: Compiled wasm module Assets/WasmModule.wasm was not found or failed to import.`

## Byggkonfigurationerna Debug och Release [#debug-and-release-builds]

| Konfiguration | Användning | Resultat |
| --- | --- | --- |
| Release | Build & Test och Build & Upload, om Enable Debugging inte är aktiverat | En mindre och snabbare modul. Undantagens feltext saknar stackspårning. |
| Debug | När Enable Debugging är aktiverat i projektbeskrivaren och alltid i CCK:s testläge i redigeraren | En större och långsammare modul. Undantag som skripten loggar innehåller alla metoder som anropet har passerat, med fil och radnummer, samt den sats som kördes där. |

En felsökningsbuild (Debug) påverkar också skriptens undantagshantering. Varje undantag som kastas i ett `try`-block kommer fram till `catch`-satserna inneslutet i ett annat undantag, där originalet finns i `InnerException`. En typad sats som `catch (FormatException)` fångar därför aldrig undantaget i en Debug-build, och det yttre undantagets `Message` innehåller ett annat meddelande än originalet. Fånga `Exception` och läs `e.GetBaseException()`, som ger samma undantag i båda byggkonfigurationerna (se [Skriptens körning](architecture.md#when-your-script-throws)).

Aktivera Enable Debugging under felsökning av undantag och stäng av inställningen igen före uppladdning.

## Reflektion [#reflection]

Metadata för reflektion tas bort när modulen byggs för att hålla den liten. Därför fungerar inte `Type.GetType`, `GetMethod`, `Activator.CreateInstance` och liknande anrop. Enable Reflection i projektbeskrivaren bevarar metadata, men modulen blir då betydligt större.

## Projektbeskrivaren [#project-descriptor]

CCK Wasm Project Descriptor är valfri. Lägg till den på innehållets rotobjekt, alltså objektet med komponenten CVR World, CVR Spawnable eller CVR Avatar, via Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor när någon av inställningarna behövs. Komponenten finns kvar i redigeraren och laddas inte upp.

| Fält | Funktion |
| --- | --- |
| Enable Debugging | Bygger en Debug-modul (se ovan). |
| Enable Reflection | Bevarar metadata för reflektion i modulen. |
| Included Scripts | Skriptfiler som kompileras in i modulen även om de inte finns på något objekt i innehållet. Varje post har en kryssruta för att inaktivera den. |
| Project Defines | Extra preprocessorsymboler för `#if`, var och en med en kryssruta. |
| External Project Path | En mapp med ett eget C#-projekt som byggs i stället för det genererade projektet (se nedan). |

Använd Included Scripts för hjälpklasser som inte är komponenter. Eftersom `AddComponent<T>()` med egna skriptklasser kastar ett undantag vid körning i den aktuella spelbuilden behöver sådana skript läggas på objekt i förväg. Ett snabbt sätt att lägga till skript är att markera dem i fönstret Project, välja Assets > ChilloutVR > Add To Wasm Project Descriptor och sedan välja innehållet. CCK lägger till projektbeskrivaren om den saknas.

Namnen i Project Defines rensas så att bara bokstäver, siffror och understreck finns kvar. Börja varje namn med en bokstav eller ett understreck. När CCK måste ta bort tecken från början av ett namn tar den aktuella versionen även bort lika många tecken från slutet. Symbolerna för innehållstyper som byggprocessen lägger till automatiskt finns i [Preprocessorsymboler vid kompilering](authoring.md#compile-defines).

## Sökväg till externt projekt [#external-project-path]

Ange External Project Path om NuGet-paket eller en egen projektstruktur behövs. CCK kör då `dotnet publish` i den mappen och genererar inget projekt. Skripten från scenen läggs inte till i det externa projektet. Vid paketåterställningen används projektets egna NuGet-inställningar samt de två paketkällor som `WasmModule.props` lägger till, `nuget.org` och `dotnet-experimental` på `pkgs.dev.azure.com`. Före varje bygge skriver CCK `UnityEventRegister.cs` till mappen och förväntar sig därefter att modulen finns på `Assets/WasmModule.wasm` i Unity-projektet.

Det externa projektet måste därför importera `WasmModule.props` från CCK:s WASM-modul, behålla assemblynamnet `WasmModule`, sätta `WasmOutputPath` till Unity-projektets mapp `Assets`, själv definiera symbolen för innehållstypen och kompilera `UnityEventRegister.cs` tillsammans med exakt de skriptklasser som innehållet använder. Byggprocessen numrerar skriptklasserna efter namn, så en extra `WasmBehaviour`-klass i projektet som innehållet inte använder gör att spelet skapar fel skript.

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <WasmOutputPath>{your Unity project}/Assets/</WasmOutputPath>
    <DefineConstants>CVR_SCRIPTING_CONTEXT_WORLD</DefineConstants>
  </PropertyGroup>
  <ItemGroup>
    <Compile Include="{your Unity project}/Assets/Scripts/World/*.cs" />
    <PackageReference Include="{package}" Version="{version}" />
  </ItemGroup>
  <Import Project="{CVRBuildTools}/CCKWasmModule/WasmModule.props" />
</Project>
```

Knappen Generate Project öppnar ett mappval och skriver en mall för `WasmModule.csproj` i den valda mappen. Utdatasökvägen och importen är redan angivna och reflektion är aktiverad, men symbolen för innehållstypen och skriptlistan saknas. Ett projekt utan skriptlista kompilerar alla `.cs`-filer i projektmappen, vilket även omfattar `UnityEventRegister.cs`.

## Verbose Wasm Build [#verbose-wasm-build]

På fliken Settings i CCK:s kontrollpanel finns kryssrutan Verbose Wasm Build. När den är markerad visas alla rader från kompilatorn i Console, och kompilatorn skriver en binär bygglogg (`msbuild.binlog`) i projektmappen. Det genererade projektet finns i `Library/CCKWasmBuilds/` i Unity-projektet, i en mapp vars namn är ett ID som CCK tilldelar varje innehåll.

## Utdata från bygget [#build-output]

| Utdata | Anmärkningar |
| --- | --- |
| `Assets/WasmModule.wasm` | Modulen för det senast byggda innehållet. Filen skrivs över vid varje bygge och ska därför inte redigeras eller versionshanteras. |
| `Library/CCKWasmBuilds/<id>/WasmModule.csproj` | Det genererade projektet. Skrivs bara om när filens innehåll ändras. |
| `Library/CCKWasmBuilds/<id>/UnityEventRegister.cs` | Genereras utifrån skriptens UnityEvent-fält. Skrivs bara om när innehållet ändras. |

## Vidare läsning [#related]

[Skriptarbete i WASM](authoring.md) beskriver hur skripten skrivs, [Kompileringsfel och felsökning](errors-and-debugging.md) går igenom alla felkoder och spelloggen, och [Felsökning](troubleshooting.md) tar upp vanliga problem vid första bygget.
