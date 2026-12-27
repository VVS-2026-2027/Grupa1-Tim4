# Izvještaj – Projektni zadatak II (Verifikacija i validacija softvera)

- **Ime i prezime studenta:** Dino Tahirović
- **Broj indeksa:** 19942
- **Tim / Grupa:** Grupa1-Tim4
- **Analizirana metoda:** `StudentController.FinishSimulationAndBuildResultAsync()`

---

## 0. Proširenje metode

Proširenje nije potrebno: metoda ima V(G) = 10 (ručno), odnosno 14 (Code Metrics), što je iznad minimuma 7, a sadrži if iskaze, `foreach` petlju i računanje poena, maksimalnih poena i procenta. Analizirana je izdvojena kopija `FinishSimulation0` iz `StudentController.FinishSimulationAndBuildResultAsync`, bez zavisnosti od kontrolera i baze (upiti → liste, prijavljeni korisnik → `userId`, `DateTime.UtcNow` → parametar `sada`, `SaveChangesAsync` → izmjene ostaju na objektima u listama).

## 1. McCabe metrika i kontrolni graf

**Početni Git commit hash (baseline):** `05bbb46`

### 1.1. Poređenje ručnog proračuna i IDE alata

Metrike se odnose na `FinishSimulation0`.

| Metrika | Ručni proračun | Rezultat IDE alata (Code Metrics) | Napomena / Razlika |
| :--- | :---: | :---: | :--- |
| **Ciklomatska kompleksnost (V(G))** | 10 | 14 | Ručno: E − N + 2 = 35 − 27 + 2 = 10, P + 1 = 9 + 1 = 10, broj regija = 10. Graf sadrži odluke na nivou naredbi (`if`, `foreach`, `?:`, `??`, `??=`). Alat ne broji `??=` (čvor 9), a dodatno broji `?.` (3×) i `&&` unutar lambda izraza (2×): 10 − 1 + 5 = 14. |
| **Broj linija koda (LOC)** | - | 111 / 46 | Linije izvornog koda / linije izvršnog koda |
| **Indeks održavanja (MI)** | - | 38 | Zelena zona (20–100), ali nizak za jednu metodu |
| **Dubina nasljeđivanja / Coupling** | - | 1 / 18 | Dubina se odnosi na klasu, coupling na metodu |

### 1.2. Kontrolni graf i IDE Code Metrics

- **Rukom nacrtan kontrolni graf (CFG):**
  ![Kontrolni graf](dodatak_izvjestaju/Dino_Tahirović/graf.jpg)
- **Screenshot IDE Code Metrics alata:**
  ![Code Metrics](dodatak_izvjestaju/Dino_Tahirović/metrike.png)

  *Napomena:* Visual Studio za Mac nema Code Metrics, a paket `Microsoft.CodeAnalysis.Metrics` na macOS-u ne radi (pokreće Windows program `Metrics.exe`). Metrike su zato izračunate klasom `Microsoft.CodeAnalysis.CodeMetrics.CodeAnalysisMetricData` iz Roslyn analizatora u .NET SDK-u, istim mehanizmom koji koristi Visual Studio (*Analyze → Calculate Code Metrics*), nad istim izvornim fajlovima.
- **Raspisane putanje u kontrolnom grafu:**

| ID | Putanja |
| :---: | :--- |
| P1 | 1-2-4-5-7-8-9-11-13-14-16-17-8-18-20-21-22-24-25-26-27 |
| P2 | 1-2-3-27 |
| P3 | 1-2-4-5-6-27 |
| P4 | 1-2-4-5-7-8-9-10-11-13-14-15-17-8-18-20-21-22-24-25-26-27 |
| P5 | 1-2-4-5-7-8-9-11-12-14-16-17-8-18-20-21-22-24-25-26-27 |
| P6 | 1-2-4-5-7-8-9-11-13-14-15-17-8-18-20-21-22-24-25-26-27 |
| P7 | 1-2-4-5-7-8-9-11-13-14-16-17-8-18-20-21-22-23-25-26-27 |
| P8 | 1-2-4-5-7-8-9-11-13-14-16-17-8-18-20-21-26-27 |
| P9 (neizvodljiva) | 1-2-4-5-7-8-9-11-13-14-16-17-8-18-19-21-22-24-25-26-27: `maksimalniPoeni == 0` nije moguće jer se do čvora 18 dolazi samo sa ≥ 1 stavkom, pa je maksimum ≥ 0,1 |
| P10 (neizvodljiva) | 1-2-4-5-7-8-18-20-21-22-24-25-26-27: nula prolaza kroz petlju nije moguće jer čvor 5 već vraća `null` za praznu listu |

### 1.3. Diskusija kvaliteta koda

**Kratka analiza:** Kompleksnost 14 prema alatu (10 ručno) je iznad preporučenih 10, jer jedna metoda pronalazi sesiju, pravi pregled odgovora, računa statistiku, poene i procenat i ažurira status sesije i statistiku studenta. Indeks održavanja 38 je u zelenoj zoni (20–100), ali nizak za jednu metodu, a najviše ga spuštaju dužina (111 linija) i veliki broj operatora i operanada u inicijalizaciji pregleda i rezultata. Dvije od 10 baznih putanja su neizvodljive: provjera `maksimalniPoeni == 0` nikad ne može biti tačna (mrtva, defanzivna provjera), a petlja se nikad ne izvršava 0 puta.

---

## 2. White-box testiranje

**Git commit hash sa implementiranim testovima:** `76fe60e`

Testovi su u `ezZkvi.Tests/Projekat2/FinishSimulationWhiteBoxTests.cs` (28 testova). Iznad svakog testa je komentar sa tehnikom, čvorom ili uslovom i putanjom.

### 2.1. Primijenjene tehnike i pokrivenost (Code Coverage)

| Tehnika testiranja | Primjenjiva? (Da/Ne) | Obrazloženje | Naziv unit test metoda u kodu |
| :--- | :---: | :--- | :--- |
| **Statement coverage** | Da | Minimalni skup od 4 testa izvršava sve izvodljive iskaze. Jedini neizvršiv iskaz je `? 0` u čvoru 19 (putanja P9). | `Path_P1_...`, `Path_P2_...`, `Path_P3_...`, `Statement_PitanjeBezOdgovoraIBezTekstaNakonIsteka_IzvrsavaPreostaleIskaze` |
| **Branch (Decision) coverage** | Da | Svih 9 odluka ima i tačan i netačan ishod, osim tačnog ishoda čvora 18 (neizvodljiv). Za čvor 22 testirane su granice `sada == deadline` i sekundu prije. | `Path_P1`–`Path_P8`, `Branch_TacnoNaIstekuVremena_StatusIstekao`, `Branch_SekundaPrijeIsteka_StatusZavrsen` |
| **Condition coverage** | Da | Svaki pojedinačni uslov u složenim uslovima je bio i tačan i netačan, uključujući `userId == null`. | `Path_P2_PogresanIdSesije_VracaNull`, `MCDC_SesijaDrugogStudenta_VracaNull`, `Condition_NeprijavljenKorisnik_VracaNull`, `MCDC_Odgovoreno*`, `MCDC_Neodgovoreno_*` |
| **MCDC coverage** | Da | Primijenjen na tri složena uslova: `ID == kvizSesijaId && StudentId == userId` (TT, FT, TF), `OdgovorId.HasValue && Tacno == 0` (TT, FT, TF) i `Status == ZAVRSEN \|\| Status == ISTEKAO` (FF, TF, FT). | `Path_P1_...`, `Path_P2_...`, `MCDC_SesijaDrugogStudenta_VracaNull`, `MCDC_OdgovorenoNetacno_...`, `MCDC_Neodgovoreno_...`, `MCDC_OdgovorenoTacno_...`, `Path_P8_...`, `MCDC_SesijaVecIstekla_NemaIzmjenaSesije` |
| **Loop coverage** | Da, djelimično | 0 prolaza nije izvodljivo (P10, test `Path_P3`). Pokriveni su 1, 2, n − 1, n, n + 1 prolaza (n = 5, sistemski broj pitanja u kvizu) i veliki broj (100). | `Path_P1_...`, `Loop_DvaProlaza`, `Loop_CetiriProlaza_NManjeJedan`, `Loop_PetProlaza_N`, `Loop_SestProlaza_NPlusJedan`, `Loop_StoProlaza_VelikiBroj` |
| **Data flow coverage** | Da | Praćeni su putevi od definicije do upotrebe za `ostvareniPoeni`, `tacno`/`procenat`/`ukupno` (rezultat → sesija → statistika), `stavke` (filter i sortiranje) i `odgovoriPoPitanju`. | `DataFlow_SviOdgovoriNetacni_...`, `DataFlow_MijesaniOdgovori_...`, `DataFlow_StavkeNisuSortirane_...`, `DataFlow_StavkeDrugeSesije_...`, `DataFlow_TacanOdgovorDrugogPitanja_...`, `DataFlow_PostojecaStatistika_...` |
| **Path coverage** | Da – bazni skup | Pokriven je bazni skup nezavisnih putanja (V(G) = 10): 8 izvodljivih putanja ima po jedan test, a P9 i P10 su neizvodljive. Potpuni path coverage nije izvodljiv jer broj putanja raste sa brojem prolaza kroz petlju. | `Path_P1_...` – `Path_P8_...` |

### 2.2. Dizajnirani testni slučajevi (Pregled)

| ID testa | Naziv unit test metode u kodu | Ulazni parametri | Očekivani izlaz / ponašanje | Putanja |
| :--- | :--- | :--- | :--- | :--- |
| TC-01 | `Path_P1_JednoTacnoPitanje_ZavrsavaSesijuIUpisujeStatistiku` | 1 pitanje odgovoreno tačno, `sada` = početak + 4 min | 100 %, 0,1 / 0,1 poena, 240 s, status `ZAVRSEN`, nova statistika (1, 1, 1) | P1 |
| TC-02 | `Path_P2_PogresanIdSesije_VracaNull` | `kvizSesijaId = 99` | `null`, sesija nepromijenjena | P2 |
| TC-03 | `Path_P3_SesijaBezStavki_VracaNull` | sesija bez stavki | `null`, sesija nepromijenjena | P3 |
| TC-04 | `Path_P4_PitanjeBezPonudjenihOdgovora_NijeDefinisanTacanOdgovor` | pitanje bez ijednog ponuđenog odgovora, neodgovoreno | „Nije definisan tačan odgovor“, preskočeno | P4 |
| TC-05 | `Path_P5_StavkaBezPitanja_NepoznatoPitanje` | `Pitanje = null` | „Nepoznato pitanje“ | P5 |
| TC-06 | `Path_P6_NijedanOdgovorNijeTacan_NijeDefinisanTacanOdgovor` | odgovori postoje, nijedan nije tačan | „Nije definisan tačan odgovor“, 1 netačan | P6 |
| TC-07 | `Path_P7_VrijemeIsteklo_StatusIstekaoIUtrosenoVrijemeOgraniceno` | `sada` = početak + 12 min, ograničenje 10 min | status `ISTEKAO`, utrošeno 600 s | P7 |
| TC-08 | `Path_P8_SesijaVecZavrsena_RezultatBezIzmjenaSesije` | status `ZAVRSEN` | rezultat 100 %, sesija i statistika nepromijenjene | P8 |
| TC-09 | `Statement_PitanjeBezOdgovoraIBezTekstaNakonIsteka_IzvrsavaPreostaleIskaze` | 2 pitanja (drugo bez pitanja i odgovora), `sada` = rok | čvorovi 10, 12, 15 i 23 izvršeni | P4 i P5 u petlji, P7 |
| TC-10 | `Branch_TacnoNaIstekuVremena_StatusIstekao` | `sada` = tačno rok | `ISTEKAO` | P7 |
| TC-11 | `Branch_SekundaPrijeIsteka_StatusZavrsen` | `sada` = rok − 1 s | `ZAVRSEN`, 599 s | P1 |
| TC-12 | `MCDC_SesijaDrugogStudenta_VracaNull` | `userId = "drugi-student"` | `null` | P2 |
| TC-13 | `Condition_NeprijavljenKorisnik_VracaNull` | `userId = null` | `null` | P2 |
| TC-14 | `MCDC_OdgovorenoNetacno_BrojiSeKaoNetacno` | (HasValue, Tacno == 0) = (T, T) | 1 netačan | P1 |
| TC-15 | `MCDC_Neodgovoreno_NeBrojiSeKaoNetacno` | (F, T) | 0 netačnih, 1 neodgovoreno | P1 |
| TC-16 | `MCDC_OdgovorenoTacno_NeBrojiSeKaoNetacno` | (T, F) | 0 netačnih, 1 tačan | P1 |
| TC-17 | `MCDC_SesijaVecIstekla_NemaIzmjenaSesije` | status `ISTEKAO` | bez izmjena sesije i statistike | P8 |
| TC-18 | `Loop_DvaProlaza` | 2 pitanja | 2 stavke pregleda | P1 (2 prolaza) |
| TC-19 | `Loop_CetiriProlaza_NManjeJedan` | 4 pitanja | 4 stavke, 100 % | P1 (4 prolaza) |
| TC-20 | `Loop_PetProlaza_N` | 5 pitanja | 5 stavki, 100 % | P1 (5 prolaza) |
| TC-21 | `Loop_SestProlaza_NPlusJedan` | 6 pitanja | 6 stavki, 100 % | P1 (6 prolaza) |
| TC-22 | `Loop_StoProlaza_VelikiBroj` | 100 pitanja | 10,0 / 10,0 poena (zaokruživanje zbira) | P1 (100 prolaza) |
| TC-23 | `DataFlow_SviOdgovoriNetacni_PoeniOgraniceniNaNulu` | 3 netačna odgovora (−0,09) | 0 poena, 0 % | P1 |
| TC-24 | `DataFlow_MijesaniOdgovori_IsteVrijednostiURezultatuSesijiIStatistici` | tačan, netačan, bez odgovora | 0,07 / 0,3 → 23 %, iste vrijednosti u sesiji i statistici | P1 |
| TC-25 | `DataFlow_StavkeNisuSortirane_PregledPoRednomBroju` | redni brojevi 3, 1, 2 | pregled 1, 2, 3 | P1 |
| TC-26 | `DataFlow_StavkeDrugeSesije_SeIgnorisu` | u listi je i stavka sesije 2 | ukupno 1, 100 % | P1 |
| TC-27 | `DataFlow_TacanOdgovorDrugogPitanja_NeUlaziUPregled` | tačan odgovor pitanja 99 u listi | „Nije definisan tačan odgovor“ | P4 |
| TC-28 | `DataFlow_PostojecaStatistika_SeUvecava` | postojeća statistika (2, 10, 6) | (3, 12, 7) | P1 |

### 2.3. Dokaz izvršavanja i pokrivenosti

**Screenshot Test Runner-a i Code Coverage alata:**
![Testovi](dodatak_izvjestaju/Dino_Tahirović/testovi.png)
![Pokrivenost](dodatak_izvjestaju/Dino_Tahirović/pokrivenost.png)

Pokrivenost metode `FinishSimulation0` (coverlet + ReportGenerator): **linije 100 % (77/77), grane 96,4 % (27/28)**. Jedina nepokrivena grana je `? 0` u liniji 96, odnosno čvor 19 i neizvodljiva putanja P9. Tuning verzije i refaktorisana verzija imaju 100 % pokrivenih linija (testovi ekvivalencije). Slika testova je izlaz komande `dotnet test` pokrenute na MacBooku (VSTest 17.11.2, arm64): 33/33 testa prošla.

*Napomena:* kolona „Cyclomatic complexity“ u ReportGeneratoru (28 za `FinishSimulation0`) računa se iz grana u IL kodu koje bilježi coverlet i nije ista mjera kao McCabe V(G) iz Code Metrics (14).

---

## 3. Code Tuning (Optimizacija performansi)

### 3.1. Pregled primijenjenih tehnika i rezultata mjerenja

**Alat korišten za mjerenje:** BenchmarkDotNet 0.15.8 (`[MemoryDiagnoser]`, .NET 8.0.34 Arm64 RyuJIT, Release, MacBook Air M1), projekat `ezZkvi.BenchmarksDino`. Projekat kompajlira iste izvorne fajlove metode (Models, ViewModel, `Projekat2`) direktno, a ne kroz referencu na `ezZkvi`, jer paket za scaffolding u `ezZkvi` traži Roslyn 4.8.0, a BenchmarkDotNet 0.15.8 traži Roslyn 4.14.0 (greška NU1107). Mjereno je sa 5 (stvarna veličina kviza), 100 i 1000 pitanja u sesiji (po 4 ponuđena odgovora, trećina tačno, trećina netačno i trećina bez odgovora, uz 3× više stavki drugih sesija u listi).

Redoslijed tehnika određen je mjerenjem: prvo je uklonjeno najveće usko grlo (grupisanje odgovora), jer se efekat manjih tehnika, npr. jamminga, ne vidi dok ono postoji.

| Faza / Tehnika tuninga | Git Commit Hash | Opis izmjene (1 rečenica) | Vrijeme (5; 100; 1000) | Memorija (5; 100; 1000) | McCabe (V(G)) | MI |
| :--- | :---: | :--- | :---: | :---: | :---: | :---: |
| **0. Baseline** | `05bbb46` | Početno stanje `FinishSimulation0` | 3,19 µs; 47,62 µs; 642,93 µs | 4,76 KB; 63,57 KB; 592,83 KB | 14 | 38 |
| **1. Lookup tabela tačnih odgovora** | `e47e09c` | `GroupBy` + `ToDictionary` + `FirstOrDefault` po pitanju zamijenjeni su rječnikom pitanje → prvi tačan odgovor, napravljenim u jednom prolazu, sa jeftinim testom `IsTacan` prije pretrage. | 1,09 µs; 12,84 µs; 153,23 µs | 2,04 KB; 14,38 KB; 129,63 KB | 17 | 39 |
| **2. HashSet umjesto liste** | `ff121b0` | `pitanjeIds` je `HashSet<int>` umjesto `List<int>`, pa je `Contains` O(1) umjesto linearne pretrage. | 1,22 µs; 9,59 µs; 102,15 µs | 2,22 KB; 19,73 KB; 182,89 KB | 18 | 39 |
| **3. Jamming (spajanje petlji)** | `d492adc` | Tri `Count` i jedan `Sum` nakon petlje spojeni su u postojeću `foreach` petlju, pa se lista stavki prolazi jednom umjesto pet puta. | 0,88 µs; 6,20 µs; 68,51 µs | 2,06 KB; 19,57 KB; 182,73 KB | 20 | 38 |

![Benchmark](dodatak_izvjestaju/Dino_Tahirović/benchmark.png)

### 3.2. Diskusija (Performanse vs. Kvalitet koda)

**Git commit hash sa implementiranim promjenama:** `d492adc` (testovi ekvivalencije i benchmark projekat: `1716a17`)

**Kratka analiza:** Najveći efekat dala je tehnika 1 (lookup tabela): pri 1000 pitanja vrijeme pada sa 642,93 na 153,23 µs (4,2×), a memorija sa 592,83 na 129,63 KB, jer više nema `GroupBy`, `ToDictionary` i liste odgovora za svako pitanje. Tehnika 2 (HashSet) ubrzava 100 i 1000 pitanja za 25 %, odnosno 33 %, ali troši oko 40 % više memorije za sam skup, a pri 5 pitanja je malo sporija (1,09 → 1,22 µs), jer je za 5 elemenata linearna pretraga jeftinija od pravljenja skupa. Tehnika 3 (jamming) smanjuje vrijeme za još oko 30 % na svim veličinama (102,15 → 68,51 µs pri 1000 pitanja). U probnom mjerenju, kada je jamming primijenjen prvi, nije imao mjerljiv efekat jer je usko grlo bilo grupisanje odgovora, pa su tehnike poredane po veličini uskog grla. Ukupno je `FinishSimulation3` 9,4× brža od baseline-a pri 1000 pitanja (3,6× pri stvarnoj veličini kviza od 5 pitanja) uz 3,2× manje memorije. Cijena je McCabe koji raste sa 14 na 20 (LINQ i lambde su zamijenjeni eksplicitnim petljama i `if` iskazima, a jamming dodaje tri `if`-a u petlju) i LOC koji raste sa 111 na 142, dok MI ostaje 38–39: kod je brži, ali duži i teži za čitanje, što treba vratiti refaktoringom.

---

## 4. Refaktoring

**Finalni Git commit hash (nakon refaktoringa):** `09d1b8e`

### 4.1. Pregled refaktoring koraka po checklisti

| Redni br. | Naziv refaktoring tehnike | Stavka iz checkliste (Predavanje 8-1) | Kratki opis promjene u kodu |
| :---: | :--- | :--- | :--- |
| 1 | Replace a magic number with a named constant | Data Level Refactorings | `1`, `0`, `2`, `100`, `60` i dva teksta postali su `OznakaTacnog`, `OznakaNetacnog`, `BrojDecimala`, `PunProcenat`, `SekundiUMinuti`, `TekstNepoznatogPitanja` i `TekstBezTacnogOdgovora` |
| 2 | Extract a routine | Routine Level Refactorings | Izdvojene `NadjiSesijuStudenta`, `UcitajStavkeSesije`, `NapraviMapuTacnihOdgovora`, `NapraviStavkuPregleda`, `NapraviRezultat` i `IzracunajProcenat` |
| 3 | Move a complex boolean expression into a well-named boolean function | Statement Level Refactorings | `JeSesijaStudenta`, `JeVrijemeIsteklo`, `JeTacno`, `JeOdgovoreno` i `JeNetacno` |
| 4 | Replace a traditional record with a data class | Data Level Refactorings | Četiri odvojena brojača iz tuninga 3 (`tacno`, `netacno`, `neodgovoreno`, `zbirPoena`) su klasa `StatistikaSesije` sa metodom `Dodaj` |
| 5 | Separate query operations from modification operations | Routine Level Refactorings | Rezultat se računa bez izmjena, a sve izmjene sesije i statistike studenta su u `ZavrsiSesiju` |
| 6 | Pass a whole object rather than specific fields | Routine Level Refactorings | Četiri liste su objedinjene u `SimulacijaPodaci`, pa metoda ima 4 umjesto 7 parametara (smell: preduga lista parametara) |
| 7 | Rename a variable with a clearer or more informative name | Data Level Refactorings | `vecObradjena` → `sesijaVecZavrsena`, `pitanjeIds` → `pitanjaSesije` |
| 8 | Return as soon as you know the answer | Statement Level Refactorings | Ternarni izraz za procenat je `IzracunajProcenat` sa ranim `return 0` |

### 4.2. Poređenje metrika (Poslije tuninga vs. Poslije refaktoringa)

| Metrika (Code Metrics) | Poslije Code Tuninga (`FinishSimulation3`) | Poslije Refaktoringa (`FinishSimulation4`) | Promjena (Δ) |
| :--- | :---: | :---: | :---: |
| **Ciklomatska kompleksnost (V(G))** | 20 | 5 | −15 |
| **Broj linija koda (LOC, izvorni)** | 142 | 44 | −98 |
| **Indeks održavanja (MI)** | 38 | 54 | +16 |

**Screenshot finalnog stanja Code Metrics alata:** ![Code Metrics](dodatak_izvjestaju/Dino_Tahirović/metrike.png)

### 4.3. Zaključak o refaktoringu

**Kratka analiza:** Refaktoring je glavnu metodu sveo sa V(G) 20 na 5, LOC sa 142 na 44 i podigao MI sa 38 na 54, jer su pronalazak sesije, učitavanje stavki, lookup tabela, stavka pregleda, rezultat i završavanje sesije izdvojeni u metode sa jednom odgovornošću (najveća, `NapraviStavkuPregleda`, ima V(G) = 6, a sve pomoćne metode imaju MI između 64 i 94). Zbir kompleksnosti cijele klase je 30, više od 20 u `FinishSimulation3`, ali je svaki dio kratak i može se razumjeti i testirati zasebno, a metoda ima 4 umjesto 7 parametara. Ponašanje je ostalo isto: test ekvivalencije poredi `FinishSimulation4` sa `FinishSimulation0` na 2000 nasumičnih ulaza (rezultat, pregled i sve izmjene sesije i statistike). Performanse su ostale na nivou tuninga: pri 1000 pitanja je čak nešto brža (64,44 prema 68,51 µs), a pri 5 pitanja je razlika (0,92 prema 0,88 µs) u granicama greške mjerenja, uz 0,07 KB više memorije po pozivu zbog objekta `StatistikaSesije`, pa je refaktoring vratio čitljivost koju je tuning narušio, bez gubitka brzine.
