using ezZkvi.Models;
using ezZkvi.Projekat2;
using ezZkvi.ViewModels;

namespace ezZkvi.Tests.Projekat2
{
    // White-box testovi za FinishSimulationAnaliza.FinishSimulation0.
    // Brojevi čvorova i putanja (P1–P10) odgovaraju kontrolnom grafu iz izvještaja (DinoTahirovic.md, sekcija 1).
    [TestClass]
    public class FinishSimulationWhiteBoxTests
    {
        private static readonly DateTime Pocetak = new(2026, 12, 20, 10, 0, 0, DateTimeKind.Utc);

        private enum Stanje { Tacno, Netacno, BezOdgovora }

        // Početno stanje: sesija 1 studenta "student-1" na predmetu 7, u toku, ograničenje 10 minuta, sada = početak + 4 min.
        // Pitanje n ima tačan odgovor Id = n * 10 + 1 i netačan Id = n * 10 + 2.
        private sealed class Podaci
        {
            public KvizSesija Sesija { get; }
            public List<KvizSesija> Sesije { get; }
            public List<KvizSesijaPitanje> Stavke { get; } = new();
            public List<Odgovor> Odgovori { get; } = new();
            public List<StudentStatistika> Statistike { get; } = new();
            public int KvizSesijaId { get; set; } = 1;
            public string? UserId { get; set; } = "student-1";
            public DateTime Sada { get; set; } = Pocetak.AddMinutes(4);

            public Podaci()
            {
                Sesija = new KvizSesija
                {
                    ID = 1, StudentId = "student-1", PredmetId = 7,
                    Status = StatusSesije.U_TOKU, DatumPocetka = Pocetak, VremenskoOgranicenje = 10
                };
                Sesije = new List<KvizSesija> { Sesija };
            }

            public KvizSesijaPitanje DodajPitanje(
                int n,
                Stanje stanje,
                int? redniBroj = null,
                bool saPitanjem = true,
                bool saOdgovorima = true,
                bool imaTacanOdgovor = true,
                int kvizSesijaId = 1)
            {
                var pitanje = new Pitanje { Id = n, TekstPitanja = $"Pitanje {n}" };
                var tacan = new Odgovor { Id = n * 10 + 1, PitanjeId = n, Tekst = $"Tačno {n}", IsTacan = imaTacanOdgovor };
                var netacan = new Odgovor { Id = n * 10 + 2, PitanjeId = n, Tekst = $"Netačno {n}", IsTacan = false };

                if (saOdgovorima)
                {
                    Odgovori.Add(tacan);
                    Odgovori.Add(netacan);
                }

                var stavka = new KvizSesijaPitanje
                {
                    ID = Stavke.Count + 1,
                    KvizSesijaId = kvizSesijaId,
                    PitanjeId = n,
                    Pitanje = saPitanjem ? pitanje : null,
                    RedniBroj = redniBroj ?? n
                };

                if (stanje == Stanje.Tacno)
                {
                    stavka.OdgovorId = tacan.Id; stavka.Odgovor = tacan; stavka.Tacno = 1; stavka.BrojBodova = 0.1;
                }
                else if (stanje == Stanje.Netacno)
                {
                    stavka.OdgovorId = netacan.Id; stavka.Odgovor = netacan; stavka.Tacno = 0; stavka.BrojBodova = -0.03;
                }

                Stavke.Add(stavka);
                return stavka;
            }

            public SimulacijaRezultatViewModel? Pokreni() =>
                FinishSimulationAnaliza.FinishSimulation0(KvizSesijaId, UserId, Sesije, Stavke, Odgovori, Statistike, Sada);

            public void ProvjeriDaSesijaNijePromijenjena()
            {
                Assert.AreEqual(StatusSesije.U_TOKU, Sesija.Status);
                Assert.AreEqual(0, Sesija.BrojTacnih);
                Assert.AreEqual(0, Sesija.Procenat);
                Assert.AreEqual(default(DateTime), Sesija.DatumZavrsetka);
                Assert.AreEqual(0, Statistike.Count);
            }
        }

        // ---------------------------------------------------------------------
        // Path coverage – bazni skup nezavisnih putanja (P9 i P10 su neizvodljive)
        // ---------------------------------------------------------------------

        // White-box: Path + Statement coverage | normalan slučaj: 1 tačno odgovoreno pitanje, vrijeme nije isteklo | putanja P1
        [TestMethod]
        public void Path_P1_JednoTacnoPitanje_ZavrsavaSesijuIUpisujeStatistiku()
        {
            var p = new Podaci();
            p.DodajPitanje(1, Stanje.Tacno);

            var r = p.Pokreni();

            Assert.IsNotNull(r);
            Assert.AreEqual(1, r.UkupnoPitanja);
            Assert.AreEqual(1, r.TacnihOdgovora);
            Assert.AreEqual(0, r.NetacnihOdgovora);
            Assert.AreEqual(0, r.Neodgovorenih);
            Assert.AreEqual(0.1, r.OsvojeniPoeni, 1e-9);
            Assert.AreEqual(0.1, r.MaksimalniPoeni, 1e-9);
            Assert.AreEqual(100, r.Procenat);
            Assert.AreEqual(240, r.UtrosenoSekundi);

            var stavka = r.Pregled.Single();
            Assert.AreEqual("Pitanje 1", stavka.TekstPitanja);
            Assert.AreEqual("Tačno 1", stavka.KorisnickiOdgovor);
            Assert.AreEqual("Tačno 1", stavka.TacanOdgovor);
            Assert.IsTrue(stavka.JeTacno);
            Assert.IsTrue(stavka.JeOdgovoreno);
            Assert.IsFalse(stavka.JePreskoceno);

            Assert.AreEqual(StatusSesije.ZAVRSEN, p.Sesija.Status);
            Assert.AreEqual(1, p.Sesija.BrojTacnih);
            Assert.AreEqual(100, p.Sesija.Procenat);
            Assert.AreEqual(p.Sada, p.Sesija.DatumZavrsetka);

            var statistika = p.Statistike.Single();
            Assert.AreEqual("student-1", statistika.KorisnikId);
            Assert.AreEqual(7, statistika.PredmetId);
            Assert.AreEqual(1, statistika.BrojKvizova);
            Assert.AreEqual(1, statistika.UkupnoPitanja);
            Assert.AreEqual(1, statistika.TacniOdgovori);
        }

        // White-box: Path + MCDC | čvor 2 (sesija == null) tačan; uslov ID == kvizSesijaId netačan, StudentId == userId tačan | putanja P2
        [TestMethod]
        public void Path_P2_PogresanIdSesije_VracaNull()
        {
            var p = new Podaci();
            p.DodajPitanje(1, Stanje.Tacno);
            p.KvizSesijaId = 99;

            Assert.IsNull(p.Pokreni());
            p.ProvjeriDaSesijaNijePromijenjena();
        }

        // White-box: Path + Loop coverage | čvor 5 (stavke.Count == 0) tačan; 0 prolaza kroz petlju nije izvodljivo (P10) jer metoda prije petlje vraća null | putanja P3
        [TestMethod]
        public void Path_P3_SesijaBezStavki_VracaNull()
        {
            var p = new Podaci();

            Assert.IsNull(p.Pokreni());
            p.ProvjeriDaSesijaNijePromijenjena();
        }

        // White-box: Path coverage | čvor 9 (ponudjeni == null) tačan i čvor 14 (tačan odgovor ne postoji) tačan: pitanje nema nijedan ponuđeni odgovor | putanja P4
        [TestMethod]
        public void Path_P4_PitanjeBezPonudjenihOdgovora_NijeDefinisanTacanOdgovor()
        {
            var p = new Podaci();
            p.DodajPitanje(1, Stanje.BezOdgovora, saOdgovorima: false);

            var stavka = p.Pokreni()!.Pregled.Single();

            Assert.AreEqual("Nije definisan tačan odgovor", stavka.TacanOdgovor);
            Assert.IsNull(stavka.KorisnickiOdgovor);
            Assert.IsFalse(stavka.JeOdgovoreno);
            Assert.IsTrue(stavka.JePreskoceno);
        }

        // White-box: Path coverage | čvor 11 (Pitanje?.TekstPitanja == null) tačan: stavka nema učitano pitanje | putanja P5
        [TestMethod]
        public void Path_P5_StavkaBezPitanja_NepoznatoPitanje()
        {
            var p = new Podaci();
            p.DodajPitanje(1, Stanje.Tacno, saPitanjem: false);

            var stavka = p.Pokreni()!.Pregled.Single();

            Assert.AreEqual("Nepoznato pitanje", stavka.TekstPitanja);
            Assert.AreEqual("Tačno 1", stavka.TacanOdgovor);
        }

        // White-box: Path coverage | čvor 9 netačan (odgovori postoje), čvor 14 tačan: nijedan ponuđeni odgovor nije označen kao tačan | putanja P6
        [TestMethod]
        public void Path_P6_NijedanOdgovorNijeTacan_NijeDefinisanTacanOdgovor()
        {
            var p = new Podaci();
            p.DodajPitanje(1, Stanje.Netacno, imaTacanOdgovor: false);

            var r = p.Pokreni()!;
            var stavka = r.Pregled.Single();

            Assert.AreEqual("Nije definisan tačan odgovor", stavka.TacanOdgovor);
            Assert.AreEqual("Netačno 1", stavka.KorisnickiOdgovor);
            Assert.AreEqual(1, r.NetacnihOdgovora);
        }

        // White-box: Path coverage | čvor 22 (vrijemeIsteklo) tačan: predaja nakon isteka vremena | putanja P7
        [TestMethod]
        public void Path_P7_VrijemeIsteklo_StatusIstekaoIUtrosenoVrijemeOgraniceno()
        {
            var p = new Podaci();
            p.DodajPitanje(1, Stanje.Tacno);
            p.Sada = Pocetak.AddMinutes(12);

            var r = p.Pokreni()!;

            Assert.AreEqual(StatusSesije.ISTEKAO, p.Sesija.Status);
            Assert.AreEqual(600, r.UtrosenoSekundi);
            Assert.AreEqual(1, p.Statistike.Single().BrojKvizova);
        }

        // White-box: Path + MCDC | čvor 21 (!vecObradjena) netačan; uslov Status == ZAVRSEN tačan, Status == ISTEKAO netačan | putanja P8
        [TestMethod]
        public void Path_P8_SesijaVecZavrsena_RezultatBezIzmjenaSesije()
        {
            var p = new Podaci();
            p.DodajPitanje(1, Stanje.Tacno);
            p.Sesija.Status = StatusSesije.ZAVRSEN;
            var raniji = new DateTime(2026, 12, 19, 9, 0, 0, DateTimeKind.Utc);
            p.Sesija.DatumZavrsetka = raniji;

            var r = p.Pokreni()!;

            Assert.AreEqual(100, r.Procenat);
            Assert.AreEqual(StatusSesije.ZAVRSEN, p.Sesija.Status);
            Assert.AreEqual(0, p.Sesija.BrojTacnih);
            Assert.AreEqual(raniji, p.Sesija.DatumZavrsetka);
            Assert.AreEqual(0, p.Statistike.Count);
        }

        // ---------------------------------------------------------------------
        // Statement coverage – minimalni skup: P2, P3, P1 i ovaj test pokrivaju sve izvodljive iskaze
        // (jedini nepokriven iskaz je "? 0" u čvoru 19, neizvodljiva putanja P9)
        // ---------------------------------------------------------------------

        // White-box: Statement coverage | u jednom pozivu: čvorovi 10, 12 i 15 (pitanje bez odgovora i bez učitanog pitanja) i 23 (isteklo vrijeme)
        [TestMethod]
        public void Statement_PitanjeBezOdgovoraIBezTekstaNakonIsteka_IzvrsavaPreostaleIskaze()
        {
            var p = new Podaci();
            p.DodajPitanje(1, Stanje.Tacno);
            p.DodajPitanje(2, Stanje.BezOdgovora, saPitanjem: false, saOdgovorima: false);
            p.Sada = Pocetak.AddMinutes(10);

            var r = p.Pokreni()!;

            Assert.AreEqual("Nepoznato pitanje", r.Pregled[1].TekstPitanja);
            Assert.AreEqual("Nije definisan tačan odgovor", r.Pregled[1].TacanOdgovor);
            Assert.AreEqual(StatusSesije.ISTEKAO, p.Sesija.Status);
        }

        // ---------------------------------------------------------------------
        // Branch (decision) coverage – granične vrijednosti odluke u čvoru 22 (sada >= deadline)
        // ---------------------------------------------------------------------

        // White-box: Branch coverage | čvor 22, granica: sada == deadline daje tačan ishod (>=) | putanja P7
        [TestMethod]
        public void Branch_TacnoNaIstekuVremena_StatusIstekao()
        {
            var p = new Podaci();
            p.DodajPitanje(1, Stanje.Tacno);
            p.Sada = Pocetak.AddMinutes(10);

            p.Pokreni();

            Assert.AreEqual(StatusSesije.ISTEKAO, p.Sesija.Status);
        }

        // White-box: Branch coverage | čvor 22, granica: sekundu prije isteka daje netačan ishod | putanja P1
        [TestMethod]
        public void Branch_SekundaPrijeIsteka_StatusZavrsen()
        {
            var p = new Podaci();
            p.DodajPitanje(1, Stanje.Tacno);
            p.Sada = Pocetak.AddMinutes(10).AddSeconds(-1);

            var r = p.Pokreni()!;

            Assert.AreEqual(StatusSesije.ZAVRSEN, p.Sesija.Status);
            Assert.AreEqual(599, r.UtrosenoSekundi);
        }

        // ---------------------------------------------------------------------
        // Condition / MCDC coverage
        // ---------------------------------------------------------------------

        // White-box: MCDC | uslov pronalaska sesije (ID == kvizSesijaId && StudentId == userId): ID tačan, StudentId netačan → sesija se ne nalazi | putanja P2
        [TestMethod]
        public void MCDC_SesijaDrugogStudenta_VracaNull()
        {
            var p = new Podaci();
            p.DodajPitanje(1, Stanje.Tacno);
            p.UserId = "drugi-student";

            Assert.IsNull(p.Pokreni());
            p.ProvjeriDaSesijaNijePromijenjena();
        }

        // White-box: Condition coverage | uslov StudentId == userId netačan jer korisnik nije prijavljen (userId == null) | putanja P2
        [TestMethod]
        public void Condition_NeprijavljenKorisnik_VracaNull()
        {
            var p = new Podaci();
            p.DodajPitanje(1, Stanje.Tacno);
            p.UserId = null;

            Assert.IsNull(p.Pokreni());
            p.ProvjeriDaSesijaNijePromijenjena();
        }

        // White-box: MCDC | uslov netačnog odgovora (OdgovorId.HasValue && Tacno == 0) = (T, T) → broji se kao netačan
        [TestMethod]
        public void MCDC_OdgovorenoNetacno_BrojiSeKaoNetacno()
        {
            var p = new Podaci();
            p.DodajPitanje(1, Stanje.Netacno);

            var r = p.Pokreni()!;

            Assert.AreEqual(1, r.NetacnihOdgovora);
            Assert.AreEqual(0, r.Neodgovorenih);
            Assert.AreEqual(0, r.TacnihOdgovora);
        }

        // White-box: MCDC | uslov netačnog odgovora = (F, T): nema odgovora, Tacno == 0 → ne broji se kao netačan nego kao neodgovoreno
        [TestMethod]
        public void MCDC_Neodgovoreno_NeBrojiSeKaoNetacno()
        {
            var p = new Podaci();
            p.DodajPitanje(1, Stanje.BezOdgovora);

            var r = p.Pokreni()!;

            Assert.AreEqual(0, r.NetacnihOdgovora);
            Assert.AreEqual(1, r.Neodgovorenih);
            Assert.IsTrue(r.Pregled.Single().JePreskoceno);
        }

        // White-box: MCDC | uslov netačnog odgovora = (T, F): odgovoreno tačno (Tacno == 1) → ne broji se kao netačan
        [TestMethod]
        public void MCDC_OdgovorenoTacno_NeBrojiSeKaoNetacno()
        {
            var p = new Podaci();
            p.DodajPitanje(1, Stanje.Tacno);

            var r = p.Pokreni()!;

            Assert.AreEqual(0, r.NetacnihOdgovora);
            Assert.AreEqual(1, r.TacnihOdgovora);
        }

        // White-box: MCDC | uslov vecObradjena (Status == ZAVRSEN || Status == ISTEKAO) = (F, T): sesija je već istekla → nema izmjena | putanja P8
        [TestMethod]
        public void MCDC_SesijaVecIstekla_NemaIzmjenaSesije()
        {
            var p = new Podaci();
            p.DodajPitanje(1, Stanje.Tacno);
            p.Sesija.Status = StatusSesije.ISTEKAO;

            p.Pokreni();

            Assert.AreEqual(StatusSesije.ISTEKAO, p.Sesija.Status);
            Assert.AreEqual(0, p.Sesija.BrojTacnih);
            Assert.AreEqual(0, p.Statistike.Count);
        }

        // ---------------------------------------------------------------------
        // Loop coverage – foreach kroz stavke (čvor 8); n = 5 je sistemski broj pitanja u kvizu
        // 0 prolaza: neizvodljivo (P10), pokriveno testom Path_P3; 1 prolaz: Path_P1
        // ---------------------------------------------------------------------

        private static SimulacijaRezultatViewModel PokreniSaBrojemPitanja(int broj)
        {
            var p = new Podaci();
            for (var i = 1; i <= broj; i++)
            {
                p.DodajPitanje(i, Stanje.Tacno);
            }

            var r = p.Pokreni()!;
            Assert.AreEqual(broj, r.UkupnoPitanja);
            Assert.AreEqual(broj, r.Pregled.Count);
            Assert.AreEqual(broj, r.TacnihOdgovora);
            Assert.AreEqual(100, r.Procenat);
            Assert.AreEqual(Math.Round(broj * 0.1, 2), r.OsvojeniPoeni, 1e-9);
            return r;
        }

        // White-box: Loop coverage | 2 prolaza kroz petlju
        [TestMethod]
        public void Loop_DvaProlaza()
        {
            var r = PokreniSaBrojemPitanja(2);
            Assert.AreEqual("Pitanje 2", r.Pregled[1].TekstPitanja);
        }

        // White-box: Loop coverage | n − 1 = 4 prolaza kroz petlju
        [TestMethod]
        public void Loop_CetiriProlaza_NManjeJedan()
        {
            PokreniSaBrojemPitanja(4);
        }

        // White-box: Loop coverage | n = 5 prolaza kroz petlju (standardna veličina kviza)
        [TestMethod]
        public void Loop_PetProlaza_N()
        {
            PokreniSaBrojemPitanja(5);
        }

        // White-box: Loop coverage | n + 1 = 6 prolaza kroz petlju
        [TestMethod]
        public void Loop_SestProlaza_NPlusJedan()
        {
            PokreniSaBrojemPitanja(6);
        }

        // White-box: Loop coverage | veliki broj prolaza (100) – provjera da se zbir poena ispravno zaokružuje
        [TestMethod]
        public void Loop_StoProlaza_VelikiBroj()
        {
            var r = PokreniSaBrojemPitanja(100);
            Assert.AreEqual(10.0, r.MaksimalniPoeni, 1e-9);
        }

        // ---------------------------------------------------------------------
        // Data flow coverage – putevi od definicije do upotrebe varijabli
        // ---------------------------------------------------------------------

        // White-box: Data flow | ostvareniPoeni (def čvor 18: Math.Max(0, ...)) → upotreba u procenat i rezultat: negativan zbir se ograničava na 0
        [TestMethod]
        public void DataFlow_SviOdgovoriNetacni_PoeniOgraniceniNaNulu()
        {
            var p = new Podaci();
            for (var i = 1; i <= 3; i++)
            {
                p.DodajPitanje(i, Stanje.Netacno);
            }

            var r = p.Pokreni()!;

            Assert.AreEqual(0.0, r.OsvojeniPoeni, 1e-9);
            Assert.AreEqual(0, r.Procenat);
            Assert.AreEqual(0, p.Sesija.Procenat);
            Assert.AreEqual(-0.03, r.Pregled[0].OsvojeniPoeni, 1e-9);
        }

        // White-box: Data flow | tacno, procenat i ukupno (def čvor 18) → upotrebe u rezultatu, sesiji (čvor 25) i statistici studenta
        [TestMethod]
        public void DataFlow_MijesaniOdgovori_IsteVrijednostiURezultatuSesijiIStatistici()
        {
            var p = new Podaci();
            p.DodajPitanje(1, Stanje.Tacno);
            p.DodajPitanje(2, Stanje.Netacno);
            p.DodajPitanje(3, Stanje.BezOdgovora);

            var r = p.Pokreni()!;

            Assert.AreEqual(0.07, r.OsvojeniPoeni, 1e-9);
            Assert.AreEqual(0.3, r.MaksimalniPoeni, 1e-9);
            Assert.AreEqual(23, r.Procenat);
            Assert.AreEqual(1, r.TacnihOdgovora);
            Assert.AreEqual(1, r.NetacnihOdgovora);
            Assert.AreEqual(1, r.Neodgovorenih);
            Assert.AreEqual(r.Procenat, p.Sesija.Procenat);
            Assert.AreEqual(r.TacnihOdgovora, p.Sesija.BrojTacnih);
            Assert.AreEqual(3, p.Statistike.Single().UkupnoPitanja);
            Assert.AreEqual(1, p.Statistike.Single().TacniOdgovori);
        }

        // White-box: Data flow | stavke (def čvor 4: Where + OrderBy) → upotreba u petlji: pregled ide po rednom broju, ne po redoslijedu u listi
        [TestMethod]
        public void DataFlow_StavkeNisuSortirane_PregledPoRednomBroju()
        {
            var p = new Podaci();
            p.DodajPitanje(3, Stanje.Tacno, redniBroj: 3);
            p.DodajPitanje(1, Stanje.Tacno, redniBroj: 1);
            p.DodajPitanje(2, Stanje.Tacno, redniBroj: 2);

            var r = p.Pokreni()!;

            CollectionAssert.AreEqual(
                new[] { "Pitanje 1", "Pitanje 2", "Pitanje 3" },
                r.Pregled.Select(x => x.TekstPitanja).ToArray());
        }

        // White-box: Data flow | stavke (def čvor 4, filter KvizSesijaId) → stavke druge sesije ne ulaze u ukupno ni u pregled
        [TestMethod]
        public void DataFlow_StavkeDrugeSesije_SeIgnorisu()
        {
            var p = new Podaci();
            p.DodajPitanje(1, Stanje.Tacno);
            p.DodajPitanje(2, Stanje.Netacno, kvizSesijaId: 2);

            var r = p.Pokreni()!;

            Assert.AreEqual(1, r.UkupnoPitanja);
            Assert.AreEqual(0, r.NetacnihOdgovora);
            Assert.AreEqual(100, r.Procenat);
        }

        // White-box: Data flow | odgovoriPoPitanju (def čvor 7, filter pitanjeIds) → tačan odgovor drugog pitanja ne smije postati tačan odgovor ovog pitanja
        [TestMethod]
        public void DataFlow_TacanOdgovorDrugogPitanja_NeUlaziUPregled()
        {
            var p = new Podaci();
            p.DodajPitanje(1, Stanje.BezOdgovora, saOdgovorima: false);
            p.Odgovori.Add(new Odgovor { Id = 991, PitanjeId = 99, Tekst = "Tačno 99", IsTacan = true });

            var r = p.Pokreni()!;

            Assert.AreEqual("Nije definisan tačan odgovor", r.Pregled.Single().TacanOdgovor);
        }

        // White-box: Data flow | statistika studenta (postojeći zapis) → uvećava se postojeći, ne dodaje se novi
        [TestMethod]
        public void DataFlow_PostojecaStatistika_SeUvecava()
        {
            var p = new Podaci();
            p.DodajPitanje(1, Stanje.Tacno);
            p.DodajPitanje(2, Stanje.Netacno);
            p.Statistike.Add(new StudentStatistika
            {
                KorisnikId = "student-1", PredmetId = 7, BrojKvizova = 2, UkupnoPitanja = 10, TacniOdgovori = 6
            });

            p.Pokreni();

            var statistika = p.Statistike.Single();
            Assert.AreEqual(3, statistika.BrojKvizova);
            Assert.AreEqual(12, statistika.UkupnoPitanja);
            Assert.AreEqual(7, statistika.TacniOdgovori);
        }
    }
}
