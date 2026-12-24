using static ezZkvi.Projekat2.SpasiOdgovoreAnaliza;
using ezZkvi.Models;
using ezZkvi.ViewModels;

namespace ezZkvi.Projekat2
{
    public static partial class SpasiOdgovoreTuning
    {
        // REFAKTORING 1 (Data level): Replace a magic number with a named constant
        private const double OznakaTacnog = 1;
        private const double OznakaNetacnog = 0;

        // REFAKTORISANA VERZIJA: ponasanje isto kao SpasiOdgovoreIzForme3, struktura drugacija
        public static IshodSpasavanja SpasiOdgovoreIzForme4(
            List<KvizSesija> sesije,
            List<KvizSesijaPitanje> sveStavke,
            List<Odgovor> sviOdgovori,
            SimulacijaSubmitViewModel submitModel,
            string? userId,
            DateTime sada)
        {
            var sesija = NadjiAktivnuSesiju(sesije, submitModel.KvizSesijaId, userId);

            if (sesija == null || NemaOdgovora(submitModel))
            {
                return IshodSpasavanja.NemaPodataka;
            }

            if (JeVrijemeIsteklo(sesija, sada))
            {
                return IshodSpasavanja.VrijemeIsteklo;
            }

            if (!ImaValidanOdgovor(submitModel.Odgovori))
            {
                return IshodSpasavanja.NemaValidnihOdgovora;
            }

            var pitanje = NadjiPrvoOtvorenoPitanje(sveStavke, sesija.ID);
            var odgovor = NadjiOdabraniOdgovor(pitanje, submitModel.Odgovori, sviOdgovori);

            return UpisiOdgovor(pitanje, odgovor);
        }

        // REFAKTORING 2 (Routine level): Extract a routine
        private static KvizSesija? NadjiAktivnuSesiju(List<KvizSesija> sesije, int sesijaId, string? userId)
        {
            return sesije.FirstOrDefault(s =>
                s.ID == sesijaId &&
                s.StudentId == userId &&
                s.Status == StatusSesije.U_TOKU);
        }

        // REFAKTORING 3 (Statement level): Move a complex boolean expression into a well-named boolean function
        private static bool NemaOdgovora(SimulacijaSubmitViewModel submitModel)
        {
            return submitModel.Odgovori == null || submitModel.Odgovori.Count == 0;
        }

        private static bool JeVrijemeIsteklo(KvizSesija sesija, DateTime sada)
        {
            return sada >= sesija.DatumPocetka.AddMinutes(sesija.VremenskoOgranicenje);
        }

        // REFAKTORING 4 (Statement level): Use break or return instead of a loop control variable
        // (zastavica imaValidan iz verzije 3 vise ne postoji)
        private static bool ImaValidanOdgovor(List<SimulacijaKorisnickiOdgovorViewModel> odgovori)
        {
            foreach (var item in odgovori)
            {
                if (item.OdgovorId.HasValue) return true;
            }

            return false;
        }

        // REFAKTORING 2 (Routine level): Extract a routine
        private static KvizSesijaPitanje? NadjiPrvoOtvorenoPitanje(List<KvizSesijaPitanje> stavke, int sesijaId)
        {
            KvizSesijaPitanje? prvo = null;

            foreach (var stavka in stavke)
            {
                if (JeOtvorenaStavkaSesije(stavka, sesijaId) && JeRanija(stavka, prvo))
                {
                    prvo = stavka;
                }
            }

            return prvo;
        }

        // REFAKTORING 5 (Statement level): Decompose a boolean expression
        private static bool JeOtvorenaStavkaSesije(KvizSesijaPitanje stavka, int sesijaId)
        {
            return stavka.KvizSesijaId == sesijaId && !JePitanjeZakljucano(stavka);
        }

        private static bool JeRanija(KvizSesijaPitanje stavka, KvizSesijaPitanje? trenutna)
        {
            return trenutna == null || stavka.RedniBroj < trenutna.RedniBroj;
        }

        // REFAKTORING 2 (Routine level): Extract a routine
        private static Odgovor? NadjiOdabraniOdgovor(
            KvizSesijaPitanje? pitanje,
            List<SimulacijaKorisnickiOdgovorViewModel> odgovoriIzForme,
            List<Odgovor> sviOdgovori)
        {
            if (pitanje == null) return null;

            var odgovorId = ZadnjiOdgovorIzForme(odgovoriIzForme, pitanje.PitanjeId);
            if (odgovorId == null) return null;

            foreach (var odgovor in sviOdgovori)
            {
                if (odgovor.Id == odgovorId && odgovor.PitanjeId == pitanje.PitanjeId) return odgovor;
            }

            return null;
        }

        private static int? ZadnjiOdgovorIzForme(
            List<SimulacijaKorisnickiOdgovorViewModel> odgovoriIzForme, int pitanjeId)
        {
            for (var i = odgovoriIzForme.Count - 1; i >= 0; i--)
            {
                var item = odgovoriIzForme[i];
                if (item.OdgovorId.HasValue && item.PitanjeId == pitanjeId) return item.OdgovorId;
            }

            return null;
        }

        // REFAKTORING 2 (Routine level): Extract a routine
        // REFAKTORING 6 (Statement level): dva ista uslova (IsTacan ? :) spojena u jedan if
        private static IshodSpasavanja UpisiOdgovor(KvizSesijaPitanje? pitanje, Odgovor? odgovor)
        {
            if (pitanje == null || odgovor == null) return IshodSpasavanja.NistaSpaseno;

            pitanje.OdgovorId = odgovor.Id;

            if (odgovor.IsTacan)
            {
                pitanje.Tacno = OznakaTacnog;
                pitanje.BrojBodova = PoeniZaTacanOdgovor;
            }
            else
            {
                pitanje.Tacno = OznakaNetacnog;
                pitanje.BrojBodova = PoeniZaNetacanOdgovor;
            }

            return IshodSpasavanja.Spaseno;
        }
    }
}
