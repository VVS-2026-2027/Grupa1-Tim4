# Izvještaj – Projektni zadatak II (Verifikacija i validacija softvera)

- **Ime i prezime studenta:** Imran Čustović
- **Broj indeksa:** 19950
- **Tim / Grupa:** Grupa1-Tim4
- **Analizirana metoda:** `StudentController.SpasiOdgovoreIzFormeAsync()`

---

## 0. Proširenje metode

Proširenje nije potrebno: metoda ima V(G) = 10 (ručno), odnosno 17 (Code Metrics), što je iznad minimuma 7, a sadrži if iskaze, petlju i računanje bodova (+0,1 / −0,03). Analizirana je izdvojena kopija `SpasiOdgovoreIzForme0` bez zavisnosti od kontrolera i baze (upiti → liste, prijavljeni korisnik → `userId`, `DateTime.UtcNow` → `sada`). Povratni tip `IshodSpasavanja` dodan je da test vidi kojim putem je metoda završila.

## 1. McCabe metrika i kontrolni graf

**Početni Git commit hash (baseline):** `03c0e1d`

### 1.1. Poređenje ručnog proračuna i IDE alata

Metrike se odnose na `SpasiOdgovoreIzForme0`.

| Metrika | Ručni proračun | Rezultat IDE alata (Code Metrics) | Napomena / Razlika |
| :--- | :---: | :---: | :--- |
| **Ciklomatska kompleksnost (V(G))** | 10 | 17 | Ručno: P + 1 = 9 + 1 i E − N + 2 = 30 − 22 + 2. Alat dodatno broji svaki operator `&&` i `\|\|`, a u ovoj metodi ih je 7. |
| **Broj linija koda (LOC)** | - | 78/36 | Linije izvornog koda / linije izvršnog koda |
| **Indeks održavanja (MI)** | - | 42 | Zelena zona (20–100), ali daleko od 100 |
| **Dubina nasljeđivanja / Coupling** | - | 1/15 | Dubina se odnosi na klasu |

### 1.2. Kontrolni graf i IDE Code Metrics

- **Rukom nacrtan kontrolni graf (CFG):**
  ![Kontrolni graf](dodatak_izvjestaja/Imran_Čustović/graf.jpg)
- **Screenshot IDE Code Metrics alata:**
  ![Code Metrics](dodatak_izvjestaja/Imran_Čustović/metrike_sve_verzije.png)
  (Visual Studio Code Metrics prikazuje cijelo rješenje u jednoj tabeli, pa ovaj isti screenshot
  sadrži i baseline i tuning i refaktoring verzije odjednom: SpasiOdgovoreIzForme0 (V(G)=17,
  MI=42), SpasiOdgovoreIzForme3 (V(G)=24, MI=42) i SpasiOdgovoreIzForme4 (V(G)=5, MI=61). Zato se
  ista slika referencira i u dijelovima 3.1 i 4.2.)
- **Raspisane putanje u kontrolnom grafu:**

| ID | Putanja |
| :---: | :--- |
| P1 | 1-2-3-22 |
| P2 | 1-2-4-5-22 |
| P3 | 1-2-4-6-7-8-22 |
| P4 | 1-2-4-6-7-9-10-11-10-21-22 |
| P5 | 1-2-4-6-7-9-10-11-12-10-21-22 |
| P6 | 1-2-4-6-7-9-10-11-12-13-10-21-22 |
| P7 | 1-2-4-6-7-9-10-11-12-13-14-15-17-18-20-21-22 |
| P8 | 1-2-4-6-7-9-10-11-12-13-14-16-17-19-20-21-22 |
| P9 (neizvodljiva) | 1-2-4-6-7-9-10-21-22: nula prolaza kroz petlju nije moguće jer čvor 7 već odbacuje praznu listu |
| P10 (neizvodljiva) | ...-14-15-17-19-...: čvorovi 14 i 17 ispituju isti uslov `IsTacan`, pa ne mogu dati različit rezultat |

### 1.3. Diskusija kvaliteta koda

**Kratka analiza:** Kompleksnost 17 prema alatu je iznad preporučenih 10, jer jedna metoda provjerava sesiju i vrijeme, filtrira odgovore, kontroliše redoslijed i računa bodove. Indeks održavanja 42 je u zelenoj zoni, ali 78 linija i tri uzastopna `continue` u petlji otežavaju praćenje toka. Testabilnost originala je slaba jer vraća samo `Task` i zavisi od baze i sistemskog vremena, pa je za testiranje izdvojena kopija.

---

## 2. White-box testiranje

**Git commit hash sa implementiranim testovima:** `3406f43`

### 2.1. Primijenjene tehnike i pokrivenost (Code Coverage)

| Tehnika testiranja | Primjenjiva? (Da/Ne) | Obrazloženje | Naziv unit test metoda u kodu |
| :--- | :---: | :--- | :--- |
| **Statement coverage** | Da | / | Svi testovi zajedno; `Statement_Path_TacanOdgovor_UpisujePozitivneBodove`, `Statement_Path_NetacanOdgovor_UpisujeNegativneBodove` za upis |
| **Branch (Decision) coverage** | Da | / | `Branch_MCDC_NemaSesije_NemaPodataka`, `Branch_TacnoNaIstekuVremena_VrijemeIsteklo`, `Branch_SekundaPrijeIsteka_Spaseno`, `Branch_SviOdgovoriPrazni_NemaValidnihOdgovora`, `Branch_MCDC_PitanjeNijeUSesiji_NistaSpaseno`, `Branch_PreskakanjeRedoslijeda_NistaSpaseno`, `Branch_NepostojeciOdgovor_NistaSpaseno` |
| **Condition coverage** | Da | Uslov `prvoOtvorenoPitanje == null` u čvoru 12 ne može biti tačan: ako je stavka iz čvora 11 otvorena, otvoreno pitanje postoji. | `Condition_PogresanIdSesije_NemaPodataka`, `Condition_TudjaSesija_NemaPodataka`, `Condition_ZavrsenaSesija_NemaPodataka`, `Condition_OdgovorDrugogPitanja_NistaSpaseno` |
| **MCDC coverage** | Da, djelimično | Primijenjen na čvorove 2 i 11. U čvoru 12 nije moguć zbog istog neizvodljivog uslova. | `Branch_MCDC_NemaSesije_NemaPodataka`, `MCDC_OdgovoriNull_NemaPodataka`, `MCDC_PraznaListaOdgovora_NemaPodataka`, `Branch_MCDC_PitanjeNijeUSesiji_NistaSpaseno`, `MCDC_PitanjeVecOdgovoreno_NeMijenjaOdgovor`, `MCDC_PitanjePreskoceno_NistaSpaseno` |
| **Loop coverage** | Da, djelimično | Nula prolaza nije izvodljivo (putanja P9). Pokriveni su 1, 2 i 500 prolaza i izlaz preko `break`. | `Loop_DvaProlaza_SpasavaDrugoPitanje`, `Loop_BreakPoslijeUpisa_SpasavaSamoJedanOdgovor`, `Loop_PetStotinaProlaza_SpasavaZadnjePitanje`; jedan prolaz: `Statement_Path_TacanOdgovor_UpisujePozitivneBodove` |
| **Data flow coverage** | Da | / | `DataFlow_DvaOdgovoraNaIstoPitanje_VaziZadnji`, `DataFlow_StavkeNisuSortirane_PrvoPitanjePoRednomBroju`, `DataFlow_StavkeDrugeSesije_OstajuNetaknute` |
| **Path coverage** | Da, djelimično | Pokriven je bazni skup nezavisnih putanja (V(G) = 10; 8 izvodljivih, P9 i P10 neizvodljive). Potpuni path coverage nije izvodljiv jer broj putanja raste s brojem prolaza kroz petlju. | P1–P8, vidi 2.2 |

### 2.2. Dizajnirani testni slučajevi (Pregled)

| ID testa | Naziv unit test metode u kodu | Ulazni parametri | Očekivani izlaz / ponašanje | Putanja |
| :--- | :--- | :--- | :--- | :--- |
| TC-01 | `Condition_PogresanIdSesije_NemaPodataka` | `KvizSesijaId = 99` | `NemaPodataka`, ništa upisano | P1 |
| TC-02 | `Condition_TudjaSesija_NemaPodataka` | sesija drugog studenta | `NemaPodataka`, ništa upisano | P1 |
| TC-03 | `Condition_ZavrsenaSesija_NemaPodataka` | status `ZAVRSEN` | `NemaPodataka`, ništa upisano | P1 |
| TC-04 | `Branch_MCDC_NemaSesije_NemaPodataka` | prazna lista sesija | `NemaPodataka` | P1 |
| TC-05 | `MCDC_OdgovoriNull_NemaPodataka` | `Odgovori = null` | `NemaPodataka` | P1 |
| TC-06 | `MCDC_PraznaListaOdgovora_NemaPodataka` | prazna lista odgovora | `NemaPodataka` | P1 |
| TC-07 | `Branch_TacnoNaIstekuVremena_VrijemeIsteklo` | `sada` = početak + 3 min | `VrijemeIsteklo`, ništa upisano | P2 |
| TC-08 | `Branch_SekundaPrijeIsteka_Spaseno` | `sada` = početak + 2:59 | `Spaseno` | P7 |
| TC-09 | `Branch_SviOdgovoriPrazni_NemaValidnihOdgovora` | svi `OdgovorId = null` | `NemaValidnihOdgovora` | P3 |
| TC-10 | `Branch_MCDC_PitanjeNijeUSesiji_NistaSpaseno` | pitanje 99 | `NistaSpaseno` | P4 |
| TC-11 | `MCDC_PitanjeVecOdgovoreno_NeMijenjaOdgovor` | pitanje 1 već ima odgovor 12 | `NistaSpaseno`, ostaje 12 | P4 |
| TC-12 | `MCDC_PitanjePreskoceno_NistaSpaseno` | pitanje 1 ima `Tacno = -1` | `NistaSpaseno` | P4 |
| TC-13 | `Branch_PreskakanjeRedoslijeda_NistaSpaseno` | odgovor samo na pitanje 2 | `NistaSpaseno` | P5 |
| TC-14 | `Branch_NepostojeciOdgovor_NistaSpaseno` | `OdgovorId = 999` | `NistaSpaseno` | P6 |
| TC-15 | `Condition_OdgovorDrugogPitanja_NistaSpaseno` | pitanje 1, odgovor 21 | `NistaSpaseno` | P6 |
| TC-16 | `Statement_Path_TacanOdgovor_UpisujePozitivneBodove` | tačan odgovor 11 | `Spaseno`, Tacno 1, bodovi 0,1 | P7 |
| TC-17 | `Statement_Path_NetacanOdgovor_UpisujeNegativneBodove` | netačan odgovor 12 | `Spaseno`, Tacno 0, bodovi -0,03 | P8 |
| TC-18 | `Loop_DvaProlaza_SpasavaDrugoPitanje` | pitanje 1 zaključano, 2 otvoreno | `Spaseno`, upisano pitanje 2 | P4 pa P7 |
| TC-19 | `Loop_BreakPoslijeUpisa_SpasavaSamoJedanOdgovor` | odgovori na pitanja 1 i 2 | upisano samo pitanje 1 | P7 |
| TC-20 | `Loop_PetStotinaProlaza_SpasavaZadnjePitanje` | 500 pitanja, otvoreno zadnje | `Spaseno`, upisano pitanje 500 | P4 x 499, pa P7 |
| TC-21 | `DataFlow_DvaOdgovoraNaIstoPitanje_VaziZadnji` | odgovori 11 pa 12 na isto pitanje | upisan 12 | P8 |
| TC-22 | `DataFlow_StavkeNisuSortirane_PrvoPitanjePoRednomBroju` | stavke u obrnutom redoslijedu | upisano pitanje 1 | P7 |
| TC-23 | `DataFlow_StavkeDrugeSesije_OstajuNetaknute` | u listi je i stavka sesije 2 | upisana samo stavka sesije 1 | P7 |

### 2.3. Dokaz izvršavanja i pokrivenosti

**Screenshot Test Runner-a i Code Coverage alata:**
![Testovi](dodatak_izvjestaja/Imran_Čustović/testovi.png)
![Pokrivenost](dodatak_izvjestaja/Imran_Čustović/pokrivenost.png)

Pokrivenost metode `SpasiOdgovoreIzForme0`: linije 100 %, grane 97 % (33/34). Nepokrivena grana je neizvodljivi uslov `prvoOtvorenoPitanje == null` iz čvora 12.

---

## 3. Code Tuning (Optimizacija performansi)

### 3.1. Pregled primijenjenih tehnika i rezultata mjerenja

**Alat korišten za mjerenje:** BenchmarkDotNet 0.15.8 (`[MemoryDiagnoser]`, .NET 8.0, Release). Mjereno je sa 5 (stvarna veličina kviza), 100 i 1000 pitanja. Scenarij je najgori slučaj: polovina pitanja je zaključana, a odgovor na prvo otvoreno je zadnji u formi.

| Faza / Tehnika tuninga | Git Commit Hash | Opis izmjene (1 rečenica) | Vrijeme (5; 100; 1000) | Memorija (5; 100; 1000) | McCabe (V(G)) | MI |
| :--- | :---: | :--- | :---: | :---: | :---: | :---: |
| **0. Baseline** | `03c0e1d` | Početno stanje `SpasiOdgovoreIzForme0` | 2,15 µs; 111,06 µs; 8223,61 µs | 2.592 B; 32.240 B; 302.392 B (295,3 KB) | 17 | 42 |
| **1. Izbacivanje nepromjenljivog izraza iz petlje** | `11f2a85` | Prvo otvoreno pitanje se traži jednom prije petlje, a ne u svakom prolazu. | 1,93 µs; 114,23 µs; 4875,24 µs | 2.512 B; 30.280 B; 282.432 B (275,8 KB) | 17 | 41 |
| **2. Jeftin test prije skupog** | `03e3d4b` | Poređenje dva broja ide prije pretrage liste, pa se lista pretražuje najviše jednom. | 1,63 µs; 19,90 µs; 221,30 µs | 2.096 B; 19.984 B; 178.536 B (174,4 KB) | 17 | 41 |
| **3. Jedan prolaz umjesto LINQ-a i sortiranja** | `d829f4b` | `OrderBy` je zamijenjen traženjem minimuma, a `Where/GroupBy/Last` prolazom unazad, bez pomoćnih lista. | 0,17 µs; 0,54 µs; 6,08 µs | 136 B; 136 B; 136 B | 24 | 42 |

![Benchmark](dodatak_izvjestaja/Imran_Čustović/benchmark.png)
![Code Metrics nakon tuninga](dodatak_izvjestaja/Imran_Čustović/metrike_sve_verzije.png)
(ista slika kao u 1.2 – vidi napomenu tamo o redu SpasiOdgovoreIzForme3)

### 3.2. Diskusija (Performanse vs. Kvalitet koda)

**Git commit hash sa implementiranim promjenama:** `d829f4b`

**Kratka analiza:** Tehnika 1 smanjuje vrijeme za oko 41 % pri 1000 pitanja (8223,61 → 4875,24 µs), ali metoda ostaje kvadratna jer se stavka (`sesijaPitanje`) i dalje traži u svakom prolazu — hoisting uklanja samo jednu od dvije ugniježđene O(n) pretrage. Tehnika 2 uklanja i tu preostalu pretragu, pa je metoda oko 37 puta brža od baseline verzije pri 1000 pitanja (8223,61 → 221,30 µs), a tehnika 3 uklanja sortiranje i pomoćne liste i smanjuje memoriju sa 302.392 B (295,3 KB) na 136 B. Cijena je McCabe koji raste sa 17 na 24 jer su LINQ pozivi zamijenjeni petljama i uslovima, dok MI ostaje oko 42. Zanimljivo, pri 100 pitanja tehnika 1 nije brža od baseline-a (111,06 naspram 114,23 µs) — razlika je unutar šuma mjerenja jer je uštedjena pretraga mala u odnosu na fiksni LINQ/alokacijski trošak; stvarna korist se vidi tek pri 1000 pitanja. Za stvarni kviz od 5 pitanja ušteda je reda mikrosekunde (2,15 → 0,17 µs), pa je korisnik ne bi primijetio.

---

## 4. Refaktoring

**Finalni Git commit hash (nakon refaktoringa):** `dcd670a`

### 4.1. Pregled refaktoring koraka po checklisti

| Redni br. | Naziv refaktoring tehnike | Stavka iz checkliste (Predavanje 8-1) | Kratki opis promjene u kodu |
| :---: | :--- | :--- | :--- |
| 1 | Replace a magic number with a named constant | Data Level Refactorings | Vrijednosti 1 i 0 su `OznakaTacnog` i `OznakaNetacnog` |
| 2 | Extract a routine | Routine Level Refactorings | Izdvojene `NadjiAktivnuSesiju`, `NadjiPrvoOtvorenoPitanje`, `NadjiOdabraniOdgovor`, `ZadnjiOdgovorIzForme`, `UpisiOdgovor` |
| 3 | Move a complex boolean expression into a well-named boolean function | Statement Level Refactorings | `NemaOdgovora` i `JeVrijemeIsteklo` |
| 4 | Use break or return instead of a loop control variable | Statement Level Refactorings | Zastavica `imaValidan` zamijenjena s `return true` u `ImaValidanOdgovor` |
| 5 | Decompose a boolean expression | Statement Level Refactorings | Uslovi petlje podijeljeni u `JeOtvorenaStavkaSesije` i `JeRanija` |
| 6 | Consolidate fragments that are duplicated within different parts of a conditional | Statement Level Refactorings | Dva ista uslova `IsTacan ? :` spojena u jedan `if` |

### 4.2. Poređenje metrika (Poslije tuninga vs. Poslije refaktoringa)

| Metrika (Code Metrics) | Poslije Code Tuninga (`SpasiOdgovoreIzForme3`) | Poslije Refaktoringa (`SpasiOdgovoreIzForme4`) | Promjena (Δ) |
| :--- | :---: | :---: | :---: |
| **Ciklomatska kompleksnost (V(G))** | 24 | 5 | −19 |
| **Broj linija koda (LOC, izvorni)** | 89 | 31 | −58 |
| **Indeks održavanja (MI)** | 42 | 61 | +19 |

**Screenshot finalnog stanja Code Metrics alata:** ![Code Metrics](dodatak_izvjestaja/Imran_Čustović/metrike_sve_verzije.png)
(ista slika kao u 1.2 – vidi napomenu tamo o redu SpasiOdgovoreIzForme4)

### 4.3. Zaključak o refaktoringu

**Kratka analiza:** Refaktoring je glavnu metodu sveo s V(G) 24 na 5 i podigao MI s 42 na 61, jer svaki korak sada ima svoju metodu s jednom odgovornošću (najveća, `NadjiOdabraniOdgovor`, ima V(G) = 6). Zbir kompleksnosti glavne i pomoćnih metoda je 36, dakle veći nego prije, ali se svaki dio može razumjeti i testirati zasebno. Ponašanje je ostalo isto (testovi ekvivalencije na 2000 ulaza po verziji), a vrijeme je gotovo identično verziji 3 (6,08 prema 6,02 µs pri 1000 pitanja) — refaktoring mijenja strukturu koda, ne algoritam, pa performanse ostaju iste.
