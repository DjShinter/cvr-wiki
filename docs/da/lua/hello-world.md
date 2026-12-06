---
title: "Det første Lua-script"
description: "Lav en prop, der skriver \"Hello, world!\" i ChilloutVR, og lær de grundlæggende Lua-begreber, mens du skriver scriptet."
tags: [lua, tutorial]
sourceHash: "b842d4249a8b"
---

I det første eksempel skriver en terning "Hello, world!", når du spawner den. Tilføj en `CVRLuaClientBehaviour` til terningen med et nyt CVR Lua Script, der kalder `print("Hello, world!")` i `Start()`, og upload derefter terningen som en prop. Undervejs introducerer eksemplet de Lua-begreber, du skal bruge.

## Scriptkomponenten [#the-component]

Komponenten `CVRLuaClientBehaviour` knytter scriptet til terningen og kører det i spillet.

1. Opret en terning i Unity-editoren ved at vælge *GameObject* > *3D Object* > *Cube*.
2. Vælg terningen.
3. Klik på *Add Component* nederst i Inspector, søg efter `cvrlua`, og vælg *CVR Lua Client Behaviour*.

## Scriptfilen [#the-script]

1. Opret eventuelt en mappe til dine scripts, f.eks. `Lua/Hello World`, så filerne er samlet ét sted.
2. Højreklik på den mappe, scriptet skal ligge i, og vælg *Create* > *CVR Lua Script*.
3. Navngiv filen `helloworld.lua`, og træk den til komponentens scriptfelt.
4. Åbn projektmappen i VSCode (den mappe, der indeholder `Assets`), og åbn derefter `helloworld.lua`. Sæt først VSCode op som beskrevet under [Projektopsætning til Lua](/lua/getting-started/), hvis opsætningen mangler.

## Skabelonens indhold [#what-the-template-contains]

```lua
-- Start is called before the first frame update
function Start()

end

-- Update is called once per frame
function Update()

end
```

Skabelonen viser to grundlæggende dele af Lua-sproget, funktioner og kommentarer.

En *funktion* indledes med nøgleordet `function` og et navn, der hverken må indeholde mellemrum eller begynde med et ciffer. Efter navnet står nul eller flere *argumenter* i parentes. Derefter følger de *instruktioner*, som funktionen skal køre, og til sidst `end`. En funktion kan tage imod argumenter af forskellige typer, f.eks. *tal*, *strenge* (tekst) eller *tabeller* (lister eller samlinger af nøgle-værdi-par), og den kan *returnere* en værdi.

To bindestreger (`--`) markerer begyndelsen på en *kommentar*. Kommentarer er til for dem, der læser koden, da fortolkeren springer dem over.

Ligesom en `MonoBehaviour` i Unity starter Lua-komponenten, når CVR opretter en instans af den avatar, den prop eller det objekt i en verden, som komponenten sidder på. Komponenten findes, indtil objektet bliver destrueret. CVR kalder `Start()` én gang, når scriptet starter, og derefter `Update()` for hvert billede, så længe komponenten er aktiv. Under [Hændelser](/lua/api/events/) står alle de funktioner, CVR kan kalde.

## Beskeden i loggen og scriptkonsollen [#print-the-message]

Sæt kaldet til `print` ind i `Start()`.

```lua
-- Start is called before the first frame update
function Start()
    print("Hello, world!")
end

-- Update is called once per frame
function Update()

end
```

I CVR skriver den indbyggede funktion `print` beskeden til både spillets log og scriptkonsollen i spillet.

Hvis kaldets eneste argument er en streng, der står direkte i koden, tillader Lua, at parenteserne udelades. Kaldet kan derfor også skrives som `print "Hello, world!"`. Den slags forkortelser i syntaksen kaldes *syntaktisk sukker*.

Argumenter er *positionsbestemte*, så rækkefølgen afgør, hvilken parameter hver værdi bliver tildelt. Første værdi går til første parameter, anden værdi til anden parameter og så videre.

## Upload [#upload]

Sæt en komponent af typen `CVRSpawnable` på terningen, og upload terningen som en prop. Når du spawner proppen i spillet, skriver scriptet "Hello, world!" til både spillets log og scriptkonsollen.
