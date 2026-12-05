---
title: "Dit første Lua-script"
description: "Skriv dit første Lua-script til ChilloutVR med en prop, der logger \"Hello, world!\", og lær de grundlæggende begreber undervejs."
tags: [lua, tutorial]
sourceHash: "b842d4249a8b"
---

Dit første script skal få en terning til at skrive "Hello, world!", når du spawner den. Sæt en `CVRLuaClientBehaviour` på terningen, og giv komponenten et nyt CVR Lua Script, der kalder `print("Hello, world!")` i `Start()`. Derefter uploader du terningen som en prop. Undervejs lærer du de Lua-begreber, du skal bruge.

## Komponenten

Du knytter scriptet til terningen med komponenten `CVRLuaClientBehaviour`, som også kører det.

1. Opret en terning i Unity Editor via *GameObject* > *3D Object* > *Cube*.
2. Markér terningen.
3. Klik på *Add Component* nederst i Inspector, søg efter `cvrlua`, og vælg *CVR Lua Client Behaviour*.

## Scriptet

1. Opret en mappe til dine scripts, f.eks. `Lua/Hello World`. Mappen er valgfri, men gør det nemmere at holde styr på filerne.
2. Højreklik på mappen, og vælg *Create* > *CVR Lua Script*.
3. Giv filen navnet `helloworld.lua`, og sæt den ind i komponentens scriptfelt.
4. Åbn projektmappen (den, der indeholder `Assets`) i VSCode, og åbn derefter `helloworld.lua`. Hvis du mangler at sætte VSCode op, så se [Kom godt i gang med Lua](/lua/getting-started/).

## Hvad skabelonen indeholder

```lua
-- Start is called before the first frame update
function Start()

end

-- Update is called once per frame
function Update()

end
```

Skabelonen bruger allerede to ting fra Lua: funktioner og kommentarer.

En *funktion* begynder med nøgleordet `function` efterfulgt af et navn. Navnet må ikke indeholde mellemrum eller begynde med et ciffer. Efter navnet kommer en parentes med nul eller flere *argumenter*, derefter de *instruktioner*, der skal køres, og til sidst `end`. En funktion kan tage argumenter af mange typer, f.eks. *tal*, *strenge* (tekst) og *tabeller* (lister eller samlinger af nøgler og værdier). Den kan også *returnere* en værdi.

To bindestreger (`--`) indleder en *kommentar*. Fortolkeren springer kommentarer over, så de er kun til dig og andre, der læser koden.

En Lua-komponent fungerer ligesom en `MonoBehaviour` i Unity. Den starter, når CVR opretter en instans af den avatar, prop eller det verdensobjekt, den sidder på. Komponenten forsvinder, når objektet bliver fjernet. CVR kalder `Start()` én gang ved scriptets start og derefter `Update()` for hvert billede, mens komponenten er aktiv. Under [Hændelser](/lua/api/events/) finder du alle de funktioner, CVR kan kalde.

## Skriv beskeden i loggen

Tilføj et kald til `print` i `Start()`.

```lua
-- Start is called before the first frame update
function Start()
    print("Hello, world!")
end

-- Update is called once per frame
function Update()

end
```

`print` er en indbygget funktion. I CVR skriver den beskeden både i spillets log og i spillets scriptkonsol.

Når det eneste argument er en strengliteral, lader Lua dig udelade parenteserne. Kaldet `print "Hello, world!"` gør derfor det samme. Den slags genveje kaldes *syntaktisk sukker*.

Argumenter er *positionsbestemte*. Den første værdi, du sender, hører til funktionens første parameter, den næste til den anden og så videre.

## Upload

Tilføj en `CVRSpawnable` til terningen, og upload den som en prop. Når du spawner den i spillet, vises "Hello, world!" i spillets log og i scriptkonsollen.
