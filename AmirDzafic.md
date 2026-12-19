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

**Početni Git commit hash (baseline):** `08a565c`

### 1.1. Poređenje ručnog proračuna i IDE alata

| Metrika                               | Ručni proračun | Rezultat IDE alata (Code Metrics) | Napomena / Razlika                                                                                                                                                                      |
| :------------------------------------ | :------------: | :-------------------------------: | :-------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| **Ciklomatska kompleksnost ($V(G)$)** |       13       |                19                 | Ručni proračun (V(G)=P+1=12+1=13) zasnovan je na broju čvorova odlučivanja, a Code Metrics za svaki složeniji uslov dodaje +1 za svaki logički operator (AND, OR), pa je rezultat veći. |
| **Broj linija koda (LOC)**            |       -        |              109/55               | Linije izvornog koda / linije izvršnog koda                                                                                                                                             |
| **Indeks održavanja (MI)**            |       -        |                36                 | Prihvatljiva održivnost                                                                                                                                                                 |
| **Dubina nasljeđivanja / Coupling**   |       -        |               3/25                | -                                                                                                                                                                                       |

### 1.2. Kontrolni graf i IDE Code Metrics

- **Rukom nacrtan kontrolni graf (CFG):**
  ![alt text](dodatak_izvjestaju/Amir_Džafić/slika1.jpg)
- **Screenshot IDE Code Metrics alata:**
  ![alt text](dodatak_izvjestaju/Amir_Džafić/slika2.png)
- **Raspisane putanje u kontrolom grafu:** _(Iz nacrtanog kontrolnog grafa raspisati sve moguće putanje izvršenja koda na osnovu kojih će u nastavku biti kreirani testni slučajevi)_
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
  | P9 | ...-11-13-15-16-10-26 |
  | P10 | ...-15-17-18-10-26 |
  | P11 | ...-17-19-20-10-26 |
  | P12 | ...-19-21-22-23-25-10-26 |
  | P13 | ...-21-23-24-10-26 |

### 1.3. Diskusija kvaliteta koda

**Kratka analiza (maksimalno 3 rečenice):** Ciklomatska kompleksnost metode prema alatu iznosi 18 (ručno 13), što je znatno iznad preporučenih 10, pa samo bazni skup nezavisnih putanja zahtijeva najmanje 13 testova. Indeks održavanja od 37 je u zelenoj zoni, ali dužina metode (111 linija), veliki `if` s četiri uslova i više uzastopnih provjera smanjuju čitljivost i otežavaju održavanje. Testabilnost je dobra jer provjere završavaju s `continue` ili `return`, pa se svaka grana može pokriti jednim ulaznim CSV-om, ali bi razdvajanje validacije, parsiranja i snimanja smanjilo kompleksnost.

---

## 2. White-box testiranje

**Git commit hash sa implementiranim testovima:** `f49f6b0`

### 2.1. Primijenjene tehnike i pokrivenost (Code Coverage)

| Tehnika testiranja             | Primjenjiva? (Da/Ne) | Obrazloženje (ako nije primjenjiva)                                                                                                      |                                                                                                                                                        Naziv unit test metoda u kodu                                                                                                                                                        |
| :----------------------------- | :------------------: | :--------------------------------------------------------------------------------------------------------------------------------------- | :-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------: |
| :---                           |        :---:         | :---                                                                                                                                     |                                                                                                                                                                    :---                                                                                                                                                                     |
| **Statement coverage**         |          Da          | /                                                                                                                                        |                                                                                                                       Svi testovi, minimalno `Statement_Path_Loop_ZaglavljeIJedanIspravanRed_Dodano` i rane provjere                                                                                                                        |
| **Branch (Decision) coverage** |          Da          | /                                                                                                                                        |         `Statement_Branch_PredmetNePostoji_VracaGresku`, `Branch_NemaPristupaPredmetu_VracaGresku`, `Branch_OblastNijeValidna_VracaGresku`, `Branch_PrazanRed_SePreskace`, `Branch_ManjeOdSedamPolja_Preskoceno`, `Branch_PredugOdgovor_Preskoceno`, `Branch_NepoznataTezina_PostavljaSrednje`, `Branch_DuplikatPitanja_Preskoceno`         |
| **Condition coverage**         |          Da          | /                                                                                                                                        |                                                                                                 `Condition_MCDC_FileJeNull_VracaGresku`, `Condition_MCDC_FileDuzinaNula_VracaGresku`, `MCDC_VelikiIf_*`, `Branch_PredugOdgovor_Preskoceno`                                                                                                  |
| **MCDC coverage**              |          Da          | Za odluku u čvoru 19 uslov `Length < 1` se ne može ostvariti jer su prazni odgovori već odbačeni u `validni`, pa je MC/DC tu djelimičan. | `Condition_MCDC_FileJeNull_VracaGresku`, `Condition_MCDC_FileDuzinaNula_VracaGresku`, `MCDC_VelikiIf_KratakTekst_Preskoceno`, `MCDC_VelikiIf_PredugTekst_Preskoceno`, `MCDC_VelikiIf_SamoJedanOdgovor_Preskoceno`, `MCDC_VelikiIf_TacanOdgovorNePostoji_Preskoceno`, `Statement_Path_Loop_ZaglavljeIJedanIspravanRed_Dodano` (bazni slučaj) |
| **Loop coverage**              |          Da          | /                                                                                                                                        |                                                                    `Loop_NulaProlaza_PrazanStream`, `Loop_JedanProlaz_SamoZaglavlje`, `Statement_Path_Loop_ZaglavljeIJedanIspravanRed_Dodano`, `Loop_ViseProlaza_PetIspravnihRedova`, `Loop_VelikiBroj_PetStotinaRedova`                                                                    |
| **Data flow coverage**         |          Da          | /                                                                                                                                        |                                                                                                               `DataFlow_TacanOdgovorMalimSlovom`, `DataFlow_Brojaci_MjesaniRedovi`, `Branch_NepoznataTezina_PostavljaSrednje`                                                                                                               |
| **Path coverage**              |          Ne          | Petlja `while` daje neograničen broj puteva (zavisi od broja redova), pa je izvodljiv samo bazni skup od V(G) = 13 nezavisnih putanja.   |                                                                                                                                                                      /                                                                                                                                                                      |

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

**Alat korišten za mjerenje:** BenchmarkDotNet 0.15.8 (`[MemoryDiagnoser]`, .NET 10.0.16, Release), po 100 i 1000 redova CSV-a (svaki 10. red neispravan, ostali ispravni i različiti)

### 3.1. Pregled primijenjenih tehnika i rezultata mjerenja

**Alat korišten za mjerenje:** BenchmarkDotNet 0.15.8 (`[MemoryDiagnoser]`, .NET 10.0.16, Release), po 100 i 1000 redova CSV-a (svaki 10. red neispravan, ostali ispravni i različiti)

| Faza / Tehnika tuninga                          | Git Commit Hash | Opis izmjene (1 rečenica)                                                                                     | Vrijeme izvršavanja (1000 redova; 100 redova) | Alocirana memorija (1000; 100 redova) | McCabe (V(G)) | Indeks održavanja (MI) |
| :---------------------------------------------- | :-------------: | :------------------------------------------------------------------------------------------------------------ | :-------------------------------------------: | :-----------------------------------: | :-----------: | :--------------------: |
| **0. Baseline (prije tuninga)**                 |    `f49f6b0`    | Početno stanje metode `ImportCsv0`                                                                            |              89.335 µs; 1.125 µs              |           46.875 KB; 700 KB           |      18       |           37           |
| **1. Eliminacija ponovljenih izraza**           |    `5afc7d9`    | `NormalizujUnos` se poziva jednom po odgovoru umjesto do 3 puta, a rezultat se pamti.                         |               89.029 µs; 970 µs               |           46.575 KB; 671 KB           |      20       |           36           |
| **2. Keširanje (HashSet ključeva)**             |    `7434168`    | Ključevi postojećih pitanja računaju se jednom i čuvaju u `HashSet`, umjesto linearne pretrage za svaki red.  |               2.162 µs; 189 µs                |           2.283 KB; 234 KB            |      20       |           35           |
| **3. Minimiziranje rada u petlji (bez LINQ-a)** |    `26e51a2`    | LINQ (`Where`, `ToList`, `Any`, `Select`) zamijenjen petljama nad nizom od 4 elementa koji se alocira jednom. |               1.826 µs; 159 µs                |           1.705 KB; 176 KB            |      26       |           33           |

### 3.2. Diskusija (Performanse vs. Kvalitet koda)

**Git commit hash sa implementiranim promjenama:** `26e51a2`

**Kratka analiza:** Najveći efekat dala je tehnika 2 (HashSet): metoda je prešla iz kvadratne u linearnu složenost, pa je za 1000 redova oko 41 put brža i alocira 95% manje memorije, dok tehnika 1 pri 1000 redova nema mjerljiv efekat jer pretraga duplikata dominira vremenom. Tehnika 3 dodatno smanjuje vrijeme za 16% i memoriju za 25% u odnosu na tehniku 2 uklanjanjem LINQ alokacija. McCabe je porastao s 18 na 26 jer su lambde i LINQ upiti zamijenjeni eksplicitnim petljama i uslovima (`for`, `if`, `&&`, `||`), koje alat broji kao dodatne grane, a tehnika 2 ne dodaje nove grane pa V(G) ostaje 20. Indeks održavanja pada s 37 na 33 jer je kod duži (147 linija prema 111) i manje deklarativan, što potvrđuje da je tuning nauštrb čitljivosti i da je to cijena koju refaktoring u sljedećoj fazi treba djelimično vratiti.

---

## 4. Refaktoring

**Finalni Git commit hash (nakon refaktoringa):** `[unijeti hash]`

### 4.1. Pregled refaktoring koraka po checklisti

| Redni br. | Naziv refaktoring tehnike     | Stavka iz checkliste (Predavanje 8-1) | Kratki opis promjene u kodu                      |
| :-------: | :---------------------------- | :------------------------------------ | :----------------------------------------------- |
|  **1.**   | `[npr. Extract Method]`       | `[npr. Stavka 4 - Preduga metoda]`    | `[Izdvojen blok za validaciju u zasebnu metodu]` |
|  **2.**   | `[npr. Replace Magic Number]` | `[npr. Stavka 12 - Magični brojevi]`  | `[Uvedene konstante za koeficijente]`            |
|  **3.**   | `[...]`                       | `[...]`                               | `[...]`                                          |

### 4.2. Poređenje metrika (Poslije tuninga vs. Poslije refaktoringa)

| Metrika (Code Metrics)                | Poslije Code Tuninga (Faza 3) | Poslije Refaktoringa (Faza 4) | Promjena ($\Delta$) |
| :------------------------------------ | :---------------------------: | :---------------------------: | :-----------------: |
| **Ciklomatska kompleksnost ($V(G)$)** |           `[broj]`            |           `[broj]`            |     `[npr. -4]`     |
| **Broj linija koda (LOC)**            |           `[broj]`            |           `[broj]`            |    `[npr. -12]`     |
| **Indeks održavanja (MI)**            |           `[broj]`            |           `[broj]`            |    `[npr. +15]`     |

**Screenshot finalnog stanja Code Metrics alata:**
`(slika)`

### 4.3. Zaključak o refaktoringu

**Kratka analiza (maksimalno 3 rečenice):** `[Kako je refaktoring utjecao na čitljivost i metrike?]`
