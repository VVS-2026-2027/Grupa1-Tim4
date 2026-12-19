using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using ezZkvi.Models;
using ezZkvi.Projekat2;

namespace ezZkvi.Tests.Projekat2
{
    // Provjera da code tuning nije promijenio ponasanje: sve varijante moraju dati
    // isti rezultat kao baseline ImportCsv0 na istom ulazu.
    [TestClass]
    public class ImportCsvTuningTests
    {
        private const string Zaglavlje = "TekstPitanja,OdgovorA,OdgovorB,OdgovorC,OdgovorD,Tacan,Tezina,Oblast";

        private delegate (string? greska, int dodano, int preskoceno) Varijanta(
            bool predmetPostoji, bool imaPristup, bool oblastValidna,
            Stream? file, long fileLength, int predmetId, int oblastId,
            List<Pitanje> postojecaPitanja, List<Odgovor> sviOdgovori);

        private static string Izvrsi(Varijanta v, string csv)
        {
            var bytes = Encoding.UTF8.GetBytes(csv);
            var pitanja = new List<Pitanje> { new Pitanje { Id = 1, TekstPitanja = "Postojece pitanje?" } };
            var odgovori = new List<Odgovor>();

            var (greska, dodano, preskoceno) = v(true, true, true, new MemoryStream(bytes), bytes.Length, 1, 2, pitanja, odgovori);

            var sb = new StringBuilder();
            sb.Append($"{greska}|{dodano}|{preskoceno}|");
            sb.Append(string.Join(";", pitanja.Select(p => $"{p.Id}:{p.TekstPitanja}:{p.Tezina}")));
            sb.Append('|');
            sb.Append(string.Join(";", odgovori.Select(o => $"{o.PitanjeId}:{o.Tekst}:{o.IsTacan}")));
            return sb.ToString();
        }

        private static IEnumerable<string> Scenariji()
        {
            yield return Zaglavlje;

            yield return string.Join("\n",
                Zaglavlje,
                "Prvo pitanje?,Tri,Cetiri,Pet,Sest,B,SREDNJE,Mat",
                "abc,Tri,Cetiri,Pet,Sest,B,SREDNJE,Mat",
                "Koliko je 2+2?,Tri,Cetiri,Pet,Sest,B",
                "Postojece pitanje?,Tri,Cetiri,Pet,Sest,B,SREDNJE,Mat",
                "Pitanje s nepoznatom tezinom?,Tri,Cetiri,Pet,Sest,c,NEPOZNATO,Mat",
                "Pitanje s dugim odgovorom?," + new string('x', 501) + ",Cetiri,Pet,Sest,B,SREDNJE,Mat",
                "\"Pitanje, sa zarezom?\",\"Odgovor \"\"1\"\"\",Cetiri,,,A,SREDNJE,Mat",
                "Pitanje sa jednim odgovorom?,Tri,,,,A,SREDNJE,Mat",
                "Pitanje bez tacnog?,Tri,Cetiri,Pet,Sest,E,SREDNJE,Mat",
                "Prvo pitanje?,Tri,Cetiri,Pet,Sest,B,SREDNJE,Mat",
                "Pitanje sa praznim A?,,Cetiri,Pet,,C,SREDNJE,Mat",
                "",
                "   ");

            var redovi = new List<string> { Zaglavlje };
            for (var i = 1; i <= 200; i++)
                redovi.Add(i % 10 == 0
                    ? "ab,Tri,Cetiri,Pet,Sest,B,SREDNJE,Mat"
                    : $"Pitanje broj {i}?,Odgovor 1 {i},Odgovor 2 {i},Odgovor 3 {i},Odgovor 4 {i},B,SREDNJE,Mat");
            yield return string.Join("\n", redovi);
        }

        [TestMethod]
        public void ImportCsv1_DajeIsteRezultateKaoBaseline()
        {
            foreach (var csv in Scenariji())
                Assert.AreEqual(Izvrsi(ImportCsvAnaliza.ImportCsv0, csv), Izvrsi(ImportCsvTuning.ImportCsv1, csv));
        }

        [TestMethod]
        public void ImportCsv2_DajeIsteRezultateKaoBaseline()
        {
            foreach (var csv in Scenariji())
                Assert.AreEqual(Izvrsi(ImportCsvAnaliza.ImportCsv0, csv), Izvrsi(ImportCsvTuning.ImportCsv2, csv));
        }

        [TestMethod]
        public void ImportCsv3_DajeIsteRezultateKaoBaseline()
        {
            foreach (var csv in Scenariji())
                Assert.AreEqual(Izvrsi(ImportCsvAnaliza.ImportCsv0, csv), Izvrsi(ImportCsvTuning.ImportCsv3, csv));
        }

        [TestMethod]
        public void ImportCsv4_DajeIsteRezultateKaoBaseline()
        {
            foreach (var csv in Scenariji())
                Assert.AreEqual(Izvrsi(ImportCsvAnaliza.ImportCsv0, csv), Izvrsi(ImportCsvTuning.ImportCsv4, csv));
        }
    }
}
