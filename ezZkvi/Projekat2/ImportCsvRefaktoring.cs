using ezZkvi.Models;
using ezZkvi.Services;

namespace ezZkvi.Projekat2
{
    public static partial class ImportCsvTuning
    {
        // ---------------------------------------------------------------------
        // REFAKTORING 1 (Data level): Replace a magic number with a named constant
        // ---------------------------------------------------------------------
        private const int MinBrojPolja = 7;
        private const int IndeksTekstaPitanja = 0;
        private const int IndeksPrvogOdgovora = 1;
        private const int IndeksTacnog = 5;
        private const int IndeksTezine = 6;
        private const int BrojOdgovora = 4;
        private const int MinBrojOdgovora = 2;
        private const int MinDuzinaPitanja = 5;
        private const int MaxDuzinaPitanja = 1000;
        private const int MinDuzinaOdgovora = 1;
        private const int MaxDuzinaOdgovora = 500;

        private const string PorukaNemaPredmeta = "Odaberi predmet za uvoz.";
        private const string PorukaNemaPristupa = "Nemaš pristup ovom predmetu.";
        private const string PorukaNeispravnaOblast = "Odabrana oblast ne pripada predmetu ili nemaš pristup.";
        private const string PorukaNemaFajla = "Odaberi CSV fajl.";

        // =====================================================================
        // REFAKTORISANA VERZIJA (ponasanje isto kao ImportCsv3, struktura drugacija)
        // =====================================================================
        public static (string? greska, int dodano, int preskoceno) ImportCsv4(
            bool predmetPostoji,
            bool imaPristupPredmetu,
            bool oblastValidna,
            Stream? file,
            long fileLength,
            int predmetId,
            int oblastId,
            List<Pitanje> postojecaPitanja,
            List<Odgovor> sviOdgovori)
        {
            // Return as soon as you know the answer
            var greska = ProvjeriUlaz(predmetPostoji, imaPristupPredmetu, oblastValidna, file, fileLength);
            if (greska != null)
            {
                return (greska, 0, 0);
            }

            var kontekst = new KontekstUvoza(predmetId, oblastId, postojecaPitanja, sviOdgovori);
            var dodano = 0;
            var preskoceno = 0;

            foreach (var linija in CitajRedoveBezZaglavlja(file!))
            {
                if (ObradiRed(linija, kontekst))
                {
                    dodano++;
                }
                else
                {
                    preskoceno++;
                }
            }

            return (null, dodano, preskoceno);
        }

        // REFAKTORING 2 (Routine level): Extract a routine - validacija ulaznih parametara
        private static string? ProvjeriUlaz(
            bool predmetPostoji, bool imaPristupPredmetu, bool oblastValidna, Stream? file, long fileLength)
        {
            if (!predmetPostoji) return PorukaNemaPredmeta;
            if (!imaPristupPredmetu) return PorukaNemaPristupa;
            if (!oblastValidna) return PorukaNeispravnaOblast;
            if (NemaSadrzaja(file, fileLength)) return PorukaNemaFajla;

            return null;
        }

        // REFAKTORING 3 (Statement level): Move a complex boolean expression into a well-named boolean function
        private static bool NemaSadrzaja(Stream? file, long fileLength)
        {
            return file == null || fileLength == 0;
        }

        // REFAKTORING 4 (Routine level): Extract a routine - uklonjena zastavica prviRed i petlja koja je preskace
        private static IEnumerable<string> CitajRedoveBezZaglavlja(Stream file)
        {
            using var reader = new StreamReader(file);
            reader.ReadLine(); // zaglavlje

            string? linija;
            while ((linija = reader.ReadLine()) != null)
            {
                if (!string.IsNullOrWhiteSpace(linija))
                {
                    yield return linija;
                }
            }
        }

        // REFAKTORING 5 (Routine level): Extract a routine - tijelo petlje je izdvojeno u zasebnu metodu
        // Vraca true ako je pitanje dodano, false ako je red preskocen.
        private static bool ObradiRed(string linija, KontekstUvoza kontekst)
        {
            var polja = ImportCsvAnaliza.ParsirajCsvLiniju(linija);
            if (polja.Count < MinBrojPolja)
            {
                return false;
            }

            var tekst = ContentValidation.NormalizujUnos(polja[IndeksTekstaPitanja]);
            var tacan = polja[IndeksTacnog].Trim().ToUpper();
            var tezinaStr = polja[IndeksTezine].Trim().ToUpper();

            var pregled = PregledajOdgovore(polja, tacan, kontekst);
            if (!JeRedValidan(tekst, pregled))
            {
                return false;
            }

            if (!NormalizujOdgovore(kontekst))
            {
                return false;
            }

            var tezina = ParsirajTezinu(tezinaStr);

            // REFAKTORING 6 (Data level): Introduce an intermediate variable
            var kljuc = ContentValidation.KljucZaPoredjenje(tekst);
            var pitanjeVecPostoji = kontekst.Kljucevi.Contains(kljuc);
            if (pitanjeVecPostoji)
            {
                return false;
            }

            DodajPitanjeSaOdgovorima(kontekst, tekst, tezina, tacan);
            kontekst.Kljucevi.Add(kljuc);
            return true;
        }

        private static PregledOdgovora PregledajOdgovore(List<string> polja, string tacan, KontekstUvoza kontekst)
        {
            var brojValidnih = 0;
            var imaTacan = false;

            for (var i = 0; i < BrojOdgovora; i++)
            {
                var tekstOdgovora = polja[IndeksPrvogOdgovora + i].Trim();
                kontekst.Trimovani[i] = tekstOdgovora;

                if (string.IsNullOrWhiteSpace(tekstOdgovora)) continue;

                brojValidnih++;
                if (Slova[i] == tacan) imaTacan = true;
            }

            return new PregledOdgovora(brojValidnih, imaTacan);
        }

        // REFAKTORING 7 (Statement level): Move a complex boolean expression into a well-named boolean function
        // + Decompose a boolean expression (cetiri uslova razlozena u imenovane dijelove, pozitivan oblik)
        private static bool JeRedValidan(string tekst, PregledOdgovora pregled)
        {
            var tekstJeDozvoljen = tekst.Length >= MinDuzinaPitanja && tekst.Length <= MaxDuzinaPitanja;
            var imaDovoljnoOdgovora = pregled.BrojValidnih >= MinBrojOdgovora;

            return tekstJeDozvoljen && imaDovoljnoOdgovora && pregled.ImaTacan;
        }

        // REFAKTORING 8 (Statement level): Use break or return instead of a loop control variable
        // (zastavica neispravanOdgovor zamijenjena sa return false)
        private static bool NormalizujOdgovore(KontekstUvoza kontekst)
        {
            for (var i = 0; i < BrojOdgovora; i++)
            {
                kontekst.Normalizovani[i] = null;
                if (string.IsNullOrWhiteSpace(kontekst.Trimovani[i])) continue;

                var odgovor = ContentValidation.NormalizujUnos(kontekst.Trimovani[i]);
                if (!JeDuzinaOdgovoraIspravna(odgovor))
                {
                    return false;
                }

                kontekst.Normalizovani[i] = odgovor;
            }

            return true;
        }

        private static bool JeDuzinaOdgovoraIspravna(string odgovor)
        {
            return odgovor.Length >= MinDuzinaOdgovora && odgovor.Length <= MaxDuzinaOdgovora;
        }

        private static Tezina ParsirajTezinu(string tezinaStr)
        {
            return Enum.TryParse<Tezina>(tezinaStr, out var tezina) ? tezina : Tezina.SREDNJE;
        }

        private static void DodajPitanjeSaOdgovorima(KontekstUvoza kontekst, string tekst, Tezina tezina, string tacan)
        {
            var pitanje = new Pitanje
            {
                Id = kontekst.Pitanja.Count + 1,
                TekstPitanja = tekst,
                PredmetId = kontekst.PredmetId,
                OblastId = kontekst.OblastId,
                Tezina = tezina
            };
            kontekst.Pitanja.Add(pitanje);

            for (var i = 0; i < BrojOdgovora; i++)
            {
                if (kontekst.Normalizovani[i] == null) continue;

                kontekst.Odgovori.Add(new Odgovor
                {
                    Tekst = kontekst.Normalizovani[i]!,
                    PitanjeId = pitanje.Id,
                    IsTacan = Slova[i] == tacan
                });
            }
        }

        // REFAKTORING 9 (Data level): Replace a traditional record with a data class
        // + (Routine level): Pass a whole object rather than specific fields
        // Parametri uvoza se vise ne prosljedjuju pojedinacno kroz sve metode, nego kao jedan objekt.
        private sealed class KontekstUvoza
        {
            public KontekstUvoza(int predmetId, int oblastId, List<Pitanje> pitanja, List<Odgovor> odgovori)
            {
                PredmetId = predmetId;
                OblastId = oblastId;
                Pitanja = pitanja;
                Odgovori = odgovori;
                Kljucevi = new HashSet<string>(
                    pitanja.Select(p => ContentValidation.KljucZaPoredjenje(p.TekstPitanja)));
            }

            public int PredmetId { get; }
            public int OblastId { get; }
            public List<Pitanje> Pitanja { get; }
            public List<Odgovor> Odgovori { get; }
            public HashSet<string> Kljucevi { get; }
            public string[] Trimovani { get; } = new string[BrojOdgovora];
            public string?[] Normalizovani { get; } = new string?[BrojOdgovora];
        }

        private readonly record struct PregledOdgovora(int BrojValidnih, bool ImaTacan);
    }
}
