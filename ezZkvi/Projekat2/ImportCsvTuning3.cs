using ezZkvi.Models;
using ezZkvi.Services;

namespace ezZkvi.Projekat2
{
    public static partial class ImportCsvTuning
    {
        private static readonly string[] Slova = { "A", "B", "C", "D" };

        // =====================================================================
        // TUNING 3: minimiziranje rada unutar petlje / izbjegavanje alokacija
        // (Predavanje 8-1, tuning petlji). Nadogradnja na ImportCsv2.
        // Za svaki red ImportCsv0/1/2 pravi niz tuple-ova, Where + ToList, vise Any lambdi,
        // novu listu normalizovanih odgovora i Select + AddRange.
        // Ovdje se koriste dvije obicne petlje nad nizom od 4 elementa koji se
        // alocira jednom prije glavne petlje i ponovo koristi za svaki red.
        // =====================================================================
        public static (string? greska, int dodano, int preskoceno) ImportCsv3(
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
            if (!predmetPostoji)
            {
                return ("Odaberi predmet za uvoz.", 0, 0);
            }

            if (!imaPristupPredmetu)
            {
                return ("Nemaš pristup ovom predmetu.", 0, 0);
            }

            if (!oblastValidna)
            {
                return ("Odabrana oblast ne pripada predmetu ili nemaš pristup.", 0, 0);
            }

            if (file == null || fileLength == 0)
            {
                return ("Odaberi CSV fajl.", 0, 0);
            }

            var dodano = 0;
            var preskoceno = 0;
            var prviRed = true;

            var kljuceviPostojecih = new HashSet<string>(
                postojecaPitanja.Select(p => ContentValidation.KljucZaPoredjenje(p.TekstPitanja)));

            // TUNING 3: nizovi se alociraju jednom i koriste za svaki red
            var trimovani = new string[4];
            var normalizovani = new string?[4];

            using var reader = new StreamReader(file);
            string? linija;

            while ((linija = reader.ReadLine()) != null)
            {
                if (prviRed) { prviRed = false; continue; }
                if (string.IsNullOrWhiteSpace(linija)) continue;

                var polja = ImportCsvAnaliza.ParsirajCsvLiniju(linija);
                if (polja.Count < 7) { preskoceno++; continue; }

                var tekst = ContentValidation.NormalizujUnos(polja[0]);
                var tacan = polja[5].Trim().ToUpper();
                var tezinaStr = polja[6].Trim().ToUpper();

                // broj ispunjenih odgovora i provjera da tacan odgovor postoji, bez LINQ-a
                var brojValidnih = 0;
                var imaTacan = false;
                for (var i = 0; i < 4; i++)
                {
                    var t = polja[i + 1].Trim();
                    trimovani[i] = t;
                    if (!string.IsNullOrWhiteSpace(t))
                    {
                        brojValidnih++;
                        if (Slova[i] == tacan) imaTacan = true;
                    }
                }

                if (tekst.Length < 5 || tekst.Length > 1000 || brojValidnih < 2 || !imaTacan)
                {
                    preskoceno++;
                    continue;
                }

                // normalizacija jednom po odgovoru + provjera duzine, uz prekid cim se nadje neispravan
                var neispravanOdgovor = false;
                for (var i = 0; i < 4; i++)
                {
                    normalizovani[i] = null;
                    if (string.IsNullOrWhiteSpace(trimovani[i])) continue;

                    var n = ContentValidation.NormalizujUnos(trimovani[i]);
                    if (n.Length < 1 || n.Length > 500)
                    {
                        neispravanOdgovor = true;
                        break;
                    }
                    normalizovani[i] = n;
                }

                if (neispravanOdgovor)
                {
                    preskoceno++;
                    continue;
                }

                if (!Enum.TryParse<Tezina>(tezinaStr, out var tezina))
                {
                    tezina = Tezina.SREDNJE;
                }

                var kljuc = ContentValidation.KljucZaPoredjenje(tekst);
                if (kljuceviPostojecih.Contains(kljuc))
                {
                    preskoceno++;
                    continue;
                }

                var pitanje = new Pitanje
                {
                    TekstPitanja = tekst,
                    PredmetId = predmetId,
                    OblastId = oblastId,
                    Tezina = tezina
                };
                pitanje.Id = postojecaPitanja.Count + 1;
                postojecaPitanja.Add(pitanje);
                kljuceviPostojecih.Add(kljuc);

                for (var i = 0; i < 4; i++)
                {
                    if (normalizovani[i] == null) continue;

                    sviOdgovori.Add(new Odgovor
                    {
                        Tekst = normalizovani[i]!,
                        PitanjeId = pitanje.Id,
                        IsTacan = Slova[i] == tacan
                    });
                }

                dodano++;
            }

            return (null, dodano, preskoceno);
        }
    }
}
