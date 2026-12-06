---
title: "Første Lua-skript"
description: "Lag en prop som skriver ut \"Hello, world!\" i ChilloutVR, og lær de grunnleggende Lua-begrepene underveis."
tags: [lua, tutorial]
sourceHash: "b842d4249a8b"
---

I dette eksemplet lager du en kube som skriver ut «Hello, world!» når den settes ut. Legg til en `CVRLuaClientBehaviour` på kuben og knytt et nytt CVR Lua Script til komponenten. La skriptet kalle `print("Hello, world!")` i `Start()`, og last deretter opp kuben som en prop. Veiledningen forklarer Lua-begrepene du trenger underveis.

## Skriptkomponenten [#the-component]

Lua-skriptet er knyttet til `CVRLuaClientBehaviour`, som kjører det.

1. Opprett en kube i Unity-editoren med *GameObject* > *3D Object* > *Cube*.
2. Marker kuben.
3. Klikk på *Add Component* nederst i Inspector, søk etter `cvrlua` og velg *CVR Lua Client Behaviour*.

## Skriptfilen [#the-script]

1. Opprett en mappe til skriptene, for eksempel `Lua/Hello World`, hvis du vil holde dem samlet. Mappen er valgfri.
2. Høyreklikk på mappen og velg *Create* > *CVR Lua Script*.
3. Gi filen navnet `helloworld.lua` og tilordne den til skriptfeltet på komponenten.
4. Åpne prosjektmappen, altså mappen som inneholder `Assets`, i VSCode. Åpne så `helloworld.lua`. Hvis VSCode ikke er konfigurert ennå, følger du [Grunnoppsett for Lua](/lua/getting-started/).

## Funksjoner og kommentarer i malen [#what-the-template-contains]

```lua
-- Start is called before the first frame update
function Start()

end

-- Update is called once per frame
function Update()

end
```

CCK-malen viser hvordan funksjoner og kommentarer ser ut i Lua.

Når du definerer en *funksjon*, skriver du nøkkelordet `function` etterfulgt av et navn. Navnet kan verken inneholde mellomrom eller begynne med et siffer. Etter navnet setter du parenteser med null eller flere *argumenter*, fulgt av *setningene* funksjonen skal kjøre, og til slutt `end`. Funksjonen kan ta imot argumenter av ulike typer, for eksempel *tall*, *strenger* (tekst) eller *tabeller* (lister eller samlinger av nøkkel-verdi-par), og den kan *returnere* en verdi.

En *kommentar* begynner med to bindestreker (`--`). Tolken ser bort fra kommentarer når skriptet kjører, så de er bare til hjelp for den som leser koden.

Lua-skriptkomponenten følger samme livssyklus som en `MonoBehaviour` i Unity. Komponenten starter når CVR instansierer avataren, proppen eller verdensobjektet, og varer til objektet blir ødelagt. CVR kaller `Start()` én gang ved oppstart og deretter `Update()` for hvert bilde så lenge komponenten er aktiv. [Hendelser](/lua/api/events/) gir en oversikt over alle funksjonene CVR kan kalle.

## Utskrift av meldingen [#print-the-message]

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

Den innebygde funksjonen `print` skriver meldingen både til spilloggen og til skriptkonsollen i CVR.

Hvis det eneste argumentet er en streng som står direkte i koden, kan du utelate parentesene. Derfor er `print "Hello, world!"` det samme kallet. Slike forenklinger av skrivemåten kalles *syntaktisk sukker*.

Argumentene er *posisjonelle*, slik at den første verdien i kallet går til funksjonens første parameter, den andre verdien til den andre parameteren, og så videre.

## Opplasting av proppen [#upload]

Legg til en `CVRSpawnable` på kuben og last den opp som en prop. Når du setter ut proppen i spillet, vises «Hello, world!» både i spilloggen og i skriptkonsollen.
