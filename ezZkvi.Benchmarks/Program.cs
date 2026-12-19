using System.Text;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;
using ezZkvi.Models;
using ezZkvi.Projekat2;

BenchmarkRunner.Run<ImportCsvBenchmarks>();

[MemoryDiagnoser]
public class ImportCsvBenchmarks
{
    private delegate (string? greska, int dodano, int preskoceno) Varijanta(
        bool predmetPostoji, bool imaPristup, bool oblastValidna,
        Stream? file, long fileLength, int predmetId, int oblastId,
        List<Pitanje> postojecaPitanja, List<Odgovor> sviOdgovori);

    [Params(100, 1000)]
    public int BrojRedova;

    private byte[] _bytes = Array.Empty<byte>();

    [GlobalSetup]
    public void Setup()
    {
        var sb = new StringBuilder();
        sb.AppendLine("TekstPitanja,OdgovorA,OdgovorB,OdgovorC,OdgovorD,Tacan,Tezina,Oblast");

        for (var i = 1; i <= BrojRedova; i++)
        {
            if (i % 10 == 0)
                sb.AppendLine("ab,Tri,Cetiri,Pet,Sest,B,SREDNJE,Matematika"); // neispravan red
            else
                sb.AppendLine($"Pitanje broj {i}?,Odgovor jedan {i},Odgovor dva {i},Odgovor tri {i},Odgovor cetiri {i},B,SREDNJE,Matematika");
        }

        _bytes = Encoding.UTF8.GetBytes(sb.ToString());
    }

    private object Pokreni(Varijanta v) =>
        v(true, true, true, new MemoryStream(_bytes), _bytes.Length, 1, 2, new List<Pitanje>(), new List<Odgovor>());

    [Benchmark(Baseline = true)]
    public object ImportCsv0() => Pokreni(ImportCsvAnaliza.ImportCsv0);

    [Benchmark]
    public object ImportCsv1() => Pokreni(ImportCsvTuning.ImportCsv1);

    [Benchmark]
    public object ImportCsv2() => Pokreni(ImportCsvTuning.ImportCsv2);

    [Benchmark]
    public object ImportCsv3() => Pokreni(ImportCsvTuning.ImportCsv3);

    [Benchmark]
    public object ImportCsv4() => Pokreni(ImportCsvTuning.ImportCsv4);
}
