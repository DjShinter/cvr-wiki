---
title: "Ditt første skript i Lua"
description: "Skriv ditt første Lua-skript for ChilloutVR. Få en rekvisitt til å skrive ut \"Hello, world!\" og lær de grunnleggende begrepene underveis."
tags: [lua, tutorial]
sourceHash: "b842d4249a8b"
---

I det første skriptet ditt får du en kube til å skrive ut «Hello, world!» når du setter den ut. Legg til en `CVRLuaClientBehaviour` på kuben, gi komponenten et nytt CVR Lua Script som kaller `print("Hello, world!")` i `Start()`, og last opp kuben som en rekvisitt. Underveis får du forklart Lua-begrepene du trenger.

## Komponenten

Komponenten `CVRLuaClientBehaviour` holder på skriptet og kjører det.

1. Velg *GameObject* > *3D Object* > *Cube* i Unity Editor for å opprette en kube.
2. Velg kuben.
3. Klikk på *Add Component* nederst i Inspector, søk etter `cvrlua` og velg *CVR Lua Client Behaviour*.

## Skriptet

1. Opprett gjerne en mappe til skriptene dine, for eksempel `Lua/Hello World`. Mappa er valgfri, men gjør det lettere å holde orden.
2. Høyreklikk på mappa, og velg *Create* > *CVR Lua Script*.
3. Gi fila navnet `helloworld.lua`, og tilordne den til skriptfeltet på komponenten.
4. Åpne prosjektmappa (mappa som inneholder `Assets`) i VSCode, og åpne deretter `helloworld.lua`. Hvis du ikke har satt opp VSCode ennå, se [Kom i gang](/lua/getting-started/).

## Hva malen inneholder

```lua
-- Start is called before the first frame update
function Start()

end

-- Update is called once per frame
function Update()

end
```

Malen bruker allerede to ting fra Lua, funksjoner og kommentarer.

En *funksjon* begynner med nøkkelordet `function` og et navn. Navnet kan verken inneholde mellomrom eller begynne med et siffer. Etter navnet kommer null eller flere *argumenter* i parentes, så *setningene* som skal kjøres, og til slutt `end`. Funksjoner kan ta imot argumenter av ulike typer, som *tall*, *strenger* (tekst) og *tabeller* (lister eller samlinger av nøkkel-verdi-par). De kan også *returnere* en verdi.

To bindestreker (`--`) innleder en *kommentar*. Tolken hopper over kommentarer, så de er bare til hjelp for den som leser koden.

Som en `MonoBehaviour` i Unity starter skriptkomponenten når CVR oppretter en instans av avataren, rekvisitten eller verdensobjektet ditt, og den lever til objektet blir ødelagt. CVR kaller `Start()` én gang når skriptet starter, og kaller deretter `Update()` for hvert bilde så lenge komponenten er aktiv. [Hendelser](/lua/api/events/) viser alle funksjonene CVR kan kalle.

## Skriv ut meldingen

Legg inn et kall til `print` i `Start()`.

```lua
-- Start is called before the first frame update
function Start()
    print("Hello, world!")
end

-- Update is called once per frame
function Update()

end
```

`print` er en innebygd funksjon. I CVR skriver den meldingen til spilloggen og skriptkonsollen i spillet.

Når det eneste argumentet er en strengliteral, lar Lua deg sløyfe parentesene. Dermed gjør `print "Hello, world!"` det samme kallet. Slike snarveier kalles *syntaktisk sukker*.

Argumentene er *posisjonelle*. Den første verdien du sender inn, blir den første parameteren i funksjonen, den neste verdien blir den andre parameteren, og så videre.

## Last opp

Legg til en `CVRSpawnable` på kuben, og last den opp som en rekvisitt. Når du setter den ut i spillet, vises «Hello, world!» i spilloggen og skriptkonsollen.
