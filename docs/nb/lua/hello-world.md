---
title: "Første Lua-skript"
description: "Skriv et første Lua-skript for ChilloutVR som skriver ut \"Hello, world!\" fra en prop, last det opp og finn utskriften i spillet. Underveis lærer du grunnleggende Lua-begreper."
tags: [lua, tutorial]
sourceHash: "2d783b45639c"
---

I det første eksemplet lager du en prop i form av en kube som skriver ut «Hello, world!» når den settes ut. Legg til en `CVR Lua ClientBehaviour` på kuben og knytt et nytt CVR Lua Script til komponenten. La skriptet kalle `print("Hello, world!")` i `Start()`, last opp kuben som en prop og les meldingen i spillet. Underveis forklarer veiledningen Lua-begrepene du trenger.

## Oppsett av kuben [#set-up-the-cube]

1. Opprett en kube i Unity-editoren via *GameObject* > *3D Object* > *Cube*.
2. Marker kuben, klikk på *Add Component* og legg til *CVR Spawnable*. Da blir kuben en prop.
3. Klikk på *Add Component* igjen, søk etter `Lua` og velg *CVR Lua ClientBehaviour* (under *ChilloutVR*). Denne komponenten inneholder og kjører skriptet.

Komponenten har to seksjoner. Under Lua Script finner du innstillingen «Run only for Prop's Spawner», som er på som standard og gjør at bare spilleren som satte ut proppen, kjører skriptet. Her finner du også feltet Script Asset og en forhåndsvisning av skriptteksten. Under Bound Objects angir du andre objekter skriptet trenger. Dette skriptet trenger ingen.

## Oppretting av skriptet [#create-the-script]

1. Opprett en mappe for skriptene, for eksempel `Lua/Hello World`. Mappen er valgfri, men gjør det lettere å holde orden.
2. Høyreklikk på mappen og velg *Create* > *CVR Lua Script*.
3. Gi filen navnet `helloworld.lua` og dra den til feltet Script Asset på komponenten.
4. Åpne prosjektmappen (mappen som inneholder `Assets`) i VSCode. Åpne deretter `helloworld.lua`. Se [Grunnoppsett for Lua](/lua/getting-started/) hvis VSCode ennå ikke er konfigurert.

## Innhold i malen [#what-the-template-contains]

```lua
-- Start is called before the first frame update
function Start()

end

-- Update is called once per frame
function Update()

end
```

Malen viser allerede to grunnleggende elementer i Lua, nemlig funksjoner og kommentarer.

En *funksjon* begynner med nøkkelordet `function` etterfulgt av et navn som ikke kan inneholde mellomrom eller begynne med et siffer. Etter navnet følger null eller flere *argumenter* i parentes, deretter *setningene* som skal kjøres, og til slutt `end`. Funksjoner kan ta imot argumenter av mange typer, som *tall*, *strenger* (tekst) og *tabeller* (lister eller samlinger av nøkkel-verdi-par), og de kan *returnere* en verdi.

To bindestreker (`--`) innleder en *kommentar*. Tolken ser bort fra kommentarene, som bare er til hjelp for den som leser koden.

`Start` og `Update` er *hendelser*, altså funksjoner med bestemte navn som spillet kaller automatisk. I likhet med en `MonoBehaviour` i Unity starter skriptet når spillet laster inn avataren, proppen eller verdensobjektet, og det eksisterer til objektet blir ødelagt. Spillet kaller `Start()` én gang ved oppstart og deretter `Update()` for hvert bilde så lenge komponenten er aktiv. [Hendelser](/lua/api/events/) gir en oversikt over alle funksjonene spillet kan kalle.

## Utskrift av meldingen [#print-the-message]

Legg til et kall til `print` i `Start()`, og slett den tomme funksjonen `Update()`, som dette skriptet ikke trenger.

```lua
-- Start is called before the first frame update
function Start()
    print("Hello, world!")
end
```

`print` er en innebygd funksjon. I ChilloutVR skriver den meldingen til skriptloggen, som du kan lese i spillet.

Når det eneste argumentet er en streng som står direkte i koden, kan du utelate parentesene i Lua. Dermed er `print "Hello, world!"` det samme kallet. Slike forenklinger av skrivemåten kalles *syntaktisk sukker*.

Argumentene er *posisjonelle*, slik at den første verdien i kallet blir funksjonens første parameter, den andre blir den andre parameteren, og så videre.

Lagre filen og bytt tilbake til Unity. Den nye linjen vises nå i komponentens forhåndsvisning av skriptet, slik at du ser at Unity har registrert endringen.

## Opplasting og testing [#upload-and-test]

1. Sjekk at spillet bruker Steam-grenen public-scripting eller public-nightly. Standardgrenen kjører ikke skript.
2. Last opp kuben som en prop med CCK.
3. Sett ut proppen i spillet.
4. Åpne hovedmenyen og se i Lua-konsollen. Den viser skript som kjører, etter navnet på skriptressursen. Velg derfor `helloworld`. Loggen viser `print: Hello, world!`.

Den samme linjen står i spillets `Player.log`, etter prefikset `[Lua]` sammen med kubens sti og navn.

```text
[Lua] /<path of the object>:Client Lua[<object name>]: print: Hello, world!
```

Se [Spillogger](/logs/) for å finne `Player.log`.

Siden «Run only for Prop's Spawner» er på, kjører bare din klient skriptet. En venn som ser kuben, kjører ikke skriptet og får ingen melding i loggen. Slå av innstillingen, så kjører hver spiller som har et innholdsfilter som tillater skript på proppene dine, sin egen kopi og får sin egen melding. Med standardinnstillingene gjelder dette bare vennene dine, fordi Scripts-filteret for propper blokkerer skript på propper fra spillere som ikke er venner.

## Hvorfor vises ingen melding? [#if-nothing-shows-up]

Sjekk at komponentens Script Asset-felt er tilordnet, at forhåndsvisningen viser koden, og at du bruker en Steam-gren med støtte for skript. Se deretter etter en oppføring i Lua-konsollen som begynner med `Syntax Error:` (i `Player.log` står samme tekst etter prefikset `[Lua] ...:`). Det betyr at tolken fant en syntaksfeil i skriptet, og at ingen kode ble kjørt. En oppføring som begynner med `Script Runtime Exception (Deferred):`, betyr at tolken kunne lese skriptet, men at en hendelse som `Start` førte til en feil, for eksempel et kall til en feilstavet funksjon som `prnt`. Meldingen oppgir skriptets sti og linjenummer. Skriptet forblir stoppet til du setter ut proppen på nytt. Skript på dine egne propper passerer innholdsfilteret med mindre du har satt Scripts-filteret for propper til å blokkere alle.
