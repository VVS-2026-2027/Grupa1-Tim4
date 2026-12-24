using static ezZkvi.Projekat2.SpasiOdgovoreAnaliza;
using ezZkvi.Models;
using ezZkvi.ViewModels;

namespace ezZkvi.Projekat2
{
    public static partial class SpasiOdgovoreTuning
    {
        // TUNING 2: redoslijed testova po cijeni (jeftin test prije skupog)
        // Poredjenje dva broja ide prije linearne pretrage liste stavki. Taj test odbacuje sve
        // odgovore osim jednog, pa se lista pretrazuje najvise jednom umjesto u svakom prolazu.
        // Redoslijed se smije zamijeniti jer oba testa u slucaju neuspjeha rade samo continue.
        public static IshodSpasavanja SpasiOdgovoreIzForme2(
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

            // TUNING 1: trazi se jednom, prije petlje
            var prvoOtvorenoPitanje = stavke.FirstOrDefault(x => !JePitanjeZakljucano(x));

            if (prvoOtvorenoPitanje == null)
            {
                return IshodSpasavanja.NistaSpaseno;
            }

            var ishod = IshodSpasavanja.NistaSpaseno;

            foreach (var item in validniOdgovori)
            {
                // TUNING 2: jeftin test je sada prvi
                if (prvoOtvorenoPitanje.PitanjeId != item.PitanjeId)
                {
                    continue;
                }

                var sesijaPitanje = stavke.FirstOrDefault(x => x.PitanjeId == item.PitanjeId);

                if (sesijaPitanje == null || JePitanjeZakljucano(sesijaPitanje))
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
    }
}
