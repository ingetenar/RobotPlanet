# Robot Planet

## Projekti eesmärk

Robot Planet on humoorikas WPF-rakendus, mis demonstreerib pärilust, liideseid, polümorfismi, kapseldamist, valideerimist ja objektide kollektsiooni kasutamist.

Kasutaja saab roboteid lisada, valida ja eemaldada ning käivitada robotite tavalisi ja humoorikaid tegevusi.

## Lahenduse struktuur

Lahendus koosneb kahest projektist:

- `RobotPlanet.Core` – klassid, liidesed, valideerimine ja robotite tegevused.
- `RobotPlanet.WPF` – kasutajaliides, robotite nimekiri, tegevusnupud ja logi.
- `Database` – LocalDB andmebaasi loomise skript (Vol.4).

WPF-projekt kasutab Core-projekti. Core-projekt ei sõltu WPF-projektist.

## Käivitamine

1. Klooni repositoorium arvutisse.
2. Ava `RobotPlanet.slnx` Visual Studios.
3. Määra `RobotPlanet.WPF` käivitusprojektiks.
4. Koosta lahendus klahvikombinatsiooniga `Ctrl + Shift + B`.
5. Käivita rakendus klahviga `F5`.

## Klassihierarhia

```text
Robot
├── CleanerBot
├── ExplorerBot
└── RepairBot
```

`Robot` on abstraktne baasklass, mis sisaldab kõikide robotite ühiseid omadusi ja meetodeid.

Roboti omadused on:

- `Name` – roboti nimi ja identiteet;
- `Energy` – roboti hetkeenergia.

Kõik alamklassid kirjutavad `override` abil üle järgmised meetodid:

- `PerformAction()`;
- `CrazyAction()`.

## Liidesed

Projektis kasutatakse kolme liidest:

- `IChargeable` – robotit saab laadida;
- `IScan` – robot oskab ümbrust skaneerida;
- `IRepair` – robot oskab seadmeid parandada.

Liideste jaotus klasside vahel:

```text
CleanerBot  → IChargeable
ExplorerBot → IChargeable, IScan
RepairBot   → IChargeable, IRepair
```

`ExplorerBot` ja `RepairBot` rakendavad korraga kahte liidest.

Robotite võimeid kontrollitakse operaatoriga `is`.

## Robotite tegevused

### CleanerBot

`CleanerBot` on koristusrobot.

- `PerformAction()` koristab labori põrandat ja kasutab 10 energiapunkti.
- `CrazyAction()` käivitab koristustornaado ja kasutab 20 energiapunkti.
- Robotit saab laadida liidese `IChargeable` kaudu.

### ExplorerBot

`ExplorerBot` on uurimisrobot.

- `PerformAction()` uurib tundmatut kraatrit ja kasutab 15 energiapunkti.
- `CrazyAction()` skaneerib tundmatut eluvormi, mis osutub rösteriks, ja kasutab 25 energiapunkti.
- `Scan()` skaneerib ümbrust ja kasutab 5 energiapunkti.
- Robotit saab laadida liidese `IChargeable` kaudu.
- Robot oskab skaneerida liidese `IScan` kaudu.

### RepairBot

`RepairBot` on remondirobot.

- `PerformAction()` parandab laboriantenni ja kasutab 12 energiapunkti.
- `CrazyAction()` parandab töökorras kohvimasina, mis hakkab valmistama suppi, ja kasutab 18 energiapunkti.
- `Repair()` parandab laadimisjaama ja kasutab 8 energiapunkti.
- Robotit saab laadida liidese `IChargeable` kaudu.
- Robot oskab parandada liidese `IRepair` kaudu.

## Olek ja valideerimine

Igal robotil on nimi ja energia.

Rakenduses kehtivad järgmised reeglid:

- roboti nimi määratakse konstruktoris;
- roboti nimi ei tohi olla tühi;
- roboti nimi ei tohi koosneda ainult tühikutest;
- pärast objekti loomist ei saa nime muuta;
- energia peab olema vahemikus 0 kuni 100;
- energiat ei saa väljastpoolt otse muuta;
- tegevus käivitub ainult piisava energia korral;
- kui energiat ei ole piisavalt, jääb roboti olek muutumatuks;
- laadimise kogus peab olema suurem kui null;
- energiat ei saa laadida üle 100.

Energia ohutuks vähendamiseks kasutatakse baasklassi kaitstud meetodit `TryUseEnergy()`.

Meetod kontrollib kõigepealt, kas robotil on piisavalt energiat. Energia väheneb ainult siis, kui tegevuse käivitamine on võimalik.

## Kollektsioon ja polümorfism

Roboteid hoitakse ühises kollektsioonis:

```csharp
ObservableCollection<Robot>
```

Kuigi kollektsioon kasutab baastüüpi `Robot`, võib see sisaldada erinevaid alamklasse:

- `CleanerBot`;
- `ExplorerBot`;
- `RepairBot`.

Meetodeid kutsutakse välja baastüübi kaudu:

```csharp
selectedRobot.PerformAction();
selectedRobot.CrazyAction();
```

Tegelikult käivitub valitud roboti alamklassis `override` abil kirjutatud meetod.

WPF ei pea tegevuse käivitamiseks kontrollima, kas valitud objekt on `CleanerBot`, `ExplorerBot` või `RepairBot`. See on polümorfismi kasutamise näide.

## Liideste kontrollimine

Robotite lisavõimeid kontrollitakse operaatoriga `is`.

Näiteks skaneerimise kontroll:

```csharp
if (selectedRobot is IScan scannable)
{
    string message = scannable.Scan();
}
```

Kui robot ei rakenda vajalikku liidest, kuvatakse kasutajale arusaadav teade ja rakendus jätkab töötamist.

Sarnaselt kontrollitakse:

- `IChargeable` – laadimine;
- `IScan` – skaneerimine;
- `IRepair` – parandamine.

## WPF-kasutajaliides

Rakenduse kasutajaliides võimaldab:

- sisestada roboti nime;
- valida roboti tüübi;
- määrata roboti algenergia;
- lisada uue roboti;
- kuvada kõik robotid;
- valida roboti;
- kuvada valitud roboti andmed;
- eemaldada valitud roboti;
- käivitada tavalise tegevuse;
- käivitada `CrazyAction()` tegevuse;
- laadida robotit;
- skaneerida ümbrust;
- parandada seadet;
- vaadata roboti energiataset;
- vaadata tegevuste ja vigade logi.

Core-projekti meetodid tagastavad kasutajale arusaadavad sõnumid. WPF-projekt lisab saadud sõnumid tegevuste logisse.

## Iseseisvalt õpitud WPF-element

Projektis kasutatakse iseseisvalt õpitud WPF-elementi `ProgressBar`.

`ProgressBar` näitab valitud roboti energiataset visuaalselt vahemikus 0 kuni 100.

See element valiti, sest kasutaja näeb kiiresti, kui palju energiat robotil alles on ja kas robotil võib olla piisavalt energiat järgmise tegevuse käivitamiseks.

Pärast tegevuse käivitamist, laadimist või teise roboti valimist uuendatakse nii `ProgressBar` elementi kui ka energia tekstilist väärtust.

## Kontrollitud kasutusjuhud

### 1. Kehtiva roboti lisamine

Sisestati roboti nimi, valiti roboti tüüp ja määrati energia vahemikus 0 kuni 100.

Tulemus: robot lisati nimekirja, valiti automaatselt ja roboti andmed kuvati kasutajaliideses.

### 2. Tühja nimega roboti lisamine

Nimeväli jäeti tühjaks ja vajutati nuppu `Lisa robot`.

Tulemus: robotit ei loodud ning logis kuvati veateade.

### 3. Vigase energiaga roboti lisamine

Energiaks sisestati väärtus, mis oli väiksem kui 0 või suurem kui 100.

Tulemus: robotit ei loodud ja olemasolevate objektide olek ei muutunud.

### 4. CleanerBot tavaline tegevus

Valiti `CleanerBot` ja vajutati nuppu `Tavaline tegevus`.

Tulemus: robot koristas labori põrandat, logisse lisati tegevuse sõnum ja energia vähenes 10 punkti võrra.

### 5. CrazyAction käivitamine

Valitud robotil käivitati `CrazyAction()`.

Tulemus: käivitati konkreetse robotitüübi humoorikas tegevus, logisse lisati sõnum ja roboti energia vähenes.

### 6. CleanerBot skaneerimise katse

Valiti `CleanerBot` ja vajutati nuppu `Skaneeri`.

Tulemus: rakendus ei sulgunud ning logis kuvati teade, et valitud robot ei oska skaneerida.

### 7. ExplorerBot skaneerimine

Valiti `ExplorerBot` ja vajutati nuppu `Skaneeri`.

Tulemus: skaneerimine käivitati, logisse lisati tegevuse sõnum ja energia vähenes 5 punkti võrra.

### 8. RepairBot parandamine

Valiti `RepairBot` ja vajutati nuppu `Paranda`.

Tulemus: parandamine käivitati, logisse lisati tegevuse sõnum ja energia vähenes 8 punkti võrra.

### 9. Tegevus ebapiisava energiaga

Roboti energia vähendati tasemeni, millest ei piisanud järgmise tegevuse käivitamiseks.

Tulemus: tegevust ei käivitatud, logis kuvati arusaadav teade ja roboti energia jäi muutumatuks.

### 10. Laadimine üle maksimumi

Robotil, mille energia oli väärtuse 100 lähedal, vajutati nuppu `Laadi +10`.

Tulemus: laadimist ei tehtud, energia jäi muutumatuks ja logis kuvati teade.

### 11. Roboti eemaldamine

Valiti nimekirjast robot ja vajutati nuppu `Eemalda valitud robot`.

Tulemus: robot eemaldati kollektsioonist ning valitud roboti andmed tühjendati.

## GitHubi koostöö

Uue `GuardBot` alamklassi lisamiseks loodi GitHub Issue:

- Issue: https://github.com/ingetenar/RobotPlanet/issues/1
- Kaasüliõpilane: Oleksandr Bosiuk
- Pull request: https://github.com/ingetenar/RobotPlanet/pull/2

Kaasüliõpilase ülesanne on lisada `GuardBot` eraldi harus:

```text
feature/add-guard-bot
```

`GuardBot` peab pärima klassist `Robot`, rakendama liideseid ning kirjutama üle meetodid `PerformAction()` ja `CrazyAction()`.

Kaasüliõpilane peab tegema väikesed ja arusaadavad commit'id ning avama pull request'i põhiharusse `main`.

Pärast pull request'i avamist kontrollitakse:

- päriluse õiget kasutamist;
- liideste rakendamist;
- oleku valideerimist;
- `PerformAction()` meetodit;
- `CrazyAction()` meetodit;
- energia muutmist;
- lahenduse kompileerimist;
- rakenduse käivitamist.

Kaasüliõpilase nimi ja pull request'i link lisatakse pärast koostööülesande lõpetamist.

## Vol.4 – maailma salvestamine (JSON, XML, LocalDB)

Vol.4 jätkab sama maailma, MVVM-i ja `Repository<T>` lahendust. Maailma olekut saab salvestada JSON- ja XML-faili ning LocalDB andmebaasi ja hiljem täpselt samal kujul taastada.

### Mida salvestatakse

Igal robotil on nüüd püsiv `Id` (`Guid`) ja rühm (`RobotGroup`). Salvestatakse:

- roboti ID, tüüp (`CleanerBot`, `MedicBot` jne), nimi;
- muutuv olek – energia;
- rühmakuuluvus (`GroupId`) ning kõik maailma rühmad.

Aknaid, käske ega sündmuste tellimusi ei salvestata. Selleks on eraldi DTO-d kaustas `RobotPlanet/Storage`:

```text
WorldDto  → Version, SavedAtUtc, Groups, Robots
GroupDto  → Id, Name
RobotDto  → Id, Type, Name, Energy, GroupId
```

### Uued klassid

| Klass | Ülesanne |
|---|---|
| `RobotGroup` | Rühm (meeskond), kuhu robot kuulub. |
| `RobotFactory` | Loob tüübi nime järgi õige robotiklassi. |
| `RobotWorld` | Hoiab kõiki `Repository<T>` hoidlaid ja rühmi; laadimisel vahetatakse terve maailm korraga. |
| `IWorldStorage` | Ühine leping: `SaveAsync(WorldDto, path, token)` ja `LoadAsync(path, token)`. |
| `JsonWorldStorage` | JSON-teostus (`System.Text.Json`). |
| `XmlWorldStorage` | XML-teostus (`XmlSerializer`). |
| `SqlWorldStorage` | LocalDB/ADO.NET teostus (`Microsoft.Data.SqlClient`). |
| `WorldMapper` | Teisendab `RobotWorld` ↔ `WorldDto` ja kontrollib andmed enne taastamist. |
| `IFileDialogService` | WPF-teenus failitee valimiseks ja veateate näitamiseks. |

### Laadimine ja taastamine

1. Valitud `IWorldStorage` loeb `WorldDto`.
2. `WorldMapper.FromDto` kontrollib andmed: versioon, unikaalsed ID-d, tuntud tüübid, nimed, energia 0–100, olemasolevad rühmad.
3. DTO-de põhjal luuakse **uus** `RobotWorld`: õiged robotitüübid, nende `Repository<T>` hoidlad ja reaktsioonide seosed (`Repository<T>.Restore` tellib sündmused uuesti).
4. Alles pärast edukat lugemist ja kontrolli asendab ViewModel senise maailma ning värskendab UI kogumid.

Vigase või sobimatu faili korral kuvatakse arusaadav teade (`MessageBox` + logi) ja senine maailm jääb muutmata. Salvestamisel kirjutatakse esmalt ajutisse faili, nii et katkenud salvestamine ei riku olemasolevat faili.

### DI ja salvestusteostuse valik

`App.xaml.cs` registreerib `Microsoft.Extensions.DependencyInjection` abil kõik kolm teostust. Vaikimisi teostus valitakse käivitamisel failist `RobotPlanet.WPF/appsettings.json`:

```json
"Storage": { "Default": "JSON" }
```

Võimalikud väärtused: `JSON`, `XML`, `LocalDB`. `MainViewModel` saab `IWorldStorage` sõltuvuse konstruktorist; aknas on näha rida „DI kaudu valitud vaikimisi teostus: …”. Salvestusviisi saab demo jaoks muuta ka aknas oleva valikuga.

### LocalDB andmebaas

Tabelid:

```text
WorldInfo   (Id = 1, Version, SavedAtUtc)
RobotGroups (Id PK, Name UNIQUE)
Robots      (Id PK, RobotType, Name, Energy CHECK 0..100,
             GroupId FK → RobotGroups.Id)
```

Kõik SQL-käsud kasutavad parameetreid. Salvestamine (vanade ridade kustutamine ja uute lisamine) toimub ühe tehinguna: vea korral tehakse `Rollback`.

#### Käivitusjuhend

1. **Eeldus:** SQL Server Express LocalDB. See paigaldub koos Visual Studio töökoormusega „.NET desktop development” / „Data storage and processing”. Kontroll käsureal:
   ```text
   sqllocaldb info
   sqllocaldb start MSSQLLocalDB
   ```
2. **Ühendus:** `RobotPlanet.WPF/appsettings.json`
   ```json
   "ConnectionStrings": {
     "RobotPlanetDb": "Server=(localdb)\\MSSQLLocalDB;Database=RobotPlanetDb;Trusted_Connection=True;TrustServerCertificate=True"
   }
   ```
3. **Andmebaas ja tabelid:** rakendus loob need ise esimesel LocalDB salvestamisel. Käsitsi loomiseks on skript `Database/CreateDatabase.sql`:
   ```text
   sqlcmd -S "(localdb)\MSSQLLocalDB" -i Database\CreateDatabase.sql
   ```
4. Käivita rakendus, vali „LocalDB” ja vajuta „Salvesta maailm”.

### Demonstratsiooni käik

1. Lisa robot, muuda tema olekut (tegevus/laadimine) ja vii ta teise rühma.
2. Salvesta JSON-faili ja XML-faili (failid vaikimisi kaustas `Dokumendid\RobotPlanet`).
3. Sulge rakendus, käivita uuesti ja laadi kumbki fail: ID-d, tüübid, energia ja rühmad taastuvad.
4. Käivita taastatud maailmas `CrazyAction`: sama tüübi robotid reageerivad ja logi ning UI uuenevad.
5. Proovi laadida vigast faili (nt JSON-fail XML-valikuga või suvaline tekstifail): kuvatakse veateade ja senine maailm jääb alles.
6. Vali „LocalDB”, salvesta, taaskäivita ja laadi – sama seis taastub.
7. Muuda `appsettings.json` failis `Storage:Default` väärtust ja näita, et käivitamisel valitakse teine teostus.

Vol.4 lahenduse koostamisel kasutati abivahendina Claude'i (Anthropic); kood vaadati üle ja kontrolliti käsitsi.

## AI kasutamine

Projekti tegemisel kasutati Microsoft Copilotit.

AI-d kasutati:

- ülesande nõuete analüüsimiseks;
- projekti struktuuri planeerimiseks;
- klasside ja liideste kavandamiseks;
- koodinäidete koostamiseks;
- WPF-kasutajaliidese kavandamiseks;
- valideerimisreeglite kontrollimiseks;
- koodi selgitamiseks;
- GitHubi töövoo planeerimiseks;
- README koostamiseks.

Kõik koodiosad vaadati üle ja sisestati projekti kontrollitult.

Lahendus kompileeriti Visual Studios ning rakenduse funktsioone kontrolliti käsitsi.

Kontrolliti:

- robotite lisamist;
- robotite valimist;
- robotite eemaldamist;
- tavalisi tegevusi;
- `CrazyAction()` tegevusi;
- laadimist;
- skaneerimist;
- parandamist;
- energia muutumist;
- vigast sisendit;
- tegevuste logi;
- `ProgressBar` uuendamist.

Projekti autor kontrollis loodud koodi, parandas tekkinud vead ning vastutab lõpliku lahenduse korrektsuse eest.
`
