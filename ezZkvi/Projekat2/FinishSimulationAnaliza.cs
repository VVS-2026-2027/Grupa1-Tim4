using ezZkvi.Models;
using ezZkvi.ViewModels;

namespace ezZkvi.Projekat2
{
    /// <summary>
    /// Projekat 2 (VVS): izdvojena kopija metode StudentController.FinishSimulationAndBuildResultAsync.
    /// Logika je ista kao u originalu, ali bez zavisnosti od kontrolera i baze:
    ///  - User.FindFirstValue(NameIdentifier)          -> parametar userId
    ///  - _context.KvizSesije / KvizSesijaPitanja /
    ///    Odgovor / StudentStatistike                  -> obicne liste (upiti rade nad listama, ne nad bazom)
    ///  - .Include(Pitanje/Odgovor)                     -> navigacijska svojstva se postavljaju u testnim podacima
    ///  - FirstOrDefaultAsync / ToListAsync            -> FirstOrDefault / ToList
    ///  - DateTime.UtcNow                               -> parametar sada (da bi testovi bili deterministicni)
    ///  - AzurirajStudentStatistikuAsync               -> AzurirajStudentStatistiku (ista logika, nad listom)
    ///  - SaveChangesAsync                              -> izmjene ostaju na objektima u listama
    /// </summary>
    public static class FinishSimulationAnaliza
    {
        // Konstante prepisane iz StudentController
        public const double PoeniZaTacanOdgovor = 0.1;

        // =====================================================================
        // FinishSimulation0 - BASELINE (netaknuta logika originalne metode)
        // =====================================================================
        public static SimulacijaRezultatViewModel? FinishSimulation0(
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

            var vecObradjena = JeZavrsenaSesija(sesija.Status);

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

            var sviOdgovori = odgovori
                .Where(o => pitanjeIds.Contains(o.PitanjeId))
                .ToList();

            var odgovoriPoPitanju = sviOdgovori
                .GroupBy(o => o.PitanjeId)
                .ToDictionary(g => g.Key, g => g.ToList());

            var pregled = new List<SimulacijaPregledOdgovoraViewModel>();

            foreach (var stavka in stavke)
            {
                odgovoriPoPitanju.TryGetValue(stavka.PitanjeId, out var ponudjeniOdgovori);
                ponudjeniOdgovori ??= new List<Odgovor>();

                var tacanOdgovor = ponudjeniOdgovori.FirstOrDefault(o => o.IsTacan);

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
            var maksimalniPoeniZaSesiju = Math.Round(ukupno * PoeniZaTacanOdgovor, 2);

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
                UtrosenoSekundi = CalculateElapsedSeconds(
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

                AzurirajStudentStatistiku(studentStatistike, sesija, ukupno, tacno);

                // zamjena za _context.SaveChangesAsync(): izmjene su vec na objektima u listama
            }

            return rezultat;
        }

        // =====================================================================
        // Helperi: kopije iz StudentController (ista logika)
        // =====================================================================
        public static bool JeZavrsenaSesija(StatusSesije status)
        {
            return status == StatusSesije.ZAVRSEN || status == StatusSesije.ISTEKAO;
        }

        // Original koristi DateTime.UtcNow; ovdje se trenutno vrijeme prosljedjuje kao parametar.
        public static int CalculateElapsedSeconds(long startedAtUtcTicks, int totalSeconds, DateTime sada)
        {
            if (startedAtUtcTicks <= 0)
            {
                return 0;
            }

            var startedAt = new DateTime(startedAtUtcTicks, DateTimeKind.Utc);
            var elapsed = (int)Math.Round((sada - startedAt).TotalSeconds);

            if (elapsed < 0)
            {
                return 0;
            }

            if (totalSeconds > 0 && elapsed > totalSeconds)
            {
                return totalSeconds;
            }

            return elapsed;
        }

        // Kopija AzurirajStudentStatistikuAsync; _context.StudentStatistike -> lista.
        public static void AzurirajStudentStatistiku(
            List<StudentStatistika> studentStatistike,
            KvizSesija sesija,
            int ukupnoPitanja,
            int tacno)
        {
            if (string.IsNullOrWhiteSpace(sesija.StudentId) || !sesija.PredmetId.HasValue)
            {
                return;
            }

            var statistika = studentStatistike
                .FirstOrDefault(s =>
                    s.KorisnikId == sesija.StudentId &&
                    s.PredmetId == sesija.PredmetId.Value);

            if (statistika == null)
            {
                statistika = new StudentStatistika
                {
                    KorisnikId = sesija.StudentId,
                    PredmetId = sesija.PredmetId.Value
                };

                studentStatistike.Add(statistika);
            }

            statistika.BrojKvizova += 1;
            statistika.UkupnoPitanja += ukupnoPitanja;
            statistika.TacniOdgovori += tacno;
        }
    }
}
