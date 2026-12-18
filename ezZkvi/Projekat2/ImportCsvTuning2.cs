using ezZkvi.Models;
using ezZkvi.Services;

namespace ezZkvi.Projekat2
{
    public static partial class ImportCsvTuning
    {
        // =====================================================================
        // TUNING 2: kesiranje / unaprijed izracunati rezultati (Predavanje 8-1, tuning podataka)
        // Nadogradnja na ImportCsv1. U ImportCsv0/1 se za SVAKI red racuna
        // KljucZaPoredjenje za SVA postojeca pitanja (linearna pretraga, ukupno O(n^2)).
        // Ovdje se kljucevi izracunaju jednom i cuvaju u HashSet-u (provjera O(1)).
        // =====================================================================
        public static (string? greska, int dodano, int preskoceno) ImportCsv2(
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

            // TUNING 2: kljucevi postojecih pitanja se racunaju samo jednom
            var kljuceviPostojecih = new HashSet<string>(
                postojecaPitanja.Select(p => ContentValidation.KljucZaPoredjenje(p.TekstPitanja)));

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

                var kandidati = new[]
                {
                    ("A", polja[1].Trim()),
                    ("B", polja[2].Trim()),
                    ("C", polja[3].Trim()),
                    ("D", polja[4].Trim())
                };
                var validni = kandidati.Where(k => !string.IsNullOrWhiteSpace(k.Item2)).ToList();

                if (tekst.Length < 5 || tekst.Length > 1000 || validni.Count < 2 || !validni.Any(k => k.Item1 == tacan))
                {
                    preskoceno++;
                    continue;
                }

                // tehnika iz ImportCsv1: normalizacija jednom po odgovoru
                var normalizovani = new List<(string Slovo, string Tekst)>(validni.Count);
                var neispravanOdgovor = false;
                foreach (var k in validni)
                {
                    var n = ContentValidation.NormalizujUnos(k.Item2);
                    if (n.Length < 1 || n.Length > 500)
                    {
                        neispravanOdgovor = true;
                        break;
                    }
                    normalizovani.Add((k.Item1, n));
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

                var odgovori = normalizovani.Select(k => new Odgovor
                {
                    Tekst = k.Tekst,
                    PitanjeId = pitanje.Id,
                    IsTacan = k.Slovo == tacan
                });
                sviOdgovori.AddRange(odgovori);

                dodano++;
            }

            return (null, dodano, preskoceno);
        }
    }
}
