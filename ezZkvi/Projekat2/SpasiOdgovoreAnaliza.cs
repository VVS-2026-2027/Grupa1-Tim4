using ezZkvi.Models;
using ezZkvi.ViewModels;

namespace ezZkvi.Projekat2
{
    /// <summary>
    /// Ishod metode. Originalna metoda vraca samo Task, pa se iz nje ne vidi kojim putem je zavrsila.
    /// </summary>
    public enum IshodSpasavanja
    {
        NemaPodataka,
        VrijemeIsteklo,
        NemaValidnihOdgovora,
        NistaSpaseno,
        Spaseno
    }

    /// <summary>
    /// Izdvojena kopija metode StudentController.SpasiOdgovoreIzFormeAsync (Projekat 2).
    /// Tok i uslovi su isti kao u originalu. Zamijenjene su samo zavisnosti:
    ///   upiti u bazu -> liste, prijavljeni korisnik -> userId, DateTime.UtcNow -> sada,
    ///   poziv FinishSimulationAndBuildResultAsync kod isteka -> povratna vrijednost VrijemeIsteklo.
    /// </summary>
    public static class SpasiOdgovoreAnaliza
    {
        public const double PoeniZaTacanOdgovor = 0.1;
        public const double PoeniZaNetacanOdgovor = -0.03;
        public const double OznakaPreskocenogPitanja = -1;

        // BASELINE: prije tuninga
        public static IshodSpasavanja SpasiOdgovoreIzForme0(
            List<KvizSesija> sesije,
            List<KvizSesijaPitanje> sveStavke,
            List<Odgovor> sviOdgovori,
            SimulacijaSubmitViewModel submitModel,
            string? userId,
            DateTime sada)
        {
            var sesija = sesije.FirstOrDefault(s =>
                s.ID == submitModel.KvizSesijaId &&
                s.StudentId == userId &&
                s.Status == StatusSesije.U_TOKU);

            if (sesija == null || submitModel.Odgovori == null || submitModel.Odgovori.Count == 0)
            {
                return IshodSpasavanja.NemaPodataka;
            }

            var deadline = sesija.DatumPocetka.AddMinutes(sesija.VremenskoOgranicenje);

            if (sada >= deadline)
            {
                return IshodSpasavanja.VrijemeIsteklo;
            }

            var validniOdgovori = submitModel.Odgovori
                .Where(o => o.OdgovorId.HasValue)
                .GroupBy(o => o.PitanjeId)
                .Select(g => g.Last())
                .ToList();

            if (validniOdgovori.Count == 0)
            {
                return IshodSpasavanja.NemaValidnihOdgovora;
            }

            var stavke = sveStavke
                .Where(x => x.KvizSesijaId == sesija.ID)
                .OrderBy(x => x.RedniBroj)
                .ToList();

            var ishod = IshodSpasavanja.NistaSpaseno;

            foreach (var item in validniOdgovori)
            {
                var sesijaPitanje = stavke.FirstOrDefault(x => x.PitanjeId == item.PitanjeId);

                if (sesijaPitanje == null || JePitanjeZakljucano(sesijaPitanje))
                {
                    continue;
                }

                var prvoOtvorenoPitanje = stavke.FirstOrDefault(x => !JePitanjeZakljucano(x));

                if (prvoOtvorenoPitanje == null || prvoOtvorenoPitanje.PitanjeId != item.PitanjeId)
                {
                    continue;
                }

                var odgovor = sviOdgovori.FirstOrDefault(o =>
                    o.Id == item.OdgovorId!.Value &&
                    o.PitanjeId == item.PitanjeId);

                if (odgovor == null)
                {
                    continue;
                }

                sesijaPitanje.OdgovorId = odgovor.Id;
                sesijaPitanje.Tacno = odgovor.IsTacan ? 1 : 0;
                sesijaPitanje.BrojBodova = odgovor.IsTacan ? PoeniZaTacanOdgovor : PoeniZaNetacanOdgovor;
                ishod = IshodSpasavanja.Spaseno;
                break;
            }

            return ishod;
        }

        // ista logika kao u StudentController
        public static bool JePitanjeZakljucano(KvizSesijaPitanje stavka)
        {
            return stavka.OdgovorId.HasValue || stavka.Tacno == OznakaPreskocenogPitanja;
        }
    }
}
