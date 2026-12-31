---
title: Buildproces
description: "WASM-builds via Build & Test en Build & Upload: wat de eerste build installeert, buildfouten lezen en Debug- en Release-builds."
tags: [wasm, build]
source: "WasmBuildUtility (Assembly-CSharp-Editor.dll)"
sourceHash: "6bd203f7a9c0"
---

De CCK compileert de scripts bij elke build van een wereld, prop of avatar, zowel met Build & Test als met Build & Upload in het CCK-paneel. Deze pagina beschrijft hoe de CCK scripts verwerkt, wat er bij de eerste build wordt geïnstalleerd, hoe buildfouten te lezen zijn en welke instellingen de CCK Wasm Project Descriptor biedt.

## Verloop van de build [#what-happens-when-you-build]

De CCK werkt op een kopie van de content, zodat de scène haar scripts en instellingen behoudt.

1. De CCK verzamelt alle scriptcomponenten in de content, op actieve en inactieve objecten, plus de scripts onder Included Scripts op de projectdescriptor.
2. De CCK slaat de waarden uit de Inspector voor elk script op (zie [Serialisatie](serialization.md)) en leidt de UnityEvent-aanroepen naar de scripts om (zie [Omleiding van UnityEvent-aanroepen](unity-events-rewiring.md)).
3. De CCK installeert de buildhulpmiddelen als ze ontbreken of verouderd zijn.
4. De CCK compileert alle verzamelde scriptbestanden samen tot één module. De voortgangsbalk toont "Compiling Wasm" en "Compiling Scripts".
5. De CCK importeert het resultaat als `Assets/WasmModule.wasm` ("Importing Compiled Wasm Module") en verpakt het met de content.

Bij content zonder scripts vervalt de compilatie. Na een geslaagde build start Build & Test ChilloutVR met de content lokaal op. Build & Upload gaat verder met de upload.

## De eerste build [#the-first-build]

Bij de eerste build op een computer downloadt de CCK drie hulpmiddelen naar een map CVRBuildTools. Alle volgende builds gebruiken die opnieuw:

| Map | Inhoud | Downloadbron |
| --- | --- | --- |
| `local-dotnet` | .NET SDK 10.0.100-preview.5.25277.114, de compiler | `dot.net` |
| `wasi-sdk` | WASI SDK 25.0, de toolchain voor WebAssembly | `github.com` |
| `CCKWasmModule` | CCK WASM-module 0.0.86, de Unity- en CVR-API waartegen de scripts compileren | `files.chilloutvr.net` |

De map is `%LOCALAPPDATA%\ChilloutVR\CVRBuildTools` op Windows en `~/.local/share/ChilloutVR/CVRBuildTools` op Linux. Tijdens het downloaden toont de voortgangsbalk "Installing .NET SDK", "Installing WASI SDK" en "Installing CCK Wasm Module". Bij de eerste compilatie haalt de CCK ook de compilerpakketten op, waaronder de WebAssembly-compiler uit de Microsoft-pakketbron `dotnet-experimental` op `pkgs.dev.azure.com` en de overige pakketten van `nuget.org`. De eerste build duurt daarom enkele minuten en vereist een internetverbinding waarmee beide sites bereikbaar zijn. Zodra een CCK-update nieuwere versies voorschrijft, downloadt de volgende build die opnieuw. De CCK installeert de hulpmiddelen uitsluitend in editors op Windows en Linux.

Bij een mislukte installatie toont de Console `Failed to install .NET SDK 10.0.100-preview.5.25277.114`, `Failed to install WASI SDK 25.0` of `Failed to install latest CCK Wasm Module` met de reden erbij. Controleer of de editor de genoemde hosts kan bereiken, verwijder de map met de mislukte installatie binnen CVRBuildTools en bouw opnieuw. Als de eerste compilatie mislukt bij het ophalen van de pakketten, controleer dan ook of de editor `pkgs.dev.azure.com` en `nuget.org` kan bereiken.

## Locatie van buildfouten [#where-build-errors-appear]

Compileerfouten verschijnen als rode regels in de Console van Unity, één per probleem, in deze vorm:

```text
<project>/Assets/Scripts/Door.cs(12,19): error CS1061: 'Transform' does not contain a definition for 'positon' and no accessible extension method 'positon' accepting a first argument of type 'Transform' could be found [<project>/Library/CCKWasmBuilds/<id>/WasmModule.csproj]
WasmCompilationException: Failed To Compile Wasm. dotnet publish exited with code 1.
```

Vóór `: error` staan het bestand, het regelnummer en de kolom. Daarna volgen de foutcode en de melding. De build stopt vervolgens met een `WasmCompilationException` waarin de uitvoer van de compiler wordt herhaald. Het dialoogvenster "Script Compilation Failed" vermeldt alleen "Check logs for more info". Scrol daarom altijd omhoog naar de rode regels. Gele waarschuwingen onderbreken de build niet.

Unity compileert de scripts ook, maar gebruikt daarbij de volledige Unity-API. De WASM-compilatie gebruikt de CCK WASM-module, die een kleinere API biedt. Code die Unity accepteert kan hier dus alsnog mislukken, meestal met `CS0103` of `CS0246` voor een type of API-element dat de sandbox niet bevat. Sommige fouten verwijzen naar gegenereerde bestanden zoals `Door.WasmBehaviour.g.cs`. De oorzaak ligt dan in de declaraties van het script, bijvoorbeeld een `public readonly` veld (`CS0192`) of een `private` gebeurtenismethode in een basisklasse (`CS0122`). [Compileerfouten en foutopsporing](errors-and-debugging.md) verklaart de meest voorkomende foutcodes. De [Scriptvalidator](validator.mdx) meldt dezelfde fouten zonder een build in Unity.

Als de compilatie slaagt maar de import van de module mislukt, stopt de build met `FileNotFoundException: Compiled wasm module Assets/WasmModule.wasm was not found or failed to import.`

## Debug- en Release-builds [#debug-and-release-builds]

| Build | Toepassing | Resultaat |
| --- | --- | --- |
| Release | Build & Test en Build & Upload, tenzij Enable Debugging aanstaat | Een kleinere, snellere module. De tekst van een uitzondering bevat geen stacktrace. |
| Debug | Enable Debugging op de projectdescriptor, en altijd in de testmodus van de CCK in de editor | Een grotere, tragere module. Bij een uitzondering die het script logt, worden alle doorlopen methoden met het bestand en regelnummer vermeld, samen met de instructie die daar werd uitgevoerd. |

Een Debug-build verandert één merkbaar aspect van de uitvoering. Elke uitzondering die binnen een `try`-blok optreedt, bereikt de `catch`-clausules verpakt in een andere uitzondering, met de oorspronkelijke uitzondering als `InnerException`. Een clausule met een specifiek type zoals `catch (FormatException)` komt daardoor in een Debug-build nooit overeen en de `Message` van de omhullende uitzondering wijkt af van de oorspronkelijke melding. Vang `Exception` op en lees `e.GetBaseException()` uit. Dat levert in beide builds dezelfde uitzondering op (zie [Uitvoering van scripts](architecture.md#when-your-script-throws)).

Zet Enable Debugging aan tijdens het opsporen van een uitzondering en schakel de instelling vóór het uploaden weer uit.

## Reflectie [#reflection]

Bij het bouwen laat de compiler de metadata voor reflectie weg om de module klein te houden. Daardoor werken `Type.GetType`, `GetMethod`, `Activator.CreateInstance` en vergelijkbare aanroepen niet. Enable Reflection op de projectdescriptor behoudt de metadata, waardoor de module aanzienlijk groter wordt.

## Projectdescriptor [#project-descriptor]

De CCK Wasm Project Descriptor is optioneel. Voeg deze bij behoefte aan een van de instellingen toe aan het hoofdobject van de content, het object met de CVR World, CVR Spawnable of CVR Avatar, via Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor. De projectdescriptor blijft in de editor en wordt niet geüpload.

| Veld | Werking |
| --- | --- |
| Enable Debugging | Bouwt een Debug-module (zie hierboven). |
| Enable Reflection | Behoudt metadata voor reflectie in de module. |
| Included Scripts | Scriptbestanden die in de module worden gecompileerd, ook als ze niet op een object in de content staan. Bij elk item staat een selectievakje om het uit te schakelen. |
| Project Defines | Extra preprocessorsymbolen voor `#if`, elk met een selectievakje. |
| External Project Path | Een map met een eigen C#-project dat in plaats van het gegenereerde project wordt gebouwd (zie hieronder). |

Gebruik Included Scripts voor hulpklassen die geen componenten zijn. Omdat het toevoegen van eigen scriptklassen tijdens het uitvoeren met `AddComponent<T>()` in de huidige spelbuild tot een uitzondering leidt, moeten zulke scripts op objecten staan. Selecteer de scripts in het Project-venster om ze snel aan de lijst toe te voegen, kies Assets > ChilloutVR > Add To Wasm Project Descriptor en selecteer vervolgens de content. De CCK voegt de projectdescriptor toe als deze ontbreekt.

Project Defines worden teruggebracht tot letters, cijfers en underscores. Begin elk symbool met een letter of underscore. Als de huidige CCK tekens aan het begin moet verwijderen, verwijdert die ook evenveel tekens aan het einde. De preprocessorsymbolen voor het contenttype die het buildproces automatisch toevoegt, staan onder [Preprocessorsymbolen](authoring.md#compile-defines).

## Pad naar een extern project [#external-project-path]

Stel External Project Path in voor het gebruik van NuGet-pakketten of een eigen projectindeling. De CCK voert dan `dotnet publish` uit in die map in plaats van een project te genereren. De CCK voegt de scripts uit de scène niet aan dat project toe. Bij het ophalen van de pakketten gelden de eigen NuGet-instellingen plus de twee pakketbronnen die `WasmModule.props` toevoegt, namelijk `nuget.org` en de bron `dotnet-experimental` op `pkgs.dev.azure.com`. Vóór elke build schrijft de CCK `UnityEventRegister.cs` naar de map. Daarna verwacht de CCK de module op `Assets/WasmModule.wasm` in het Unity-project.

Het project moet daarom `WasmModule.props` uit de CCK WASM-module importeren, de assemblynaam `WasmModule` behouden, `WasmOutputPath` instellen op de map `Assets` van het Unity-project, zelf het preprocessorsymbool voor het contenttype definiëren en `UnityEventRegister.cs` compileren samen met precies de scriptklassen die de content gebruikt. Het buildproces nummert scriptklassen op naam. Een extra `WasmBehaviour`-klasse in het project die niet in de content wordt gebruikt, leidt er dus toe dat het spel de verkeerde scripts aanmaakt.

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

De knop Generate Project vraagt om een map en maakt daar een basisbestand `WasmModule.csproj` aan waarin het uitvoerpad en de import al zijn ingesteld. Reflectie blijft aanstaan en het bestand bevat geen preprocessorsymbool voor het contenttype of lijst met scripts. Een project zonder scriptlijst compileert elk `.cs`-bestand in de projectmap, inclusief `UnityEventRegister.cs`.

## Verbose Wasm Build [#verbose-wasm-build]

Op het tabblad Settings van het CCK-paneel staat de schakelaar Verbose Wasm Build. Als deze aanstaat, verschijnt elke uitvoerregel van de compiler in de Console en schrijft de compiler een binair buildlogbestand (`msbuild.binlog`) naar de projectmap. Het gegenereerde project staat in `Library/CCKWasmBuilds/` in het Unity-project, in een map met als naam een ID dat de CCK aan elk stuk content toekent.

## Builduitvoer [#build-output]

| Uitvoer | Toelichting |
| --- | --- |
| `Assets/WasmModule.wasm` | De module van de laatst gebouwde content. Elke build overschrijft dit bestand. Bewerk het daarom niet en laat het buiten versiebeheer. |
| `Library/CCKWasmBuilds/<id>/WasmModule.csproj` | Het gegenereerde project. De CCK schrijft dit bestand alleen opnieuw als de inhoud verandert. |
| `Library/CCKWasmBuilds/<id>/UnityEventRegister.cs` | Gegenereerd aan de hand van de UnityEvent-velden van de scripts. De CCK schrijft dit bestand alleen opnieuw als het verandert. |

## Verwante onderwerpen [#related]

[Ontwikkeling van WASM-scripts](authoring.md) behandelt het schrijven van scripts, [Compileerfouten en foutopsporing](errors-and-debugging.md) de foutcodes en het logbestand van het spel, en [Problemen en oplossingen](troubleshooting.md) de meest voorkomende problemen bij de eerste build.
