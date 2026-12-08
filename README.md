# SportMatch

Internetinė platforma mėgėjiškų sporto žaidimų organizavimui: nuo aikštelės pasirinkimo ir žaidimo sukūrimo iki žaidėjų registracijos, žaidimo patvirtinimo ir statistikos.

Sistema automatizuoja organizavimo procesą: tikrina laisvas vietas, valdo žaidimo būsenas, rekomenduoja tinkamus žaidimus ir kaupia statistiką. Ji nėra susieta su viena sporto šaka, nes aikštelės ir žaidimai aprašomi pagal tipą.

## Turinys

- [Funkcijos](#funkcijos)
- [Žaidimo gyvavimo ciklas](#žaidimo-gyvavimo-ciklas)
- [Architektūra](#architektūra)
- [Duomenų modelis](#duomenų-modelis)
- [Paleidimas](#paleidimas)
- [Projekto struktūra](#projekto-struktūra)
- [Komanda](#komanda)

## Funkcijos

**Vartotojo paskyra**
Registracija, prisijungimas, profilio valdymas, dalyvautų žaidimų istorija ir asmeninė statistika.

**Aikštelių katalogas ir paieška**
Kiekviena aikštelė turi adresą, vietovę, tipą, talpą, naudojimo statistiką ir vartotojų įvertinimus. Aikšteles galima filtruoti pagal miestą, rajoną, aikštelės tipą ir žaidėjų skaičių; sistema pateikia tinkamiausias pagal pasirinktus kriterijus.

**Žaidimo sukūrimas**
Vartotojas sukuria žaidimą nurodydamas aikštelę, datą, pradžios laiką ir maksimalų žaidėjų skaičių. Sistema patikrina, ar aikštelė ir laikas yra laisvi.

**Dalyvavimas žaidime**
Vartotojas gali prisijungti prie atviro žaidimo arba iš jo pasitraukti. Maksimalus žaidėjų skaičius negali būti viršytas, o dalyvių sąrašas atnaujinamas automatiškai. Pasitraukus žaidėjui, vieta vėl tampa laisva.

**Užpildymo valdymas**
Žaidimo užpildymas nuolat tikrinamas ir atsispindi jo būsenoje:

| Žaidėjai | Būsena        |
| -------- | ------------- |
| 5 / 10   | `Open`        |
| 8 / 10   | `Almost Full` |
| 10 / 10  | `Full`        |

Užsipildžius žaidimui, nauji žaidėjai prisijungti negali.

**Rekomendacijos**
Žaidimams apskaičiuojamas rekomendacijos balas pagal vietovę, datą ir laiką, laisvų vietų skaičių, žaidimo populiarumą ir ankstesnius vartotojo pasirinkimus.

**Statistika**
Kaupiamas žaidimų skaičius, vidutinis žaidėjų skaičius, populiariausios aikštelės ir žaidimo laikai bei vartotojo dalyvavimo statistika. Ji taip pat naudojama rekomendacijoms.

**Istorija ir įvertinimai**
Po žaidimo vartotojai gali peržiūrėti savo žaidimų istoriją, įvertinti aikštelę, matyti kitų vartotojų įvertinimus ir bendrą aikštelės įvertinimą. Užbaigto žaidimo duomenys atnaujina statistiką.

## Žaidimo gyvavimo ciklas

```mermaid
stateDiagram-v2
    [*] --> Open
    Open --> AlmostFull
    AlmostFull --> Full
    Full --> Confirmed
    Confirmed --> InProgress
    InProgress --> Completed
    Completed --> [*]

    AlmostFull: Almost Full
    InProgress: In Progress
```

Būsena keičiama automatiškai pagal žaidėjų skaičių, žaidimo pradžios laiką ir užbaigimą. Neleistinus perėjimus blokuoja backend.

Pilnas procesas:

1. Aikštelės pasirinkimas
2. Žaidimo sukūrimas
3. Žaidėjų registracija ir vietų tikrinimas
4. Būsenos atnaujinimas ir žaidimo patvirtinimas
5. Žaidimo pradžia ir užbaigimas
6. Statistikos atnaujinimas
7. Aikštelės įvertinimas

## Architektūra

| Sluoksnis       | Technologijos                                       |
| --------------- | --------------------------------------------------- |
| Frontend        | React 18, Vite                                      |
| Backend         | ASP.NET Core (.NET 9), REST API                     |
| Autentifikacija | JWT                                                 |
| Duomenų bazė    | SQLite per Entity Framework Core                    |
| Testai          | xUnit                                               |

Verslo logika yra backend dalyje, o frontend naudojamas duomenims rodyti ir vartotojo veiksmams perduoti. Backend atsakingas už:

- žaidimų kūrimo validaciją ir aikštelių bei laikų tikrinimą;
- žaidėjų registracijos kontrolę ir maksimalaus žaidėjų skaičiaus užtikrinimą;
- žaidimų būsenų valdymą;
- rekomendacijų balo ir statistikos skaičiavimą;
- įvertinimų valdymą.

### Foniniai procesai

Ne visi procesai vykdomi pagal vartotojo užklausą. `BackgroundService` periodiškai:

- tikrina artėjančių žaidimų pradžios laiką ir keičia jų būsenas;
- uždaro registraciją prasidėjus žaidimui;
- pažymi pasibaigusius žaidimus ir paleidžia jų statistikos atnaujinimą.

## Duomenų modelis

| Lentelė       | Paskirtis                              |
| ------------- | -------------------------------------- |
| `Users`       | Vartotojai                             |
| `SportFields` | Sporto aikštelės                       |
| `Games`       | Organizuojami žaidimai                 |
| `GamePlayers` | Vartotojų dalyvavimas žaidimuose       |
| `GameResults` | Užbaigtų žaidimų rezultatai            |
| `Ratings`     | Aikštelių įvertinimai                  |
| `Statistics`  | Apskaičiuota žaidimų ir vartotojų statistika |

## Paleidimas

### Reikalavimai

- [.NET 9 SDK](https://dotnet.microsoft.com/download)
- [Node.js](https://nodejs.org/) ir npm

### Backend

Backend pasirašo JWT žetonus, todėl prieš pirmą paleidimą reikia nustatyti lokalius `user-secrets` (raktas turi būti bent 32 simbolių):

```bash
cd SportMatch.API
dotnet user-secrets set "Jwt:Key" "<bent-32-simbolių-raktas>"
dotnet user-secrets set "Jwt:Issuer" "SportMatch.API"
```

Be šių reikšmių visos užklausos grąžina `500`. Išsamiau: [SportMatch.API/README-jwt-setup.md](SportMatch.API/README-jwt-setup.md).

Paleidimas (`http://localhost:5108`):

```bash
dotnet run --launch-profile http
```

### Frontend

```bash
cd Frontend
npm install
npm run dev
```

Programa pasiekiama adresu http://localhost:5173. Užklausos į `/api/*` per Vite proxy nukreipiamos į backend. Daugiau informacijos: [Frontend/README.md](Frontend/README.md).

### Testai

```bash
dotnet test SportMatch.API.Tests
```

## Projekto struktūra

```text
.
├── SportMatch.API/         ASP.NET Core API (kontroleriai, servisai, repozitorijos, modeliai)
├── SportMatch.API.Tests/   xUnit testai
├── Frontend/               React + Vite klientas
└── PSI-Arcade.sln
```

## Komanda

- Lukas Kriaučiūnas
- Karolis Čiburas
- Armandas Kiaunė
- Džiugas Arcimavičius
- Tautvydas Danilevičius
