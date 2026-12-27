# Izvještaj – Projektni zadatak II (Verifikacija i validacija softvera)

- **Ime i prezime studenta:** Amir Džafić
- **Broj indeksa:** 19845
- **Tim / Grupa:** Grupa1-Tim4
- **Analizirana metoda:** `PredmetController.ImportCSV()`

> **Napomena za studente:** Popunjavajte isključivo polja označena u uglastim zagradama `[...]`. Držite se ograničenja broja rečenica - duži generički tekstovi se neće čitati niti bodovati. Svi dokazi (slike, logovi) moraju biti commitovani u repozitorij u folderu `/dodatak_izvjestaju/ime_studenta`.

---

## 0. Proširenje metode

Proširenje nije potrebno: metoda ima V(G) = 13 (ručno), odnosno 18 (Code Metrics), što je iznad minimuma 7. Analizirana je izdvojena kopija `ImportCsv0` iz `PredmetController.ImportCsv`, bez zavisnosti od kontrolera i baze (`IFormFile` → `Stream`, baza → liste, provjere pristupa → `bool` parametri, `TempData` → povratna vrijednost).

## 1. McCabe metrika i kontrolni graf

**Početni Git commit hash (baseline):** `b2262ea`

### 1.1. Poređenje ručnog proračuna i IDE alata

| Metrika                               | Ručni proračun | Rezultat IDE alata (Code Metrics) | Napomena / Razlika                                                                                                                                                                      |
| :------------------------------------ | :------------: | :-------------------------------: | :-------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| **Ciklomatska kompleksnost ($V(G)$)** |       13       |                18                 | Ručni proračun (V(G)=P+1=12+1=13) zasnovan je na broju čvorova odlučivanja, a Code Metrics za svaki složeniji uslov dodaje +1 za svaki logički operator (AND, OR), pa je rezultat veći. |
| **Broj linija koda (LOC)**            |       -        |              111/50               | Linije izvornog koda / linije izvršnog koda                                                                                                                                             |
| **Indeks održavanja (MI)**            |       -        |                37                 | Prihvatljiva održivnost                                                                                                                                                                 |
| **Dubina nasljeđivanja / Coupling**   |       -        |               1/13                | -                                                                                                                                                                                       |

### 1.2. Kontrolni graf i IDE Code Metrics

- **Rukom nacrtan kontrolni graf (CFG):**
  ![alt text](dodatak_izvjestaju/Amir_Džafić/slika1.jpg)
- **Screenshot IDE Code Metrics alata:**
  ![alt text](dodatak_izvjestaju/Amir_Džafić/slika2.png)
- **Raspisane putanje u kontrolom grafu:**
  | ID | Putanja |
  |:---:|:---|
  | P1 | 1-3-5-7-9-10-11-12-10-11-13-15-17-19-21-23-25-10-26 |
  | P2 | 1-2 |
  | P3 | 1-3-4 |
  | P4 | 1-3-5-6 |
  | P5 | 1-3-5-7-8 |
  | P6 | 1-3-5-7-9-10-26 |
  | P7 | 1-3-5-7-9-10-11-12-10-26 |
  | P8 | 1-3-5-7-9-10-11-12-10-11-13-14-10-26 |
  | P9 | 1-3-5-7-9-10-11-12-10-11-13-15-16-10-26 |
  | P10 | 1-3-5-7-9-10-11-12-10-11-13-15-17-18-10-26 |
  | P11 | 1-3-5-7-9-10-11-12-10-11-13-15-17-19-20-10-26 |
  | P12 | 1-3-5-7-9-10-11-12-10-11-13-15-17-19-21-22-23-25-10-26 |
  | P13 | 1-3-5-7-9-10-11-12-10-11-13-15-17-19-21-23-24-10-26 |

### 1.3. Diskusija kvaliteta koda

**Kratka analiza (maksimalno 3 rečenice):** Ciklomatska kompleksnost metode prema alatu iznosi 18 (ručno 13), što je znatno iznad preporučenih 10, pa samo bazni skup nezavisnih putanja zahtijeva najmanje 13 testova. Indeks održavanja od 37 je u zelenoj zoni, ali dužina metode (111 linija), veliki `if` s četiri uslova i više uzastopnih provjera smanjuju čitljivost i otežavaju održavanje. Testabilnost je dobra jer provjere završavaju s `continue` ili `return`, pa se svaka grana može pokriti jednim ulaznim CSV-om, ali bi razdvajanje validacije, parsiranja i snimanja smanjilo kompleksnost.

---

## 2. White-box testiranje

**Git commit hash sa implementiranim testovima:** `f49f6b0`

### 2.1. Primijenjene tehnike i pokrivenost (Code Coverage)

| Tehnika testiranja             | Primjenjiva? (Da/Ne) | Obrazloženje (ako nije primjenjiva)                                                                                                      |                                                                                                                                                                                                                                                                                            Naziv unit test metoda u kodu                                                                                                                                                                                                                                                                                            |
| :----------------------------- | :------------------: | :--------------------------------------------------------------------------------------------------------------------------------------- | :-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------: |
| **Statement coverage**         |          Da          | /                                                                                                                                        |                                                                                                                                                                                                                                                           Svi testovi, minimalno `Statement_Path_Loop_ZaglavljeIJedanIspravanRed_Dodano` i rane provjere                                                                                                                                                                                                                                                            |
| **Branch (Decision) coverage** |          Da          | /                                                                                                                                        |                                                                                                                                             `Statement_Branch_PredmetNePostoji_VracaGresku`, `Branch_NemaPristupaPredmetu_VracaGresku`, `Branch_OblastNijeValidna_VracaGresku`, `Branch_PrazanRed_SePreskace`, `Branch_ManjeOdSedamPolja_Preskoceno`, `Branch_PredugOdgovor_Preskoceno`, `Branch_NepoznataTezina_PostavljaSrednje`, `Branch_DuplikatPitanja_Preskoceno`                                                                                                                                             |
| **Condition coverage**         |          Da          | /                                                                                                                                        |                                                                                                                                                                                                                                     `Condition_MCDC_FileJeNull_VracaGresku`, `Condition_MCDC_FileDuzinaNula_VracaGresku`, `MCDC_VelikiIf_*`, `Branch_PredugOdgovor_Preskoceno`                                                                                                                                                                                                                                      |
| **MCDC coverage**              |          Da          | Za odluku u čvoru 19 uslov `Length < 1` se ne može ostvariti jer su prazni odgovori već odbačeni u `validni`, pa je MC/DC tu djelimičan. |                                                                                                                                     `Condition_MCDC_FileJeNull_VracaGresku`, `Condition_MCDC_FileDuzinaNula_VracaGresku`, `MCDC_VelikiIf_KratakTekst_Preskoceno`, `MCDC_VelikiIf_PredugTekst_Preskoceno`, `MCDC_VelikiIf_SamoJedanOdgovor_Preskoceno`, `MCDC_VelikiIf_TacanOdgovorNePostoji_Preskoceno`, `Statement_Path_Loop_ZaglavljeIJedanIspravanRed_Dodano` (bazni slučaj)                                                                                                                                     |
| **Loop coverage**              |          Da          | /                                                                                                                                        |                                                                                                                                                                                                        `Loop_NulaProlaza_PrazanStream`, `Loop_JedanProlaz_SamoZaglavlje`, `Statement_Path_Loop_ZaglavljeIJedanIspravanRed_Dodano`, `Loop_ViseProlaza_PetIspravnihRedova`, `Loop_VelikiBroj_PetStotinaRedova`                                                                                                                                                                                                        |
| **Data flow coverage**         |          Da          | /                                                                                                                                        |                                                                                                                                                                                                                                                   `DataFlow_TacanOdgovorMalimSlovom`, `DataFlow_Brojaci_MjesaniRedovi`, `Branch_NepoznataTezina_PostavljaSrednje`                                                                                                                                                                                                                                                   |
| **Path coverage**              |          Da          | Bazni skup nezavisnih putanja (V(G) = 13); potpuni path coverage nije izvodljiv jer while petlja daje neograničen broj putanja.          | `P1: Statement_Path_Loop_ZaglavljeIJedanIspravanRed_Dodano; P2: Statement_Branch_PredmetNePostoji_VracaGresku; P3: Branch_NemaPristupaPredmetu_VracaGresku; P4: Branch_OblastNijeValidna_VracaGresku; P5: Condition_MCDC_FileJeNull_VracaGresku, Condition_MCDC_FileDuzinaNula_VracaGresku; P6: Loop_NulaProlaza_PrazanStream; P7: Loop_JedanProlaz_SamoZaglavlje; P8: Branch_PrazanRed_SePreskace; P9: Branch_ManjeOdSedamPolja_Preskoceno; P10: MCDC_VelikiIf_KratakTekst_Preskoceno; P11: Branch_PredugOdgovor_Preskoceno; P12: Branch_NepoznataTezina_PostavljaSrednje; P13: Branch_DuplikatPitanja_Preskoceno` |

### 2.2. Dizajnirani testni slučajevi (Pregled)

| ID testa | Naziv unit test metode u kodu                           | Ulazni parametri                    | Očekivani izlaz / ponašanje                     | Koju granu / putanju pokriva (čvorovi sa CFG-a)     |
| :------- | :------------------------------------------------------ | :---------------------------------- | :---------------------------------------------- | :-------------------------------------------------- |
| TC-01    | `Statement_Branch_PredmetNePostoji_VracaGresku`         | `predmetPostoji = false`            | greška "Odaberi predmet za uvoz.", 0 / 0        | 1-2                                                 |
| TC-02    | `Branch_NemaPristupaPredmetu_VracaGresku`               | `imaPristup = false`                | greška "Nemaš pristup ovom predmetu."           | 1-3-4                                               |
| TC-03    | `Branch_OblastNijeValidna_VracaGresku`                  | `oblastValidna = false`             | greška o oblasti                                | 1-3-5-6                                             |
| TC-04    | `Condition_MCDC_FileJeNull_VracaGresku`                 | `file = null`                       | greška "Odaberi CSV fajl."                      | 1-3-5-7-8                                           |
| TC-05    | `Condition_MCDC_FileDuzinaNula_VracaGresku`             | prazan stream, `fileLength = 0`     | greška "Odaberi CSV fajl."                      | 1-3-5-7-8                                           |
| TC-06    | `Loop_NulaProlaza_PrazanStream`                         | prazan stream, `fileLength = 1`     | 0 dodano, 0 preskočeno                          | 1-3-5-7-9-10-26                                     |
| TC-07    | `Loop_JedanProlaz_SamoZaglavlje`                        | samo zaglavlje                      | 0 / 0                                           | ...-10-11-12-10-26                                  |
| TC-08    | `Branch_PrazanRed_SePreskace`                           | zaglavlje + prazni redovi           | 0 / 0                                           | ...-11-13-14-10-26                                  |
| TC-09    | `Branch_ManjeOdSedamPolja_Preskoceno`                   | red s 6 polja                       | 0 dodano, 1 preskočeno                          | ...-13-15-16-10-26                                  |
| TC-10    | `MCDC_VelikiIf_KratakTekst_Preskoceno`                  | tekst "abc"                         | 0 / 1                                           | ...-15-17-18-10-26                                  |
| TC-11    | `MCDC_VelikiIf_PredugTekst_Preskoceno`                  | tekst od 1001 znak                  | 0 / 1                                           | ...-15-17-18-10-26                                  |
| TC-12    | `MCDC_VelikiIf_SamoJedanOdgovor_Preskoceno`             | samo odgovor A                      | 0 / 1                                           | ...-15-17-18-10-26                                  |
| TC-13    | `MCDC_VelikiIf_TacanOdgovorNePostoji_Preskoceno`        | tačan odgovor "E"                   | 0 / 1                                           | ...-15-17-18-10-26                                  |
| TC-14    | `Branch_PredugOdgovor_Preskoceno`                       | odgovor od 501 znak                 | 0 / 1                                           | ...-17-19-20-10-26                                  |
| TC-15    | `Branch_NepoznataTezina_PostavljaSrednje`               | težina "NEPOZNATO"                  | 1 dodano, težina SREDNJE                        | ...-19-21-22-23-25-10-26                            |
| TC-16    | `Branch_DuplikatPitanja_Preskoceno`                     | pitanje s istim tekstom već postoji | 0 / 1                                           | ...-21-23-24-10-26                                  |
| TC-17    | `Statement_Path_Loop_ZaglavljeIJedanIspravanRed_Dodano` | zaglavlje + ispravan red            | 1 / 0, 1 pitanje, 4 odgovora, tačan je "Cetiri" | 1-3-5-7-9-10-11-12-10-11-13-15-17-19-21-23-25-10-26 |
| TC-18    | `Loop_ViseProlaza_PetIspravnihRedova`                   | zaglavlje + 5 redova                | 5 / 0, 20 odgovora                              | P1 ponovljen 5 puta                                 |
| TC-19    | `Loop_VelikiBroj_PetStotinaRedova`                      | zaglavlje + 500 redova              | 500 / 0                                         | P1 ponovljen 500 puta                               |
| TC-20    | `DataFlow_TacanOdgovorMalimSlovom`                      | tačan = "d"                         | odgovor D je tačan                              | P1                                                  |
| TC-21    | `DataFlow_Brojaci_MjesaniRedovi`                        | ispravan, neispravan, ispravan red  | 2 / 1                                           | P1 + P10 + P1                                       |

### 2.3. Dokaz izvršavanja i pokrivenosti

**Screenshot Test Runner-a i Code Coverage alata:**
![alt text](dodatak_izvjestaju/Amir_Džafić/slika3.png)
![alt text](dodatak_izvjestaju/Amir_Džafić/slika4.png)

---

## 3. Code Tuning (Optimizacija performansi)

### 3.1. Pregled primijenjenih tehnika i rezultata mjerenja

**Alat korišten za mjerenje:** BenchmarkDotNet 0.15.8 (`[MemoryDiagnoser]`, .NET 10.0.16, Release), po 100 i 1000 redova CSV-a (svaki 10. red neispravan, ostali ispravni i različiti)

| Faza / Tehnika tuninga                          | Git Commit Hash | Opis izmjene (1 rečenica)                                                                                     | Vrijeme izvršavanja (1000 redova; 100 redova) | Alocirana memorija (1000; 100 redova) | McCabe (V(G)) | Indeks održavanja (MI) |
| :---------------------------------------------- | :-------------: | :------------------------------------------------------------------------------------------------------------ | :-------------------------------------------: | :-----------------------------------: | :-----------: | :--------------------: |
| **0. Baseline (prije tuninga)**                 |    `f49f6b0`    | Početno stanje metode `ImportCsv0`                                                                            |               89335 µs; 1125 µs               |           46875 KB; 700 KB            |      18       |           37           |
| **1. Eliminacija ponovljenih izraza**           |    `5afc7d9`    | `NormalizujUnos` se poziva jednom po odgovoru umjesto do 3 puta, a rezultat se pamti.                         |               89029 µs; 970 µs                |           46575 KB; 671 KB            |      20       |           36           |
| **2. Keširanje (HashSet ključeva)**             |    `7434168`    | Ključevi postojećih pitanja računaju se jednom i čuvaju u `HashSet`, umjesto linearne pretrage za svaki red.  |                2162 µs; 189 µs                |            2283 KB; 234 KB            |      20       |           35           |
| **3. Minimiziranje rada u petlji (bez LINQ-a)** |    `26e51a2`    | LINQ (`Where`, `ToList`, `Any`, `Select`) zamijenjen petljama nad nizom od 4 elementa koji se alocira jednom. |                1826 µs; 159 µs                |            1705 KB; 176 KB            |      26       |           33           |

### 3.2. Diskusija (Performanse vs. Kvalitet koda)

**Git commit hash sa implementiranim promjenama:** `26e51a2`

**Kratka analiza:** Najveći efekat dala je tehnika 2 (HashSet): metoda je prešla iz kvadratne u linearnu složenost, pa je za 1000 redova oko 41 put brža i alocira 95% manje memorije, dok tehnika 1 pri 1000 redova nema mjerljiv efekat jer pretraga duplikata dominira vremenom. Tehnika 3 dodatno smanjuje vrijeme za 16% i memoriju za 25% u odnosu na tehniku 2 uklanjanjem LINQ alokacija. McCabe je porastao s 18 na 26 jer su lambde i LINQ upiti zamijenjeni eksplicitnim petljama i uslovima (`for`, `if`, `&&`, `||`), koje alat broji kao dodatne grane, a tehnika 2 ne dodaje nove grane pa V(G) ostaje 20. Indeks održavanja pada s 37 na 33 jer je kod duži (147 linija prema 111) i manje deklarativan, što potvrđuje da je tuning nauštrb čitljivosti i da je to cijena koju refaktoring u sljedećoj fazi treba djelimično vratiti.

---

## 4. Refaktoring

**Finalni Git commit hash (nakon refaktoringa):** `dbcc81e`

### 4.1. Pregled refaktoring koraka po checklisti

| Redni br. | Naziv refaktoring tehnike                                                                        | Stavka iz checkliste (Predavanje 8-1)   | Kratki opis promjene u kodu                                                                                                                        |
| :-------: | :----------------------------------------------------------------------------------------------- | :-------------------------------------- | :------------------------------------------------------------------------------------------------------------------------------------------------- |
|     1     | Replace a magic number with a named constant                                                     | Data Level Refactorings (slajd 18)      | Brojevi 7, 5, 1000, 2, 500, 4 i indeksi polja zamijenjeni konstantama (`MinBrojPolja`, `MaxDuzinaPitanja`...), a poruke grešaka string konstantama |
|     2     | Extract a routine                                                                                | Routine Level Refactorings (slajd 24)   | Validacija ulaza izdvojena u `ProvjeriUlaz`                                                                                                        |
|     3     | Move a complex boolean expression into a well-named boolean function                             | Statement Level Refactorings (slajd 21) | `file == null \|\| fileLength == 0` je `NemaSadrzaja`                                                                                              |
|     4     | Extract a routine                                                                                | Routine Level Refactorings              | Čitanje redova izdvojeno u `CitajRedoveBezZaglavlja`, nestala zastavica `prviRed`                                                                  |
|     5     | Extract a routine                                                                                | Routine Level Refactorings              | Tijelo petlje izdvojeno u `ObradiRed`, uz `PregledajOdgovore`, `NormalizujOdgovore`, `ParsirajTezinu`, `DodajPitanjeSaOdgovorima`                  |
|     6     | Introduce an intermediate variable                                                               | Data Level Refactorings                 | Uvedena varijabla `pitanjeVecPostoji`                                                                                                              |
|     7     | Move a complex boolean expression into a well-named function + Decompose a boolean expression    | Statement Level Refactorings            | Veliki `if` sa četiri uslova postao `JeRedValidan` s imenovanim dijelovima u pozitivnom obliku                                                     |
|     8     | Use break or return instead of a loop control variable                                           | Statement Level Refactorings            | Zastavica `neispravanOdgovor` zamijenjena s `return false`                                                                                         |
|     9     | Replace a traditional record with a data class + Pass a whole object rather than specific fields | Data Level / Routine Level Refactorings | Parametri uvoza objedinjeni u klasu `KontekstUvoza`                                                                                                |

### 4.2. Poređenje metrika (Poslije tuninga vs. Poslije refaktoringa)

| Metrika (Code Metrics)              | Poslije Code Tuninga (`ImportCsv3`) | Poslije Refaktoringa (`ImportCsv4`) | Promjena (Δ) |
| :---------------------------------- | :---------------------------------: | :---------------------------------: | :----------: |
| **Ciklomatska kompleksnost (V(G))** |                 26                  |                  4                  |     −22      |
| **Broj linija koda (LOC, izvorni)** |                 147                 |                 39                  |     −108     |
| **Indeks održavanja (MI)**          |                 33                  |                 61                  |     +28      |

**Screenshot finalnog stanja Code Metrics alata:** ![Code Metrics](dodatak_izvjestaju/Amir_Džafić/codemetricsrefaktoringa.png)

### 4.3. Zaključak o refaktoringu

**Kratka analiza:** Refaktoring je glavnu metodu sveo s V(G) 26 na 4 i podigao indeks održavanja s 33 na 61, jer su čitanje, validacija, normalizacija i snimanje razdvojeni u metode s jednom odgovornošću (najveća ima V(G) = 5), a magični brojevi i složeni uslovi zamijenjeni konstantama i imenovanim funkcijama. Zbir kompleksnosti svih metoda je porastao (oko 38), ali je svaki dio razumljiv i može se zasebno testirati. Ponašanje je ostalo isto (testovi ekvivalencije prolaze), a benchmark pokazuje da su performanse ostale na nivou `ImportCsv3` (1927 prema 1943 µs za 1000 redova, memorija 1706 prema 1705 KB).
