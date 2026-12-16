# Lopen in 6 × 8 meter

Drie scenes zijn gebouwd voor een echte ruimte van **6 m breed en 8 m lang**. Een stap in het echt is een stap in de game.
In VR kun je ook lopen met de sticks van de controllers. Er is geen teleport.
De bestanden heten nog `_5x7`, want de ruimte was eerst 5 × 7 m.

| Scene | Origineel (niet veranderd) |
|---|---|
| `Assets/Scenes/Rens_livingroom_5x7.unity` | `Rens_livingroom_CameraTest.unity` |
| `Assets/Straat_Normal_5x7.unity` | `Straat_Normal.unity` |
| `Assets/Supermarkt_LifeMart_5x7.unity` | `Supermarkt_LifeMart.unity` |

## De route

- **Huis:** één open kamer. Je loopt vrij rond en gaat naar buiten via het halletje in de zuidwesthoek.
- **Straat:** je loopt door een open voortuin of over de stoep naar LifeMart, in de noordoosthoek.
- **LifeMart:** één rondje om het lage middenschap, van de sluis naar de kassa.

De wissel naar de volgende scene gebeurt steeds in een portaal in een hoek van de echte ruimte.
### Het portaal: de wissel die je niet merkt

Een portaal is een kamertje van 1,5 × 1,5 m in een hoek van de echte ruimte. Het heeft twee deuren, een kwartslag van elkaar. Je loopt er dus vanzelf de bocht om.
Van binnen is het portaal in beide scenes **precies hetzelfde**: dezelfde maten, muren, lamp en spullen. Alleen de buitenkant past bij de scene.

1. Je loopt het portaal in. Zodra je hoofd in het midden is, gaat de deur achter je dicht en op slot.
2. Als die deur helemaal dicht is, flikkert de lamp even. Ondertussen laadt de volgende scene.
3. In de nieuwe scene sta je in hetzelfde kamertje. De lamp flikkert nog één keer en daarna gaat de andere deur open als je ernaartoe loopt.

Er is geen wit scherm meer. Je plek en je kijkrichting blijven gelijk, ook als je met de stick hebt gelopen.

| Portaal | Waar | Van | Naar |
|---|---|---|---|
| Halletje (kapstok, bankje, deurmat) | zuidwesthoek | huis, vanuit de kamer | straat, door de voordeur |
| Sluis (wit, matglazen deuren, mandjes) | noordoosthoek | straat, vanaf de stoep | LifeMart, langs het fruit |

De hele ervaring duurt ongeveer **8 minuten**:

| Scene | Tijd | Lopen |
|---|---|---|
| Huis | ± 3 min | ± 11 m |
| Straat | ± 2 min | ± 10 m |
| LifeMart | ± 3 min | ± 17 m |

### 1. Huis: één open kamer met een aparte badkamer

```
 noord ┌──────────────[raam]───────────────────┐
       │ koelkast           haard        stoel │
       │ aanrecht  eettafel  salontafel        │
       │ fornuis   (raam)      bank      plant │ [raam]
       │ aanrecht                              │
       │            vrije ruimte               │
       │ boeken-                     nacht-    │ [raam]
       │ kast                bed     kastje    │
       │┌hal─┐┌─── badkamer ───┐  kledingkast   │
       ││    ││ WC  wastafel  douche│            │
 zuid  └┴────┴┴──────[deur]───────┴────────────┘
```

- Je begint naast het bed. Het nachtkastje met de wekker staat rechts van je, bij het hoofdeinde tegen de oostmuur.
- De bank kijkt naar de haard, met de salontafel en de bal ertussen. In de hoek staat de leesstoel.
- De keuken staat langs de westmuur, met de koelkast in de hoek. Op de eettafel staan de cornflakes en de telefoon.
- De badkamer is een apart kamertje met een deur die open staat. Van west naar oost: WC, wastafel met de spiegel erboven, douche.
- Het halletje in de zuidwesthoek is de enige deur naar buiten. In het huis gaat de voordeur niet open.
- Het midden is vrij, zodat je vanaf het bed de hele kamer ziet.

De meubels en hun scripts komen uit de originele kamer. Het bureau en de stoel daarbij zijn weggelaten. De koelkast en de boekenkast komen uit `Toon Furniture`. De eettafel, de stoelen en de douche zijn eenvoudig zelf gebouwd.
De wekker is aangesloten zoals in `hermon_clock.unity`:
- Bij de start hoor je de eerste zin (`S1Sen1`).
- Na 17 seconden gaat het alarm (`Alarm_sound`). Een seconde later volgt de stem (`S1Sen2`).
- Pak de knop op de wekker vast met de grip. Het alarm en de stem stoppen.
- Na 2 seconden gaat het alarm nog één keer. Dat stop je op dezelfde manier.
- Zonder Arduino op COM10 zie je de rode melding "Arduino connection failed". Die kun je negeren; de wekker werkt gewoon.

### 2. Straat: een open voortuin tussen huis 9 en LifeMart

```
 noord  LifeMart: etalage, bankje      ┌─sluis─┐   → winkel
        ── stoep / plein voor de winkel ┴─deur──┘
   huis │ bloemen                      stoep ↑
    9   │ border     open voortuin     stoep ↑   lage heg, straat, buurman aan de overkant
 (gevel)│            (gras)            stoep ↑
  ┌─────┤                                    │
  │hal  ├─voordeur→  stoep  →  stoep ────────┘   de hoek met de lantaarnpaal
 zuid  heg en gras
```

- Huis 9 staat langs de westkant en LifeMart langs de noordkant. Het midden is een open voortuin met gras, met stoepen eromheen.
- Je stapt uit de voordeur en ziet meteen de winkel aan de overkant van de tuin: de etalage, een bankje en de deur van de sluis.
- Je mag over de stoep lopen of dwars door de tuin. Je loopt niet meer door een gangetje.
- De heggen zijn 80 cm hoog, dus je kijkt eroverheen de straat in.
### 3. LifeMart: een kleine to-go winkel, één rondje

```
 noord  ┌─fruit──────────┬─sluis─┐   hier kom je binnen
        │ koel │ laag    │ kassa │   eind: de kassa vlak voor de sluis
        │ wand │ midden- │ koffie│   heen langs de koelwand: gewoon → Sam
        │      │ schap   │ schap │   terug langs de rechterwand: Sam → bijna leeg
 zuid   └─────[EXIT, dicht]──────┘
```

- Zoals een kleine stadswinkel: donker plafond met lichtlijnen, grijze tegelvloer en witte wanden.
- Je komt binnen via de sluis in de noordoosthoek en loopt naar het westen, langs het fruit in kistjes.
- Links staat een open koelwand. Rechts zijn schappen, een koffiehoek met twee automaten en warme hanglampen, en daarna de kassa.
- Het middenschap is maar 1,4 m hoog, dus je kijkt over de hele winkel heen.
- Groene hangborden geven aan wat waar staat ("Fresh & cold", "Snacks & more").
- Beide gangpaden zijn ongeveer 2 m breed.
- Achterin is alles melk met Sam, en de EXIT-deur gaat niet open.
- Terug bij de kassa vraagt het scherm "Are you Sam?" en zegt het daarna "See you tomorrow, Sam."
- Het scherm wacht tot je eerst achterin bent geweest.
- Bovenop het middenschap staat THIS IS NOT NORMAL. Dat ziet alleen het publiek, vanaf boven.

## Lopen met de controllers

- **Linker stick:** lopen in de richting waarin je kijkt. Je komt zacht op gang.
- **Rechter stick naar links of rechts:** draaien in stappen van 30 graden.
- **Rechter stick naar voren of achteren:** ook lopen. Zo werkt het ook als er maar één controller aan staat.
- Met de stick bots je tegen muren en grote meubels en glijd je erlangs. Lage dingen tot 25 cm stap je over.
- Echt lopen werkt ook nog steeds.
- Bij een wissel in het portaal sta je op dezelfde plek in de kamer en kijk je dezelfde kant op.

Let op: zodra je met de stick loopt, klopt je plek in de game niet meer met de echte ruimte. De grensmuren horen dan bij de muren in de game. Tegen de echte muren beschermt de boundary van de bril (de Guardian).
Kalibreer opnieuw als je weer alleen echt wilt lopen.

Je past snelheid en draaistap aan bij `XR Origin (XR Rig)` > `VR Lopen`. Met `Aan` uit kun je alleen nog echt lopen.

## Grensmuren

Komt je hoofd dichter dan 50 cm bij een echte muur, dan verschijnt er een gemetselde muur. Op 25 cm zie je hem helemaal.
Voor de controllers is dat 30 en 10 cm.

Je past dit aan bij `EchteRuimte_5x7` > `Grensmuren`.

## Kalibreren (elke keer als je de bril opnieuw opzet of de ruimte wisselt)

1. Start de game en ga in het **midden** van de echte ruimte staan.
2. Kijk recht langs de **lange** kant, naar de muur die "noord" wordt.
3. Druk **beide sticks** in en houd ze 2 seconden vast. Of laat iemand anders op **K** drukken. De game onthoudt dit, ook voor de volgende scenes.
4. Druk op **G** om alle grensmuren te tonen. Kijk of ze op de echte muren staan. Druk nog een keer op G om ze weer te verbergen.

Zet de boundary van de bril iets ruimer dan 6 × 8 m. Anders zie je die er ook doorheen.

## Testen zonder bril

Zonder bril loop je met WASD en de muis. Ook dan kan de speler niet buiten de 6 × 8 m.

Lopen gaat zacht op gang en remt zacht af. Loop je tegen een muur of schap, dan glijd je erlangs.
Alleen grote meubels op de vloer botsen. Kleine dingen zoals de kapstok, de plant en de brievenbus niet.
De snelheid stel je in bij `Speler_Desktop` > `Simple Walker` > `Versnelling`. Zet je die op 0, dan loop je weer zoals vroeger.

## Opnieuw bouwen

Het menu **LifeLine > 5x7 > Bouw huis, straat en LifeMart** bouwt alle drie de scenes opnieuw.
Let op: wat je met de hand in deze drie scenes hebt veranderd, wordt dan overschreven.

De code staat in:
- `Assets/Editor/Ruimte5x7Builder.cs`: algemene code en LifeMart
- `Assets/Editor/Ruimte5x7Huis.cs`: het huis
- `Assets/Editor/Ruimte5x7Straat.cs`: de straat

## Nog te doen

- Testen met een bril in de echte ruimte van 6 × 8 m: de kalibratie, de grensmuren en hoe ruim het huis voelt.
- Voor een build moeten de drie scenes in de Build Settings staan. In de Editor werkt de wissel ook zonder.
- Het licht in het portaal is in beide scenes niet helemaal gelijk (de zon van de straat schijnt anders dan het licht in huis). Het flikkeren van de lamp verbergt de wissel; kijk in de bril of je het verschil daarna nog ziet.
- De geluiden van het object `sound` staan in de 5x7-kopie uit, net als in het origineel.
