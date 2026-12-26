using ezZkvi.Models;
using ezZkvi.ViewModels;

namespace ezZkvi.Projekat2
{
    public static partial class FinishSimulationTuning
    {
        // =====================================================================
        // FinishSimulation3 - TUNING 3: jamming (spajanje petlji)
        // Gradi se na FinishSimulation2. Nakon petlje original još 4 puta prolazi
        // kroz istu listu stavki (Count x3 i Sum). Brojanje tačnih, netačnih i
        // neodgovorenih i sabiranje poena spojeni su u postojeću foreach petlju,
        // pa se lista stavki prolazi jednom.
        // =====================================================================
        public static SimulacijaRezultatViewModel? FinishSimulation3(
            int kvizSesijaId,
            string? userId,
            List<KvizSesija> kvizSesije,
            List<KvizSesijaPitanje> kvizSesijaPitanja,
            List<Odgovor> odgovori,
            List<StudentStatistika> studentStatistike,
            DateTime sada)
        {
            var sesija = kvizSesije
                .FirstOrDefault(s => s.ID == kvizSesijaId && s.StudentId == userId);

            if (sesija == null)
            {
                return null;
            }

            var vecObradjena = FinishSimulationAnaliza.JeZavrsenaSesija(sesija.Status);

            var deadline = sesija.DatumPocetka.AddMinutes(sesija.VremenskoOgranicenje);
            var vrijemeIsteklo = sada >= deadline;

            var stavke = kvizSesijaPitanja
                .Where(x => x.KvizSesijaId == kvizSesijaId)
                .OrderBy(x => x.RedniBroj)
                .ToList();

            if (stavke.Count == 0)
            {
                return null;
            }

            // tuning 2: skup umjesto liste - Contains je O(1) umjesto linearne pretrage
            var pitanjeIds = new HashSet<int>();
            foreach (var stavka in stavke)
            {
                pitanjeIds.Add(stavka.PitanjeId);
            }

            // tuning 1: lookup tabela pitanje -> prvi tačan odgovor, napravljena u jednom prolazu
            // (jeftiniji test IsTacan ide prije pretrage pitanja)
            var tacniOdgovori = new Dictionary<int, Odgovor>(stavke.Count);
            foreach (var odgovor in odgovori)
            {
                if (odgovor.IsTacan && pitanjeIds.Contains(odgovor.PitanjeId))
                {
                    tacniOdgovori.TryAdd(odgovor.PitanjeId, odgovor);
                }
            }

            var pregled = new List<SimulacijaPregledOdgovoraViewModel>(stavke.Count);

            // tuning 3 (jamming): brojači i zbir poena računaju se u istoj petlji koja pravi pregled
            var tacno = 0;
            var netacno = 0;
            var neodgovoreno = 0;
            var zbirPoena = 0.0;

            foreach (var stavka in stavke)
            {
                tacniOdgovori.TryGetValue(stavka.PitanjeId, out var tacanOdgovor);

                pregled.Add(new SimulacijaPregledOdgovoraViewModel
                {
                    TekstPitanja = stavka.Pitanje?.TekstPitanja ?? "Nepoznato pitanje",
                    KorisnickiOdgovor = stavka.Odgovor?.Tekst,
                    TacanOdgovor = tacanOdgovor?.Tekst ?? "Nije definisan tačan odgovor",
                    JeTacno = stavka.Tacno == 1,
                    JeOdgovoreno = stavka.OdgovorId.HasValue,
                    JePreskoceno = !stavka.OdgovorId.HasValue,
                    OsvojeniPoeni = stavka.BrojBodova
                });

                if (stavka.Tacno == 1)
                {
                    tacno++;
                }

                if (stavka.OdgovorId.HasValue)
                {
                    if (stavka.Tacno == 0)
                    {
                        netacno++;
                    }
                }
                else
                {
                    neodgovoreno++;
                }

                zbirPoena += stavka.BrojBodova;
            }

            var ukupno = stavke.Count;
            var ostvareniPoeni = Math.Max(0, Math.Round(zbirPoena, 2));
            var maksimalniPoeniZaSesiju = Math.Round(ukupno * FinishSimulationAnaliza.PoeniZaTacanOdgovor, 2);

            var procenat = maksimalniPoeniZaSesiju == 0
                ? 0
                : (int)Math.Round(ostvareniPoeni / maksimalniPoeniZaSesiju * 100);

            var rezultat = new SimulacijaRezultatViewModel
            {
                UkupnoPitanja = ukupno,
                TacnihOdgovora = tacno,
                NetacnihOdgovora = netacno,
                Neodgovorenih = neodgovoreno,
                Procenat = procenat,
                OsvojeniPoeni = ostvareniPoeni,
                MaksimalniPoeni = maksimalniPoeniZaSesiju,
                UtrosenoSekundi = FinishSimulationAnaliza.CalculateElapsedSeconds(
                    sesija.DatumPocetka.Ticks,
                    sesija.VremenskoOgranicenje * 60,
                    sada
                ),
                Pregled = pregled
            };

            if (!vecObradjena)
            {
                sesija.Status = vrijemeIsteklo
                    ? StatusSesije.ISTEKAO
                    : StatusSesije.ZAVRSEN;

                sesija.BrojTacnih = tacno;
                sesija.Procenat = procenat;
                sesija.DatumZavrsetka = sada;

                FinishSimulationAnaliza.AzurirajStudentStatistiku(studentStatistike, sesija, ukupno, tacno);

                // zamjena za _context.SaveChangesAsync(): izmjene su vec na objektima u listama
            }

            return rezultat;
        }
    }
}
