using System.Globalization;
using System.Text;
using ezZkvi.Models;
using ezZkvi.Projekat2;
using ezZkvi.ViewModels;

namespace ezZkvi.Tests.Projekat2
{
    // Regresioni testovi (ekvivalencija): code tuning i refaktoring ne smiju promijeniti ponašanje.
    // Svaka verzija se poredi sa FinishSimulation0 na 2000 nasumičnih, ali ponovljivih ulaza (isti seed = isti ulaz).
    // Porede se rezultat (sva polja i cijeli pregled) i sve izmjene nad sesijom i statistikom studenta.
    [TestClass]
    public class FinishSimulationTuningTests
    {
        private const int BrojUlaza = 2000;
        private static readonly DateTime Pocetak = new(2026, 12, 20, 10, 0, 0, DateTimeKind.Utc);

        private delegate SimulacijaRezultatViewModel? Varijanta(
            int kvizSesijaId, string? userId, List<KvizSesija> kvizSesije, List<KvizSesijaPitanje> kvizSesijaPitanja,
            List<Odgovor> odgovori, List<StudentStatistika> studentStatistike, DateTime sada);

        private static string Izvrsi(Varijanta varijanta, int seed)
        {
            var rnd = new Random(seed);
            var statusi = new[] { StatusSesije.U_TOKU, StatusSesije.U_TOKU, StatusSesije.U_TOKU, StatusSesije.ZAVRSEN, StatusSesije.ISTEKAO };

            var sesija = new KvizSesija
            {
                ID = 1, StudentId = "s", PredmetId = rnd.Next(6) == 0 ? null : 7,
                Status = statusi[rnd.Next(statusi.Length)], DatumPocetka = Pocetak, VremenskoOgranicenje = rnd.Next(1, 15)
            };
            var drugaSesija = new KvizSesija
            {
                ID = 2, StudentId = "s", PredmetId = 7, Status = StatusSesije.U_TOKU, DatumPocetka = Pocetak, VremenskoOgranicenje = 10
            };
            var sesije = rnd.Next(2) == 0 ? new List<KvizSesija> { sesija, drugaSesija } : new List<KvizSesija> { drugaSesija, sesija };

            var stavke = new List<KvizSesijaPitanje>();
            var odgovori = new List<Odgovor>();
            var brojPitanja = rnd.Next(0, 8);

            for (var i = 1; i <= brojPitanja; i++)
            {
                var ponudjeni = new List<Odgovor>();
                var brojOdgovora = rnd.Next(0, 4);
                for (var j = 1; j <= brojOdgovora; j++)
                {
                    ponudjeni.Add(new Odgovor { Id = i * 10 + j, PitanjeId = i, Tekst = $"O{i}.{j}", IsTacan = rnd.Next(3) == 0 });
                }

                var stavka = new KvizSesijaPitanje
                {
                    ID = i, KvizSesijaId = 1, PitanjeId = i, RedniBroj = rnd.Next(1, 6),
                    Pitanje = rnd.Next(6) == 0 ? null : new Pitanje { Id = i, TekstPitanja = $"Pitanje {i}" }
                };

                var stanje = rnd.Next(4);
                if (stanje < 2 && ponudjeni.Count > 0)
                {
                    var izabran = ponudjeni[rnd.Next(ponudjeni.Count)];
                    stavka.OdgovorId = izabran.Id;
                    stavka.Odgovor = izabran;
                    stavka.Tacno = izabran.IsTacan ? 1 : 0;
                    stavka.BrojBodova = izabran.IsTacan ? 0.1 : -0.03;
                }
                else if (stanje == 2)
                {
                    stavka.Tacno = -1; // preskočeno pitanje
                }

                if (rnd.Next(10) == 0)
                {
                    stavka.BrojBodova = Math.Round(rnd.NextDouble() - 0.5, 3); // neuobičajeni bodovi radi zaokruživanja
                }

                stavke.Insert(rnd.Next(stavke.Count + 1), stavka);
                foreach (var odgovor in ponudjeni)
                {
                    odgovori.Insert(rnd.Next(odgovori.Count + 1), odgovor);
                }
            }

            // stavke druge sesije i odgovori pitanja koja nisu u sesiji
            var brojTudjih = rnd.Next(0, 4);
            for (var i = 0; i < brojTudjih; i++)
            {
                stavke.Insert(rnd.Next(stavke.Count + 1), new KvizSesijaPitanje
                {
                    ID = 100 + i, KvizSesijaId = 2, PitanjeId = 50 + i, RedniBroj = i, Tacno = 1, BrojBodova = 0.1, OdgovorId = 501
                });
                odgovori.Insert(rnd.Next(odgovori.Count + 1), new Odgovor { Id = 500 + i, PitanjeId = 50 + i, Tekst = "Tuđi", IsTacan = true });
            }

            var statistike = new List<StudentStatistika>();
            if (rnd.Next(2) == 0)
            {
                statistike.Add(new StudentStatistika { KorisnikId = "s", PredmetId = 7, BrojKvizova = 3, UkupnoPitanja = 15, TacniOdgovori = 9 });
            }

            var kvizSesijaId = rnd.Next(15) == 0 ? 99 : 1;
            var userId = rnd.Next(15) == 0 ? "drugi" : rnd.Next(30) == 0 ? null : "s";
            var sada = Pocetak.AddSeconds(rnd.Next(0, 20 * 60));

            var rezultat = varijanta(kvizSesijaId, userId, sesije, stavke, odgovori, statistike, sada);

            return Opisi(rezultat, sesija, statistike);
        }

        private static string Opisi(SimulacijaRezultatViewModel? r, KvizSesija sesija, List<StudentStatistika> statistike)
        {
            var sb = new StringBuilder();
            string D(double x) => x.ToString("R", CultureInfo.InvariantCulture);

            if (r == null)
            {
                sb.Append("null");
            }
            else
            {
                sb.Append($"{r.UkupnoPitanja}|{r.TacnihOdgovora}|{r.NetacnihOdgovora}|{r.Neodgovorenih}|{r.Procenat}|")
                  .Append($"{D(r.OsvojeniPoeni)}|{D(r.MaksimalniPoeni)}|{r.UtrosenoSekundi}");
                foreach (var s in r.Pregled)
                {
                    sb.Append($"#{s.TekstPitanja}|{s.KorisnickiOdgovor}|{s.TacanOdgovor}|{s.JeTacno}|{s.JeOdgovoreno}|{s.JePreskoceno}|{D(s.OsvojeniPoeni)}");
                }
            }

            sb.Append($"@{sesija.Status}|{sesija.BrojTacnih}|{sesija.Procenat}|{sesija.DatumZavrsetka:O}");
            foreach (var s in statistike)
            {
                sb.Append($"|stat:{s.KorisnikId}|{s.PredmetId}|{s.BrojKvizova}|{s.UkupnoPitanja}|{s.TacniOdgovori}");
            }

            return sb.ToString();
        }

        private static void UporediSaBaseline(Varijanta varijanta)
        {
            for (var seed = 0; seed < BrojUlaza; seed++)
            {
                Assert.AreEqual(Izvrsi(FinishSimulationAnaliza.FinishSimulation0, seed), Izvrsi(varijanta, seed), $"seed {seed}");
            }
        }

        // Regresija: generator ulaza pokriva sve bazne putanje (null rezultat, isteklo vrijeme, već završena sesija, prazan i pun pregled)
        [TestMethod]
        public void Generator_PokrivaSveIshode()
        {
            var ishodi = Enumerable.Range(0, BrojUlaza).Select(seed => Izvrsi(FinishSimulationAnaliza.FinishSimulation0, seed)).ToList();

            Assert.IsTrue(ishodi.Any(x => x.StartsWith("null")));
            Assert.IsTrue(ishodi.Any(x => x.Contains("@ISTEKAO")));
            Assert.IsTrue(ishodi.Any(x => x.Contains("Nepoznato pitanje")));
            Assert.IsTrue(ishodi.Any(x => x.Contains("Nije definisan tačan odgovor")));
            Assert.IsTrue(ishodi.Any(x => !x.StartsWith("null") && x.Contains("@ZAVRSEN")));
        }

        // Regresija: FinishSimulation1 (lookup tabela tačnih odgovora) daje isti rezultat i iste izmjene kao baseline na 2000 ulaza
        [TestMethod]
        public void FinishSimulation1_IstoKaoBaseline() => UporediSaBaseline(FinishSimulationTuning.FinishSimulation1);

        // Regresija: FinishSimulation2 (HashSet) daje isti rezultat i iste izmjene kao baseline na 2000 ulaza
        [TestMethod]
        public void FinishSimulation2_IstoKaoBaseline() => UporediSaBaseline(FinishSimulationTuning.FinishSimulation2);

        // Regresija: FinishSimulation3 (jamming) daje isti rezultat i iste izmjene kao baseline na 2000 ulaza
        [TestMethod]
        public void FinishSimulation3_IstoKaoBaseline() => UporediSaBaseline(FinishSimulationTuning.FinishSimulation3);

        // Refaktorisana verzija prima liste kroz jedan objekat (SimulacijaPodaci), pa se poziva preko adaptera
        private static SimulacijaRezultatViewModel? FinishSimulation4Adapter(
            int kvizSesijaId, string? userId, List<KvizSesija> kvizSesije, List<KvizSesijaPitanje> kvizSesijaPitanja,
            List<Odgovor> odgovori, List<StudentStatistika> studentStatistike, DateTime sada) =>
            FinishSimulationRefaktoring.FinishSimulation4(kvizSesijaId, userId, new SimulacijaPodaci
            {
                KvizSesije = kvizSesije,
                KvizSesijaPitanja = kvizSesijaPitanja,
                Odgovori = odgovori,
                StudentStatistike = studentStatistike
            }, sada);

        // Regresija: FinishSimulation4 (refaktoring) daje isti rezultat i iste izmjene kao baseline na 2000 ulaza
        [TestMethod]
        public void FinishSimulation4_IstoKaoBaseline() => UporediSaBaseline(FinishSimulation4Adapter);
    }
}
