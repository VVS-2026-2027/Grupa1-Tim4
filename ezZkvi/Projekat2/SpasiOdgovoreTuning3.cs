using static ezZkvi.Projekat2.SpasiOdgovoreAnaliza;
using ezZkvi.Models;
using ezZkvi.ViewModels;

namespace ezZkvi.Projekat2
{
    public static partial class SpasiOdgovoreTuning
    {
        // TUNING 3: LINQ lanci i sortiranje zamijenjeni jednim prolazom, bez pomocnih lista
        //  - OrderBy + FirstOrDefault -> trazenje minimuma po rednom broju (O(n) umjesto O(n log n))
        //  - Where + GroupBy + Last + ToList -> prolaz unazad (zadnji odgovor za pitanje je prvi na koji naidjemo)
        // Preduslov: pitanje se u jednoj sesiji pojavljuje samo jednom. To osigurava
        // StudentController.SelectQuestionsByDifficulty (HashSet selectedIds), pa ponovna pretraga
        // stavke po PitanjeId i provjera da li je zakljucana vise nisu potrebne.
        public static IshodSpasavanja SpasiOdgovoreIzForme3(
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

            int? odabraniOdgovorId = null;
            var imaValidan = false;
            KvizSesijaPitanje? prvoOtvorenoPitanje = null;

            foreach (var stavka in sveStavke)
            {
                if (stavka.KvizSesijaId != sesija.ID || JePitanjeZakljucano(stavka))
                {
                    continue;
                }

                if (prvoOtvorenoPitanje == null || stavka.RedniBroj < prvoOtvorenoPitanje.RedniBroj)
                {
                    prvoOtvorenoPitanje = stavka;
                }
            }

            for (var i = submitModel.Odgovori.Count - 1; i >= 0; i--)
            {
                var item = submitModel.Odgovori[i];

                if (!item.OdgovorId.HasValue)
                {
                    continue;
                }

                imaValidan = true;

                if (prvoOtvorenoPitanje != null && item.PitanjeId == prvoOtvorenoPitanje.PitanjeId)
                {
                    odabraniOdgovorId = item.OdgovorId;
                    break;
                }
            }

            if (!imaValidan)
            {
                return IshodSpasavanja.NemaValidnihOdgovora;
            }

            if (prvoOtvorenoPitanje == null || odabraniOdgovorId == null)
            {
                return IshodSpasavanja.NistaSpaseno;
            }

            foreach (var odgovor in sviOdgovori)
            {
                if (odgovor.Id == odabraniOdgovorId.Value && odgovor.PitanjeId == prvoOtvorenoPitanje.PitanjeId)
                {
                    prvoOtvorenoPitanje.OdgovorId = odgovor.Id;
                    prvoOtvorenoPitanje.Tacno = odgovor.IsTacan ? 1 : 0;
                    prvoOtvorenoPitanje.BrojBodova = odgovor.IsTacan ? PoeniZaTacanOdgovor : PoeniZaNetacanOdgovor;
                    return IshodSpasavanja.Spaseno;
                }
            }

            return IshodSpasavanja.NistaSpaseno;
        }
    }
}
