---
title: WASM-buildforløb
description: Buildforløbet for WASM-scripts i ChilloutVR med Build & Test eller Build & Upload, installation ved første build, læsning af buildfejl, Debug- og Release-builds samt CCK Wasm Project Descriptor.
tags: [wasm, build]
source: "WasmBuildUtility (Assembly-CSharp-Editor.dll)"
sourceHash: "d00b8bed260a"
---

CCK kompilerer dine scripts, hver gang du bygger en verden, prop eller avatar, uanset om du vælger Build & Test eller Build & Upload i CCK's kontrolpanel. Her gennemgås behandlingen af scripts under build, installationen ved første build, læsning af fejl fra buildet og indstillingerne i CCK Wasm Project Descriptor.

## Buildets forløb [#what-happens-when-you-build]

CCK arbejder på en kopi af dit indhold, så din scene beholder sine scripts og indstillinger.

1. CCK indsamler alle scriptkomponenter i indholdet, både på aktive og inaktive objekter, samt de scripts, der står under Included Scripts i projektbeskrivelsen.
2. CCK gemmer hvert scripts værdier fra Inspector (se [Serialisering](serialization.md)) og omlægger de UnityEvent-kald, der er rettet mod dine scripts (se [Kald til scripts fra Unity-hændelser](unity-events-rewiring.md)).
3. CCK installerer buildværktøjerne, hvis de mangler eller er forældede.
4. CCK kompilerer alle indsamlede scriptfiler til ét samlet modul. Statusbjælken viser "Compiling Wasm" og "Compiling Scripts".
5. CCK importerer resultatet som `Assets/WasmModule.wasm` ("Importing Compiled Wasm Module") og pakker det sammen med indholdet.

Indhold uden scripts springer kompileringen over. Når buildet er gennemført, starter Build & Test ChilloutVR med dit indhold lokalt, mens Build & Upload fortsætter til upload.

## Det første build [#the-first-build]

Ved det første build på en computer henter CCK tre værktøjer til mappen CVRBuildTools. Alle efterfølgende builds genbruger dem.

| Mappe | Indhold | Hentes fra |
| --- | --- | --- |
| `local-dotnet` | .NET SDK 10.0.100-preview.5.25277.114, kompilatoren | `dot.net` |
| `wasi-sdk` | WASI SDK 25.0, værktøjskæden til WebAssembly | `github.com` |
| `CCKWasmModule` | CCK WASM-modul 0.0.86, det Unity- og CVR-API, dine scripts kompileres mod | `files.chilloutvr.net` |

Mappen ligger i `%LOCALAPPDATA%\ChilloutVR\CVRBuildTools` på Windows og `~/.local/share/ChilloutVR/CVRBuildTools` på Linux. Statusbjælken viser "Installing .NET SDK", "Installing WASI SDK" og "Installing CCK Wasm Module", mens CCK henter værktøjerne. Ved første kompilering hentes også kompilatorpakkerne, WebAssembly-kompilatoren fra Microsofts `dotnet-experimental`-pakkekilde på `pkgs.dev.azure.com` og resten fra `nuget.org`. Det første build tager derfor et par minutter og kræver en internetforbindelse med adgang til begge pakkekilder. Når en CCK-opdatering fastlægger nyere versioner, henter CCK dem ved næste build. CCK installerer kun værktøjerne i editoren på Windows og Linux.

Hvis en installation mislykkes, viser Console `Failed to install .NET SDK 10.0.100-preview.5.25277.114`, `Failed to install WASI SDK 25.0` eller `Failed to install latest CCK Wasm Module` sammen med årsagen. Kontrollér, at editoren har adgang til ovenstående værter, slet mappen med den defekte installation i CVRBuildTools, og byg igen. Hvis den første kompilering mislykkes under gendannelsen af pakker, så kontrollér også, at editoren har adgang til `pkgs.dev.azure.com` og `nuget.org`.

## Visning af buildfejl [#where-build-errors-appear]

Kompilatorens fejl vises som røde linjer i Unitys Console med én linje for hvert problem i dette format.

```text
<project>/Assets/Scripts/Door.cs(12,19): error CS1061: 'Transform' does not contain a definition for 'positon' and no accessible extension method 'positon' accepting a first argument of type 'Transform' could be found [<project>/Library/CCKWasmBuilds/<id>/WasmModule.csproj]
WasmCompilationException: Failed To Compile Wasm. dotnet publish exited with code 1.
```

Før `: error` står filen med linje- og kolonnenummer, efterfulgt af fejlkoden og fejlmeddelelsen. Buildet stopper derefter med `WasmCompilationException`, som gentager kompilatorens output, og en dialog med titlen "Script Compilation Failed", som kun viser teksten "Check logs for more info". Rul derfor altid op til de røde linjer. De gule advarselslinjer afbryder ikke buildet.

Unity kompilerer også dine scripts, men mod hele Unitys API. WASM-kompileringen bruger i stedet CCK's mindre WASM-modul, så kode, som Unity accepterer, kan stadig give fejl her, oftest `CS0103` eller `CS0246` for en type eller et medlem, som sandboxen ikke har. Nogle fejl henviser til genererede filer som `Door.WasmBehaviour.g.cs`. De skyldes dine deklarationer, f.eks. et `public readonly` felt (`CS0192`) eller en `private` hændelsesmetode i en basisklasse (`CS0122`). [Kompileringsfejl og fejlfinding](errors-and-debugging.md) forklarer de almindelige fejlkoder, og [scriptvalidatoren](validator.mdx) viser de samme fejl uden et build i Unity.

Hvis kompileringen lykkes, men modulet ikke kan importeres, afbrydes buildet med `FileNotFoundException: Compiled wasm module Assets/WasmModule.wasm was not found or failed to import.`

## Debug- og Release-builds [#debug-and-release-builds]

| Build | Anvendelse | Resultat |
| --- | --- | --- |
| Release | Build & Test og Build & Upload, medmindre Enable Debugging er slået til | Et mindre og hurtigere modul. Undtagelsernes tekst indeholder intet stakspor. |
| Debug | Enable Debugging i projektbeskrivelsen og altid i CCK's testtilstand i editoren | Et større og langsommere modul. Når dine scripts skriver en undtagelse til loggen, vises hver metode, som undtagelsen er gået igennem, med fil og linjenummer samt den kodesætning, der blev udført på det pågældende sted. |

I et debugbuild ændres én synlig adfærd. Alle undtagelser, der kastes i en `try`-blok, når frem til dine `catch`-blokke indkapslet i en anden undtagelse, hvor den oprindelige findes som `InnerException`. En typespecifik blok som `catch (FormatException)` matcher derfor aldrig i et debugbuild, og den ydre undtagelses `Message` er forskellig fra den oprindelige fejlmeddelelse. Fang `Exception`, og læs `e.GetBaseException()`, som giver den samme undtagelse i begge buildtyper (se [Kørsel af scripts](architecture.md#when-your-script-throws)).

Slå Enable Debugging til, mens du undersøger en undtagelse, og slå det fra igen inden upload.

## Refleksion [#reflection]

Buildet fjerner som standard metadata til refleksion for at holde modulet lille. Derfor virker `Type.GetType`, `GetMethod`, `Activator.CreateInstance` og lignende kald ikke. Enable Reflection i projektbeskrivelsen bevarer de pågældende metadata, men gør modulet væsentligt større.

## Projektbeskrivelse [#project-descriptor]

Komponenten CCK Wasm Project Descriptor er valgfri. Tilføj den via Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor på indholdets rodobjekt, altså objektet med CVR World, CVR Spawnable eller CVR Avatar, når du har brug for en af dens indstillinger. Komponenten bliver i editoren og uploades ikke.

| Felt | Funktion |
| --- | --- |
| Enable Debugging | Bygger et Debug-modul (se ovenfor). |
| Enable Reflection | Bevarer metadata til refleksion i modulet. |
| Included Scripts | Scriptfiler, som kompileres til modulet, selv om ingen objekter i indholdet bruger dem. Hver post har et afkrydsningsfelt, så den kan slås fra. |
| Project Defines | Ekstra præprocessorsymboler til `#if`, hvert med et afkrydsningsfelt. |
| External Project Path | En mappe med dit eget C#-projekt, som bygges i stedet for det genererede projekt (se nedenfor). |

Brug Included Scripts til hjælpeklasser, der ikke er komponenter. Tilføjelse af dine egne scriptklasser under kørsel med `AddComponent<T>()` kaster en undtagelse i det aktuelle klientbuild, så tilføj sådanne scripts på objekterne i stedet. Du kan hurtigt tilføje scripts ved at vælge dem i Project-vinduet, bruge Assets > ChilloutVR > Add To Wasm Project Descriptor og derefter vælge indholdet. CCK tilføjer projektbeskrivelsen, hvis den mangler.

CCK fjerner alle andre tegn end bogstaver, cifre og understregningstegn fra Project Defines. Indled hvert præprocessorsymbol med et bogstav eller et understregningstegn. Når CCK skal fjerne tegn i starten, fjerner den aktuelle CCK også samme antal tegn i slutningen. De præprocessorsymboler for indholdstypen, som buildet selv tilføjer, står under [Præprocessorsymboler](authoring.md#compile-defines).

## Sti til et eksternt projekt [#external-project-path]

Angiv External Project Path, hvis du vil bruge NuGet-pakker eller din egen projektstruktur. CCK kører så `dotnet publish` i den angivne mappe i stedet for at generere et projekt. CCK føjer ingen scripts fra din scene til projektet. Ved gendannelse af pakker bruges dine egne NuGet-indstillinger samt de to pakkekilder, som `WasmModule.props` tilføjer, nemlig `nuget.org` og `dotnet-experimental` på `pkgs.dev.azure.com`. Før hvert build skriver CCK `UnityEventRegister.cs` i mappen, og bagefter forventes modulet at ligge i `Assets/WasmModule.wasm` i dit Unity-projekt.

Dit projekt skal derfor importere `WasmModule.props` fra CCK's WASM-modul, bruge assemblynavnet `WasmModule`, angive `WasmOutputPath` til mappen `Assets` i dit Unity-projekt, selv definere præprocessorsymbolet for indholdstypen og kompilere `UnityEventRegister.cs` sammen med præcis de scriptklasser, som indholdet bruger. CCK nummererer scriptklasser efter navn under build, så en ekstra `WasmBehaviour`-klasse i projektet, som indholdet ikke bruger, får spillet til at oprette de forkerte scripts.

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

Knappen Generate Project beder om en mappe og skriver en grundlæggende `WasmModule.csproj` i mappen med outputstien og importen allerede angivet, refleksion slået til og uden præprocessorsymbol for indholdstypen eller en liste over scripts. Et projekt uden en scriptliste kompilerer alle `.cs`-filer i projektmappen, herunder `UnityEventRegister.cs`.

## Verbose Wasm Build [#verbose-wasm-build]

Fanen Settings i CCK's kontrolpanel indeholder indstillingen Verbose Wasm Build. Når den er slået til, vises hver linje fra kompilatoren i Console, og kompilatoren skriver en binær buildlog (`msbuild.binlog`) i projektmappen. Det genererede projekt ligger i `Library/CCKWasmBuilds/` i dit Unity-projekt i en mappe med det id, CCK tildeler hvert indhold.

## Buildets filer [#build-output]

| Fil | Bemærkninger |
| --- | --- |
| `Assets/WasmModule.wasm` | Modulet for det indhold, du sidst har bygget. Hvert build overskriver filen, så undlad at redigere den eller lægge den i versionsstyring. |
| `Library/CCKWasmBuilds/<id>/WasmModule.csproj` | Det genererede projekt. CCK skriver kun filen på ny, når dens indhold ændres. |
| `Library/CCKWasmBuilds/<id>/UnityEventRegister.cs` | Genereres ud fra dine scripts' UnityEvent-felter. CCK skriver kun filen på ny ved ændringer. |

## Relaterede sider [#related]

[Udvikling af scripts](authoring.md) gennemgår, hvordan scripts skrives, [Kompileringsfejl og fejlfinding](errors-and-debugging.md) beskriver alle fejlkoder og spillets log, og [Fejlfinding](troubleshooting.md) gennemgår de almindelige problemer ved det første build.
