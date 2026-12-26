using ezZkvi.Models;
using ezZkvi.Projekat2;
using ezZkvi.ViewModels;

namespace ezZkvi.Tests.Projekat2
{
    // Regresioni testovi: tuning i refaktoring ne smiju promijeniti ponasanje.
    // Svaka verzija se poredi sa baseline metodom na 2000 nasumicnih, ali ponovljivih ulaza.
    [TestClass]
    public class SpasiOdgovoreTuningTests
    {
        private static readonly DateTime Pocetak = new(2026, 12, 20, 10, 0, 0, DateTimeKind.Utc);

        private delegate IshodSpasavanja Varijanta(
            List<KvizSesija> sesije, List<KvizSesijaPitanje> sveStavke, List<Odgovor> sviOdgovori,
            SimulacijaSubmitViewModel submitModel, string? userId, DateTime sada);

        // Isti seed daje isti ulaz, pa svaka verzija dobija svoju, ali jednaku kopiju podataka.
        private static string Izvrsi(Varijanta varijanta, int seed)
        {
            var rnd = new Random(seed);
            var brojPitanja = rnd.Next(0, 7);
            var stavke = new List<KvizSesijaPitanje>();
            var odgovori = new List<Odgovor>();
            var zakljucanih = rnd.Next(0, brojPitanja + 1);

            for (var i = 1; i <= brojPitanja; i++)
            {
                var stavka = new KvizSesijaPitanje { ID = i, KvizSesijaId = 1, PitanjeId = i, RedniBroj = i };
                if (i <= zakljucanih)
                {
                    if (rnd.Next(2) == 0) stavka.OdgovorId = i * 10 + 1;
                    else stavka.Tacno = -1;
                }
                stavke.Insert(rnd.Next(stavke.Count + 1), stavka);
                stavke.Add(new KvizSesijaPitanje { ID = 100 + i, KvizSesijaId = 2, PitanjeId = i, RedniBroj = i });
                odgovori.Add(new Odgovor { Id = i * 10 + 1, PitanjeId = i, IsTacan = true });
                odgovori.Add(new Odgovor { Id = i * 10 + 2, PitanjeId = i, IsTacan = false });
            }

            var forma = new SimulacijaSubmitViewModel { KvizSesijaId = rnd.Next(20) == 0 ? 99 : 1 };
            var brojOdgovora = rnd.Next(0, 9);
            for (var i = 0; i < brojOdgovora; i++)
            {
                forma.Odgovori.Add(new SimulacijaKorisnickiOdgovorViewModel
                {
                    PitanjeId = rnd.Next(1, 8),
                    OdgovorId = rnd.Next(4) == 0 ? null : rnd.Next(1, 8) * 10 + rnd.Next(1, 4)
                });
                // vecina odgovora pripada svom pitanju
                var zadnji = forma.Odgovori[^1];
                if (zadnji.OdgovorId.HasValue && rnd.Next(3) > 0)
                    zadnji.OdgovorId = zadnji.PitanjeId * 10 + rnd.Next(1, 3);
            }

            var sesije = new List<KvizSesija>
            {
                new() { ID = 1, StudentId = "s", Status = StatusSesije.U_TOKU, DatumPocetka = Pocetak, VremenskoOgranicenje = 3 }
            };
            var sada = Pocetak.AddMinutes(rnd.Next(15) == 0 ? 3 : 1);

            var ishod = varijanta(sesije, stavke, odgovori, forma, "s", sada);

            return ishod + "|" + string.Join(";", stavke.Select(s => $"{s.ID}:{s.OdgovorId}:{s.Tacno}:{s.BrojBodova}"));
        }

        private static void UporediSaBaseline(Varijanta varijanta)
        {
            for (var seed = 0; seed < 2000; seed++)
            {
                Assert.AreEqual(Izvrsi(SpasiOdgovoreAnaliza.SpasiOdgovoreIzForme0, seed), Izvrsi(varijanta, seed), $"seed {seed}");
            }
        }

        // Regresija: SpasiOdgovoreIzForme1 daje isti ishod kao baseline na 2000 ulaza
        [TestMethod]
        public void SpasiOdgovoreIzForme1_IstoKaoBaseline() => UporediSaBaseline(SpasiOdgovoreTuning.SpasiOdgovoreIzForme1);

        // Regresija: SpasiOdgovoreIzForme2 daje isti ishod kao baseline na 2000 ulaza
        [TestMethod]
        public void SpasiOdgovoreIzForme2_IstoKaoBaseline() => UporediSaBaseline(SpasiOdgovoreTuning.SpasiOdgovoreIzForme2);

        // Regresija: SpasiOdgovoreIzForme3 daje isti ishod kao baseline na 2000 ulaza
        [TestMethod]
        public void SpasiOdgovoreIzForme3_IstoKaoBaseline() => UporediSaBaseline(SpasiOdgovoreTuning.SpasiOdgovoreIzForme3);

        // Regresija: SpasiOdgovoreIzForme4 daje isti ishod kao baseline na 2000 ulaza
        [TestMethod]
        public void SpasiOdgovoreIzForme4_IstoKaoBaseline() => UporediSaBaseline(SpasiOdgovoreTuning.SpasiOdgovoreIzForme4);
    }
}
