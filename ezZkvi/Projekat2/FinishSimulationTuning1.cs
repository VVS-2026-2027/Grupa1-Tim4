using ezZkvi.Models;
using ezZkvi.ViewModels;

namespace ezZkvi.Projekat2
{
    public static partial class FinishSimulationTuning
    {
        // =====================================================================
        // FinishSimulation1 - TUNING 1: lookup tabela tačnih odgovora
        // (tuning logičkih izraza: lookup tabela / unaprijed izračunati rezultati)
        // Original pravi listu odgovora pitanja iz sesije, grupiše je po pitanju
        // (GroupBy + ToDictionary + ToList za svaku grupu), a zatim za svaku stavku
        // traži tačan odgovor sa FirstOrDefault. Sada se u jednom prolazu kroz
        // odgovore pravi rječnik pitanje -> prvi tačan odgovor, a u petlji je to
        // jedan TryGetValue. U uslovu se jeftini test IsTacan izvršava prije
        // pretrage pitanja, a lista pregleda dobija kapacitet unaprijed.
        // =====================================================================
        public static SimulacijaRezultatViewModel? FinishSimulation1(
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

            var pitanjeIds = stavke.Select(x => x.PitanjeId).ToList();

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
            }

            var ukupno = stavke.Count;
            var tacno = stavke.Count(x => x.Tacno == 1);
            var netacno = stavke.Count(x => x.OdgovorId.HasValue && x.Tacno == 0);
            var neodgovoreno = stavke.Count(x => !x.OdgovorId.HasValue);
            var ostvareniPoeni = Math.Max(0, Math.Round(stavke.Sum(x => x.BrojBodova), 2));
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
