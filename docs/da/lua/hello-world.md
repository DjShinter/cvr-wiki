---
title: "Det første Lua-script"
description: "Skriv det første Lua-script til ChilloutVR, som skriver \"Hello, world!\" fra en prop, upload proppen, og find beskeden i spillet. Undervejs introduceres de grundlæggende begreber."
tags: [lua, tutorial]
sourceHash: "2d783b45639c"
---

I det første eksempel skal du lave en prop formet som en terning, der skriver "Hello, world!", når den spawnes. Tilføj komponenten `CVR Lua ClientBehaviour` på terningen, og tilknyt et nyt CVR Lua Script, der kalder `print("Hello, world!")` i `Start()`. Upload derefter terningen som en prop, og læs beskeden i spillet. Undervejs gennemgår siden de få Lua-begreber, du har brug for.

## Opsætning af terningen [#set-up-the-cube]

1. Opret en terning i Unity-editoren via *GameObject* > *3D Object* > *Cube*.
2. Vælg terningen, klik på *Add Component*, og tilføj *CVR Spawnable*. Det gør terningen til en prop.
3. Klik på *Add Component* igen, søg efter `Lua`, og vælg *CVR Lua ClientBehaviour* (under *ChilloutVR*). Komponenten indeholder og kører scriptet.

Komponenten viser to afsnit. Under Lua Script findes indstillingen "Run only for Prop's Spawner", som er slået til som standard og betyder, at kun spilleren, der spawnede proppen, kører scriptet. Her findes også feltet Script Asset og en forhåndsvisning af scriptets tekst. Under Bound Objects angives andre objekter, som scriptet har brug for. Dette script behøver ingen.

## Oprettelse af scriptet [#create-the-script]

1. Opret en mappe til dine scripts, f.eks. `Lua/Hello World`. Mappen er valgfri, men gør det lettere at holde styr på filerne.
2. Højreklik på mappen, og vælg *Create* > *CVR Lua Script*.
3. Navngiv filen `helloworld.lua`, og træk den til feltet Script Asset på komponenten.
4. Åbn projektmappen (mappen, der indeholder `Assets`) i VSCode, og åbn derefter `helloworld.lua`. Hvis VSCode endnu ikke er sat op, se [Projektopsætning til Lua](/lua/getting-started/).

## Skabelonens indhold [#what-the-template-contains]

```lua
-- Start is called before the first frame update
function Start()

end

-- Update is called once per frame
function Update()

end
```

Skabelonen bruger allerede to grundlæggende dele af Lua-sproget, funktioner og kommentarer.

En *funktion* begynder med nøgleordet `function` og et navn, som hverken må indeholde mellemrum eller begynde med et ciffer. Efter navnet følger nul eller flere *argumenter* i parentes, derefter de *instruktioner*, der skal køres, og til sidst `end`. Funktioner kan tage imod argumenter af mange forskellige typer, f.eks. *tal*, *strenge* (tekst) og *tabeller* (lister eller samlinger af nøgle-værdi-par), og kan *returnere* en værdi.

To bindestreger (`--`) markerer begyndelsen på en *kommentar*. Fortolkeren ignorerer kommentarer, så de er kun til for dem, der læser koden.

`Start` og `Update` er *hændelser*, dvs. funktioner med særlige navne, som spillet kalder automatisk. Ligesom en `MonoBehaviour` i Unity starter scriptet, når spillet indlæser avataren, proppen eller objektet i verdenen, og findes, indtil objektet destrueres. Spillet kalder `Start()` én gang ved scriptopstart og derefter `Update()` for hvert billede, så længe komponenten er aktiveret. Under [Hændelser](/lua/api/events/) findes alle de funktioner, spillet kan kalde.

## Udskrivning af beskeden [#print-the-message]

Tilføj et kald til `print` i `Start()`, og slet den tomme `Update()`, da scriptet ikke har brug for den.

```lua
-- Start is called before the first frame update
function Start()
    print("Hello, world!")
end
```

`print` er en indbygget funktion. I ChilloutVR skriver den beskeden til scriptloggen, som kan læses i spillet.

Når det eneste argument er en streng, der står direkte i koden, tillader Lua, at parenteserne udelades, så `print "Hello, world!"` er det samme kald. Den slags forenklinger af syntaksen kaldes *syntaktisk sukker*.

Argumenter er *positionsbestemte*, så den første værdi i kaldet bliver funktionens første parameter, den anden bliver den anden parameter og så videre.

Gem filen, og skift tilbage til Unity. Forhåndsvisningen af scriptet på komponenten viser nu den nye linje, hvilket betyder, at Unity har registreret ændringen.

## Upload og test [#upload-and-test]

1. Kontrollér, at du bruger Steam-grenen public-scripting eller public-nightly. Standardgrenen kører ingen scripts.
2. Upload terningen som en prop med CCK.
3. Spawn proppen i spillet.
4. Åbn hovedmenuen, og find Lua-konsollen. Den viser de aktive scripts efter scriptassetets navn. Vælg `helloworld`. Dets log viser `print: Hello, world!`.

Den samme linje findes i spillets `Player.log` efter præfikset `[Lua]` sammen med terningens sti og navn.

```text
[Lua] /<path of the object>:Client Lua[<object name>]: print: Hello, world!
```

Under [Spillets log](/logs/) er placeringen af `Player.log` beskrevet.

Da "Run only for Prop's Spawner" er slået til, er det kun din egen spilklient, der kører scriptet. En ven, der ser terningen, kører ikke scriptet og får derfor ingen besked i sin log. Hvis indstillingen slås fra, kører hver spiller, hvis indholdsfilter tillader scripts på dine props, sin egen kopi og skriver sin egen besked. Som standard gælder det kun dine venner, da Scripts-filteret for props blokerer scripts på props fra spillere, der ikke er venner.

## Hvorfor vises beskeden ikke? [#if-nothing-shows-up]

Kontrollér, at feltet Script Asset på komponenten er udfyldt, at forhåndsvisningen viser din kode, og at spillet kører på en gren med scriptunderstøttelse. Se derefter efter en linje i Lua-konsollen, der begynder med `Syntax Error:` (i `Player.log` står den samme tekst efter præfikset `[Lua] ...:`). Det betyder, at fortolkeren ikke kunne læse scriptet, og at ingen del af det blev kørt. En linje, der begynder med `Script Runtime Exception (Deferred):`, betyder, at fortolkeren kunne læse scriptet, men at en hændelse som `Start` stødte på en fejl, f.eks. et kald til en funktion med et forkert stavet navn som `prnt`. Beskeden angiver scriptets sti og linjenummer, og scriptet forbliver stoppet, indtil du spawner proppen igen. Scripts på dine egne props kommer igennem indholdsfilteret, medmindre du har indstillet Scripts-filteret for props til at blokere alle.
