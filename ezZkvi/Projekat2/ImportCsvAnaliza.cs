using System.Text;
using ezZkvi.Models;
using ezZkvi.Services;

namespace ezZkvi.Projekat2
{
    /// <summary>
    /// Projekat 2 (VVS): izdvojena kopija metode PredmetController.ImportCsv.
    /// Logika je ista kao u originalu, ali bez zavisnosti od kontrolera i baze:
    ///  - IFormFile            -> Stream + fileLength
    ///  - SmijePredmet, FindAsync, SmijeOblastAsync -> bool parametri
    ///  - _context.Pitanje / _context.Odgovor      -> obicne liste
    ///  - PostojiPitanjeSaTekstomAsync              -> provjera u listi postojecaPitanja
    ///  - SaveChangesAsync (dodjela Id-a)           -> rucna dodjela Id-a
    ///  - TempData + Redirect                       -> povratna vrijednost (greska, dodano, preskoceno)
    /// </summary>
    public static class ImportCsvAnaliza
    {
        // =====================================================================
        // ImportCsv0 - BASELINE (netaknuta logika originalne metode)
        // =====================================================================
        public static (string? greska, int dodano, int preskoceno) ImportCsv0(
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

            using var reader = new StreamReader(file);
            string? linija;

            while ((linija = reader.ReadLine()) != null)
            {
                if (prviRed) { prviRed = false; continue; }   // preskoci zaglavlje
                if (string.IsNullOrWhiteSpace(linija)) continue;

                var polja = ParsirajCsvLiniju(linija);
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

                // mora imati tekst, bar 2 odgovora i tacan odgovor koji postoji
                if (tekst.Length < 5 || tekst.Length > 1000 || validni.Count < 2 || !validni.Any(k => k.Item1 == tacan))
                {
                    preskoceno++;
                    continue;
                }

                if (validni.Any(k => ContentValidation.NormalizujUnos(k.Item2).Length < 1 || ContentValidation.NormalizujUnos(k.Item2).Length > 500))
                {
                    preskoceno++;
                    continue;
                }

                if (!Enum.TryParse<Tezina>(tezinaStr, out var tezina))
                {
                    tezina = Tezina.SREDNJE;
                }

                // zamjena za PostojiPitanjeSaTekstomAsync (upit u bazu)
                var kljuc = ContentValidation.KljucZaPoredjenje(tekst);
                if (postojecaPitanja.Any(p => ContentValidation.KljucZaPoredjenje(p.TekstPitanja) == kljuc))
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
                // zamjena za _context.Pitanje.Add + SaveChangesAsync (baza dodjeljuje Id)
                pitanje.Id = postojecaPitanja.Count + 1;
                postojecaPitanja.Add(pitanje);

                var odgovori = validni.Select(k => new Odgovor
                {
                    Tekst = ContentValidation.NormalizujUnos(k.Item2),
                    PitanjeId = pitanje.Id,
                    IsTacan = k.Item1 == tacan
                });
                // zamjena za _context.Odgovor.AddRange + SaveChangesAsync
                sviOdgovori.AddRange(odgovori);

                dodano++;
            }

            return (null, dodano, preskoceno);
        }

        // =====================================================================
        // Helper: kopija ParsirajCsvLiniju iz kontrolera (ista logika)
        // =====================================================================
        public static List<string> ParsirajCsvLiniju(string linija)
        {
            var rezultat = new List<string>();
            var sb = new StringBuilder();
            var uNavodnicima = false;

            for (var i = 0; i < linija.Length; i++)
            {
                var ch = linija[i];

                if (uNavodnicima)
                {
                    if (ch == '"')
                    {
                        if (i + 1 < linija.Length && linija[i + 1] == '"') { sb.Append('"'); i++; }
                        else uNavodnicima = false;
                    }
                    else sb.Append(ch);
                }
                else
                {
                    if (ch == '"') uNavodnicima = true;
                    else if (ch == ',') { rezultat.Add(sb.ToString()); sb.Clear(); }
                    else sb.Append(ch);
                }
            }
            rezultat.Add(sb.ToString());
            return rezultat;
        }
    }
}
