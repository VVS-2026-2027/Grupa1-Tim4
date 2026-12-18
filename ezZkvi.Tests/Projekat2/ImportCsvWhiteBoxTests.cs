using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using ezZkvi.Models;
using ezZkvi.Projekat2;

namespace ezZkvi.Tests.Projekat2
{
    [TestClass]
    public class ImportCsvWhiteBoxTests
    {
        private const string Zaglavlje = "TekstPitanja,OdgovorA,OdgovorB,OdgovorC,OdgovorD,Tacan,Tezina,Oblast";
        private const string ValidanRed = "Koliko je 2+2?,Tri,Cetiri,Pet,Sest,B,SREDNJE,Matematika";
        private const int PredmetId = 1;
        private const int OblastId = 2;

        private record Rezultat(string? Greska, int Dodano, int Preskoceno, List<Pitanje> Pitanja, List<Odgovor> Odgovori);

        // Pomocna metoda: spaja linije u CSV stream i poziva ImportCsv0.
        // csv == null znaci da se salje file = null.
        private static Rezultat Pokreni(
            string? csv,
            bool predmetPostoji = true,
            bool imaPristup = true,
            bool oblastValidna = true,
            List<Pitanje>? postojeca = null,
            long? duzina = null)
        {
            Stream? stream = csv == null ? null : new MemoryStream(Encoding.UTF8.GetBytes(csv));
            var fileLength = duzina ?? (stream?.Length ?? 0);
            var pitanja = postojeca ?? new List<Pitanje>();
            var odgovori = new List<Odgovor>();

            var (greska, dodano, preskoceno) = ImportCsvAnaliza.ImportCsv0(
                predmetPostoji, imaPristup, oblastValidna,
                stream, fileLength, PredmetId, OblastId, pitanja, odgovori);

            return new Rezultat(greska, dodano, preskoceno, pitanja, odgovori);
        }

        private static string Csv(params string[] redovi) => string.Join("\n", redovi);

        // ===================== RANE PROVJERE (cvorovi 1-8) =====================

        // White-box: Statement + Branch coverage | cvor 1 istinit: predmet ne postoji | putanja P2
        [TestMethod]
        public void Statement_Branch_PredmetNePostoji_VracaGresku()
        {
            var r = Pokreni(Csv(Zaglavlje, ValidanRed), predmetPostoji: false);

            Assert.AreEqual("Odaberi predmet za uvoz.", r.Greska);
            Assert.AreEqual(0, r.Dodano);
            Assert.AreEqual(0, r.Preskoceno);
        }

        // White-box: Branch coverage | cvor 3 istinit: nema pristupa predmetu | putanja P3
        [TestMethod]
        public void Branch_NemaPristupaPredmetu_VracaGresku()
        {
            var r = Pokreni(Csv(Zaglavlje, ValidanRed), imaPristup: false);

            Assert.AreEqual("Nemaš pristup ovom predmetu.", r.Greska);
            Assert.AreEqual(0, r.Pitanja.Count);
        }

        // White-box: Branch coverage | cvor 5 istinit: oblast nije validna | putanja P4
        [TestMethod]
        public void Branch_OblastNijeValidna_VracaGresku()
        {
            var r = Pokreni(Csv(Zaglavlje, ValidanRed), oblastValidna: false);

            Assert.AreEqual("Odabrana oblast ne pripada predmetu ili nemaš pristup.", r.Greska);
            Assert.AreEqual(0, r.Pitanja.Count);
        }

        // White-box: Condition + MC/DC | cvor 7, uslov A (file == null) istinit, B ne utice | putanja P5
        [TestMethod]
        public void Condition_MCDC_FileJeNull_VracaGresku()
        {
            var r = Pokreni(null, duzina: 10);

            Assert.AreEqual("Odaberi CSV fajl.", r.Greska);
        }

        // White-box: Condition + MC/DC | cvor 7, uslov A lazan, uslov B (fileLength == 0) istinit | putanja P5
        [TestMethod]
        public void Condition_MCDC_FileDuzinaNula_VracaGresku()
        {
            var r = Pokreni("", duzina: 0);

            Assert.AreEqual("Odaberi CSV fajl.", r.Greska);
        }

        // ===================== PETLJA (cvorovi 10-13) =====================

        // White-box: Loop coverage | 0 prolaza kroz petlju (stream prazan, a fileLength = 1) | putanja P6
        [TestMethod]
        public void Loop_NulaProlaza_PrazanStream()
        {
            var r = Pokreni("", duzina: 1);

            Assert.IsNull(r.Greska);
            Assert.AreEqual(0, r.Dodano);
            Assert.AreEqual(0, r.Preskoceno);
        }

        // White-box: Loop coverage + Branch | 1 prolaz (samo zaglavlje), cvor 11 istinit | putanja P7
        [TestMethod]
        public void Loop_JedanProlaz_SamoZaglavlje()
        {
            var r = Pokreni(Zaglavlje);

            Assert.IsNull(r.Greska);
            Assert.AreEqual(0, r.Dodano);
            Assert.AreEqual(0, r.Preskoceno);
        }

        // White-box: Branch coverage | cvor 13 istinit: prazan red se ignorise (ne ulazi u preskoceno) | putanja P8
        [TestMethod]
        public void Branch_PrazanRed_SePreskace()
        {
            var r = Pokreni(Csv(Zaglavlje, "   ", ""));

            Assert.AreEqual(0, r.Dodano);
            Assert.AreEqual(0, r.Preskoceno);
        }

        // White-box: Branch coverage | cvor 15 istinit: red ima manje od 7 polja | putanja P9
        [TestMethod]
        public void Branch_ManjeOdSedamPolja_Preskoceno()
        {
            var r = Pokreni(Csv(Zaglavlje, "Koliko je 2+2?,Tri,Cetiri,Pet,Sest,B"));

            Assert.AreEqual(0, r.Dodano);
            Assert.AreEqual(1, r.Preskoceno);
        }

        // ===================== VELIKI IF, MC/DC (cvor 17) =====================
        // Odluka: tekst.Length < 5 || tekst.Length > 1000 || validni.Count < 2 || !validni.Any(tacan)
        // MC/DC: bazni slucaj (svi uslovi lazni) je ispravan red (TC-17), a svaki od sljedeca
        // cetiri testa mijenja tacno jedan uslov u istinit i mijenja ishod odluke.

        // White-box: MC/DC | uslov 1 (tekst.Length < 5) istinit | putanja P10
        [TestMethod]
        public void MCDC_VelikiIf_KratakTekst_Preskoceno()
        {
            var r = Pokreni(Csv(Zaglavlje, "abc,Tri,Cetiri,Pet,Sest,B,SREDNJE,Matematika"));

            Assert.AreEqual(0, r.Dodano);
            Assert.AreEqual(1, r.Preskoceno);
        }

        // White-box: MC/DC | uslov 2 (tekst.Length > 1000) istinit | putanja P10
        [TestMethod]
        public void MCDC_VelikiIf_PredugTekst_Preskoceno()
        {
            var predug = new string('a', 1001);
            var r = Pokreni(Csv(Zaglavlje, predug + ",Tri,Cetiri,Pet,Sest,B,SREDNJE,Matematika"));

            Assert.AreEqual(0, r.Dodano);
            Assert.AreEqual(1, r.Preskoceno);
        }

        // White-box: MC/DC | uslov 3 (validni.Count < 2) istinit: samo jedan odgovor | putanja P10
        [TestMethod]
        public void MCDC_VelikiIf_SamoJedanOdgovor_Preskoceno()
        {
            var r = Pokreni(Csv(Zaglavlje, "Koliko je 2+2?,Cetiri,,,,A,SREDNJE,Matematika"));

            Assert.AreEqual(0, r.Dodano);
            Assert.AreEqual(1, r.Preskoceno);
        }

        // White-box: MC/DC | uslov 4 (!validni.Any(tacan)) istinit: tacan odgovor E ne postoji | putanja P10
        [TestMethod]
        public void MCDC_VelikiIf_TacanOdgovorNePostoji_Preskoceno()
        {
            var r = Pokreni(Csv(Zaglavlje, "Koliko je 2+2?,Tri,Cetiri,Pet,Sest,E,SREDNJE,Matematika"));

            Assert.AreEqual(0, r.Dodano);
            Assert.AreEqual(1, r.Preskoceno);
        }

        // ===================== OSTALE ODLUKE (cvorovi 19-23) =====================

        // White-box: Branch + Condition | cvor 19, uslov Length > 500 istinit | putanja P11
        // Napomena: uslov Length < 1 se ne moze ostvariti jer su prazni odgovori vec odbaceni u validni (IsNullOrWhiteSpace).
        [TestMethod]
        public void Branch_PredugOdgovor_Preskoceno()
        {
            var predugOdgovor = new string('x', 501);
            var r = Pokreni(Csv(Zaglavlje, $"Koliko je 2+2?,{predugOdgovor},Cetiri,Pet,Sest,B,SREDNJE,Matematika"));

            Assert.AreEqual(0, r.Dodano);
            Assert.AreEqual(1, r.Preskoceno);
        }

        // White-box: Branch + Data flow | cvor 21 istinit: nepoznata tezina, tezina dobija vrijednost SREDNJE | putanja P12
        [TestMethod]
        public void Branch_NepoznataTezina_PostavljaSrednje()
        {
            var r = Pokreni(Csv(Zaglavlje, "Koliko je 2+2?,Tri,Cetiri,Pet,Sest,B,NEPOZNATO,Matematika"));

            Assert.AreEqual(1, r.Dodano);
            Assert.AreEqual(Tezina.SREDNJE, r.Pitanja.Single().Tezina);
        }

        // White-box: Branch coverage | cvor 23 istinit: pitanje s istim tekstom vec postoji | putanja P13
        [TestMethod]
        public void Branch_DuplikatPitanja_Preskoceno()
        {
            var postojeca = new List<Pitanje> { new Pitanje { Id = 1, TekstPitanja = "Koliko je 2+2?" } };

            var r = Pokreni(Csv(Zaglavlje, ValidanRed), postojeca: postojeca);

            Assert.AreEqual(0, r.Dodano);
            Assert.AreEqual(1, r.Preskoceno);
            Assert.AreEqual(1, r.Pitanja.Count);
        }

        // ===================== USPJESNA PUTANJA I PETLJA =====================

        // White-box: Statement + Path + Loop + MC/DC bazni slucaj | zaglavlje + jedan ispravan red (2 prolaza kroz petlju) | putanja P1
        // Ovo je i bazni slucaj za MC/DC (svi uslovi lazni) za cvorove 7 i 17.
        [TestMethod]
        public void Statement_Path_Loop_ZaglavljeIJedanIspravanRed_Dodano()
        {
            var r = Pokreni(Csv(Zaglavlje, ValidanRed));

            Assert.IsNull(r.Greska);
            Assert.AreEqual(1, r.Dodano);
            Assert.AreEqual(0, r.Preskoceno);

            var pitanje = r.Pitanja.Single();
            Assert.AreEqual("Koliko je 2+2?", pitanje.TekstPitanja);
            Assert.AreEqual(PredmetId, pitanje.PredmetId);
            Assert.AreEqual(OblastId, pitanje.OblastId);
            Assert.AreEqual(Tezina.SREDNJE, pitanje.Tezina);

            Assert.AreEqual(4, r.Odgovori.Count);
            Assert.IsTrue(r.Odgovori.All(o => o.PitanjeId == pitanje.Id));
            Assert.AreEqual("Cetiri", r.Odgovori.Single(o => o.IsTacan).Tekst);
        }

        // White-box: Loop coverage | m prolaza (zaglavlje + 5 ispravnih razlicitih redova)
        [TestMethod]
        public void Loop_ViseProlaza_PetIspravnihRedova()
        {
            var redovi = new List<string> { Zaglavlje };
            for (var i = 1; i <= 5; i++)
                redovi.Add($"Pitanje broj {i}?,Tri,Cetiri,Pet,Sest,B,SREDNJE,Matematika");

            var r = Pokreni(Csv(redovi.ToArray()));

            Assert.AreEqual(5, r.Dodano);
            Assert.AreEqual(0, r.Preskoceno);
            Assert.AreEqual(20, r.Odgovori.Count);
        }

        // White-box: Loop coverage | veliki broj prolaza (granicni stres test, 500 redova)
        [TestMethod]
        public void Loop_VelikiBroj_PetStotinaRedova()
        {
            var redovi = new List<string> { Zaglavlje };
            for (var i = 1; i <= 500; i++)
                redovi.Add($"Pitanje broj {i}?,Tri,Cetiri,Pet,Sest,B,SREDNJE,Matematika");

            var r = Pokreni(Csv(redovi.ToArray()));

            Assert.AreEqual(500, r.Dodano);
            Assert.AreEqual(0, r.Preskoceno);
        }

        // ===================== DATA FLOW =====================

        // White-box: Data flow | varijabla tacan: definicija (polja[5].Trim().ToUpper()) -> upotreba (validni.Any i IsTacan)
        [TestMethod]
        public void DataFlow_TacanOdgovorMalimSlovom()
        {
            var r = Pokreni(Csv(Zaglavlje, "Koliko je 2+2?,Tri,Cetiri,Pet,Sest,d,SREDNJE,Matematika"));

            Assert.AreEqual(1, r.Dodano);
            Assert.AreEqual("Sest", r.Odgovori.Single(o => o.IsTacan).Tekst);
        }

        // White-box: Data flow | varijable dodano i preskoceno: definicija (inicijalizacija, ++) -> upotreba (return)
        // Redoslijed: ispravan, neispravan, ispravan
        [TestMethod]
        public void DataFlow_Brojaci_MjesaniRedovi()
        {
            var r = Pokreni(Csv(
                Zaglavlje,
                "Prvo pitanje?,Tri,Cetiri,Pet,Sest,B,SREDNJE,Matematika",
                "abc,Tri,Cetiri,Pet,Sest,B,SREDNJE,Matematika",
                "Trece pitanje?,Tri,Cetiri,Pet,Sest,C,SREDNJE,Matematika"));

            Assert.AreEqual(2, r.Dodano);
            Assert.AreEqual(1, r.Preskoceno);
        }
    }
}
