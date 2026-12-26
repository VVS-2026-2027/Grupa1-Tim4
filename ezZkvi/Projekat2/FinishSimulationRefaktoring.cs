using ezZkvi.Models;
using ezZkvi.ViewModels;

namespace ezZkvi.Projekat2
{
    // Izvori podataka koje metoda čita i mijenja (zamjena za tabele iz baze).
    // Refaktoring: "Pass a whole object rather than specific fields" – umjesto četiri liste kao
    // četiri parametra metoda prima jedan objekat (smell: "A parameter list has too many parameters").
    public sealed class SimulacijaPodaci
    {
        public List<KvizSesija> KvizSesije { get; init; } = new();
        public List<KvizSesijaPitanje> KvizSesijaPitanja { get; init; } = new();
        public List<Odgovor> Odgovori { get; init; } = new();
        public List<StudentStatistika> StudentStatistike { get; init; } = new();
    }

    public static class FinishSimulationRefaktoring
    {
        // Refaktoring: "Replace a magic number with a named constant"
        private const int OznakaTacnog = 1;
        private const int OznakaNetacnog = 0;
        private const int BrojDecimala = 2;
        private const int PunProcenat = 100;
        private const int SekundiUMinuti = 60;
        private const string TekstNepoznatogPitanja = "Nepoznato pitanje";
        private const string TekstBezTacnogOdgovora = "Nije definisan tačan odgovor";

        // =====================================================================
        // FinishSimulation4 - REFAKTORING (polazi od FinishSimulation3)
        // Glavna metoda samo vodi tok: nađi sesiju, učitaj stavke, napravi pregled i
        // statistiku, napravi rezultat i, ako sesija nije završena, završi je.
        // Svaki korak je u zasebnoj, imenovanoj metodi sa jednom odgovornošću.
        // =====================================================================
        public static SimulacijaRezultatViewModel? FinishSimulation4(
            int kvizSesijaId,
            string? userId,
            SimulacijaPodaci podaci,
            DateTime sada)
        {
            var sesija = NadjiSesijuStudenta(podaci.KvizSesije, kvizSesijaId, userId);
            if (sesija == null)
            {
                return null;
            }

            var stavke = UcitajStavkeSesije(podaci.KvizSesijaPitanja, kvizSesijaId);
            if (stavke.Count == 0)
            {
                return null;
            }

            var sesijaVecZavrsena = FinishSimulationAnaliza.JeZavrsenaSesija(sesija.Status);
            var tacniOdgovori = NapraviMapuTacnihOdgovora(podaci.Odgovori, stavke);
            var pregled = new List<SimulacijaPregledOdgovoraViewModel>(stavke.Count);
            var statistika = new StatistikaSesije();

            foreach (var stavka in stavke)
            {
                pregled.Add(NapraviStavkuPregleda(stavka, tacniOdgovori));
                statistika.Dodaj(stavka);
            }

            var rezultat = NapraviRezultat(sesija, statistika, pregled, sada);

            if (!sesijaVecZavrsena)
            {
                ZavrsiSesiju(sesija, rezultat, podaci.StudentStatistike, sada);
            }

            return rezultat;
        }

        // Refaktoring: "Extract a routine" + "Move a complex boolean expression into a well-named boolean function"
        private static KvizSesija? NadjiSesijuStudenta(List<KvizSesija> sesije, int kvizSesijaId, string? userId)
        {
            return sesije.FirstOrDefault(s => JeSesijaStudenta(s, kvizSesijaId, userId));
        }

        private static bool JeSesijaStudenta(KvizSesija sesija, int kvizSesijaId, string? userId)
        {
            return sesija.ID == kvizSesijaId && sesija.StudentId == userId;
        }

        // Refaktoring: "Extract a routine"
        private static List<KvizSesijaPitanje> UcitajStavkeSesije(List<KvizSesijaPitanje> sveStavke, int kvizSesijaId)
        {
            return sveStavke
                .Where(x => x.KvizSesijaId == kvizSesijaId)
                .OrderBy(x => x.RedniBroj)
                .ToList();
        }

        // Refaktoring: "Extract a routine" – lookup tabela iz tuninga 1 i 2 u jednoj metodi
        private static Dictionary<int, Odgovor> NapraviMapuTacnihOdgovora(List<Odgovor> odgovori, List<KvizSesijaPitanje> stavke)
        {
            var pitanjaSesije = new HashSet<int>();
            foreach (var stavka in stavke)
            {
                pitanjaSesije.Add(stavka.PitanjeId);
            }

            var tacniOdgovori = new Dictionary<int, Odgovor>(stavke.Count);
            foreach (var odgovor in odgovori)
            {
                if (odgovor.IsTacan && pitanjaSesije.Contains(odgovor.PitanjeId))
                {
                    tacniOdgovori.TryAdd(odgovor.PitanjeId, odgovor);
                }
            }

            return tacniOdgovori;
        }

        // Refaktoring: "Extract a routine" – tijelo petlje postaje metoda koja pravi jednu stavku pregleda
        private static SimulacijaPregledOdgovoraViewModel NapraviStavkuPregleda(
            KvizSesijaPitanje stavka,
            Dictionary<int, Odgovor> tacniOdgovori)
        {
            tacniOdgovori.TryGetValue(stavka.PitanjeId, out var tacanOdgovor);

            return new SimulacijaPregledOdgovoraViewModel
            {
                TekstPitanja = stavka.Pitanje?.TekstPitanja ?? TekstNepoznatogPitanja,
                KorisnickiOdgovor = stavka.Odgovor?.Tekst,
                TacanOdgovor = tacanOdgovor?.Tekst ?? TekstBezTacnogOdgovora,
                JeTacno = JeTacno(stavka),
                JeOdgovoreno = JeOdgovoreno(stavka),
                JePreskoceno = !JeOdgovoreno(stavka),
                OsvojeniPoeni = stavka.BrojBodova
            };
        }

        // Refaktoring: "Extract a routine" + "Introduce an intermediate variable" (ostvareniPoeni, maksimalniPoeni)
        private static SimulacijaRezultatViewModel NapraviRezultat(
            KvizSesija sesija,
            StatistikaSesije statistika,
            List<SimulacijaPregledOdgovoraViewModel> pregled,
            DateTime sada)
        {
            var ostvareniPoeni = Math.Max(0, Math.Round(statistika.ZbirPoena, BrojDecimala));
            var maksimalniPoeni = Math.Round(statistika.Ukupno * FinishSimulationAnaliza.PoeniZaTacanOdgovor, BrojDecimala);

            return new SimulacijaRezultatViewModel
            {
                UkupnoPitanja = statistika.Ukupno,
                TacnihOdgovora = statistika.Tacno,
                NetacnihOdgovora = statistika.Netacno,
                Neodgovorenih = statistika.Neodgovoreno,
                Procenat = IzracunajProcenat(ostvareniPoeni, maksimalniPoeni),
                OsvojeniPoeni = ostvareniPoeni,
                MaksimalniPoeni = maksimalniPoeni,
                UtrosenoSekundi = FinishSimulationAnaliza.CalculateElapsedSeconds(
                    sesija.DatumPocetka.Ticks,
                    sesija.VremenskoOgranicenje * SekundiUMinuti,
                    sada),
                Pregled = pregled
            };
        }

        // Refaktoring: "Extract a routine" + "Return as soon as you know the answer"
        // Provjera maksimalniPoeni == 0 je zadržana kao zaštita od dijeljenja nulom (iz baseline-a je neizvodljiva, putanja P9).
        private static int IzracunajProcenat(double ostvareniPoeni, double maksimalniPoeni)
        {
            if (maksimalniPoeni == 0)
            {
                return 0;
            }

            return (int)Math.Round(ostvareniPoeni / maksimalniPoeni * PunProcenat);
        }

        // Refaktoring: "Separate query operations from modification operations" – rezultat se računa bez izmjena,
        // a sve izmjene sesije i statistike studenta su ovdje.
        private static void ZavrsiSesiju(
            KvizSesija sesija,
            SimulacijaRezultatViewModel rezultat,
            List<StudentStatistika> studentStatistike,
            DateTime sada)
        {
            sesija.Status = JeVrijemeIsteklo(sesija, sada) ? StatusSesije.ISTEKAO : StatusSesije.ZAVRSEN;
            sesija.BrojTacnih = rezultat.TacnihOdgovora;
            sesija.Procenat = rezultat.Procenat;
            sesija.DatumZavrsetka = sada;

            FinishSimulationAnaliza.AzurirajStudentStatistiku(studentStatistike, sesija, rezultat.UkupnoPitanja, rezultat.TacnihOdgovora);
        }

        // Refaktoring: "Move a complex boolean expression into a well-named boolean function"
        private static bool JeVrijemeIsteklo(KvizSesija sesija, DateTime sada)
        {
            return sada >= sesija.DatumPocetka.AddMinutes(sesija.VremenskoOgranicenje);
        }

        private static bool JeTacno(KvizSesijaPitanje stavka) => stavka.Tacno == OznakaTacnog;

        private static bool JeOdgovoreno(KvizSesijaPitanje stavka) => stavka.OdgovorId.HasValue;

        private static bool JeNetacno(KvizSesijaPitanje stavka) => JeOdgovoreno(stavka) && stavka.Tacno == OznakaNetacnog;

        // Refaktoring: "Replace a traditional record with a data class" – četiri odvojena brojača iz tuninga 3
        // (tacno, netacno, neodgovoreno, zbirPoena) su jedan objekat koji zna kako da doda stavku.
        private sealed class StatistikaSesije
        {
            public int Ukupno { get; private set; }
            public int Tacno { get; private set; }
            public int Netacno { get; private set; }
            public int Neodgovoreno { get; private set; }
            public double ZbirPoena { get; private set; }

            public void Dodaj(KvizSesijaPitanje stavka)
            {
                Ukupno++;

                if (JeTacno(stavka))
                {
                    Tacno++;
                }

                if (JeNetacno(stavka))
                {
                    Netacno++;
                }

                if (!JeOdgovoreno(stavka))
                {
                    Neodgovoreno++;
                }

                ZbirPoena += stavka.BrojBodova;
            }
        }
    }
}
