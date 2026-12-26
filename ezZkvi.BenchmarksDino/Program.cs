using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;
using ezZkvi.Models;
using ezZkvi.Projekat2;

BenchmarkRunner.Run<FinishSimulationBenchmarks>(args: args);

// Scenarij: sesija sa BrojPitanja pitanja (po 4 ponuđena odgovora, trećina tačno, trećina netačno, trećina bez odgovora).
// U listi stavki su i stavke 3x više drugih sesija, a lista odgovora sadrži odgovore pitanja iz sesije,
// kao što bi ih vratio upit iz originalne metode.
// Metoda mijenja status sesije, pa se on prije svakog poziva vraća na U_TOKU – inače bi svi pozivi
// osim prvog išli kraćim putem (sesija već završena). Taj trošak je isti za sve verzije.
[MemoryDiagnoser]
public class FinishSimulationBenchmarks
{
    // 5 je stvarna veličina kviza u aplikaciji, 100 i 1000 pokazuju kako metoda skalira
    [Params(5, 100, 1000)]
    public int BrojPitanja;

    private static readonly DateTime Pocetak = new(2026, 12, 20, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Sada = Pocetak.AddMinutes(4);

    private KvizSesija _sesija = null!;
    private readonly List<KvizSesija> _sesije = new();
    private readonly List<KvizSesijaPitanje> _stavke = new();
    private readonly List<Odgovor> _odgovori = new();
    private readonly List<StudentStatistika> _statistike = new();
    private SimulacijaPodaci _podaci = null!;

    [GlobalSetup]
    public void Setup()
    {
        _sesija = new KvizSesija
        {
            ID = 1, StudentId = "s", PredmetId = 7, Status = StatusSesije.U_TOKU,
            DatumPocetka = Pocetak, VremenskoOgranicenje = 10
        };
        _sesije.Add(new KvizSesija { ID = 2, StudentId = "drugi" });
        _sesije.Add(_sesija);

        for (var q = 1; q <= BrojPitanja; q++)
        {
            for (var j = 1; j <= 4; j++)
            {
                _odgovori.Add(new Odgovor { Id = q * 10 + j, PitanjeId = q, Tekst = $"Odgovor {q}.{j}", IsTacan = j == 1 });
            }
        }

        for (var i = 1; i <= BrojPitanja; i++)
        {
            var stavka = new KvizSesijaPitanje
            {
                ID = i, KvizSesijaId = 1, PitanjeId = i, RedniBroj = i,
                Pitanje = new Pitanje { Id = i, TekstPitanja = $"Pitanje {i}" }
            };

            if (i % 3 == 0)
            {
                stavka.OdgovorId = i * 10 + 1; stavka.Odgovor = _odgovori[(i - 1) * 4]; stavka.Tacno = 1; stavka.BrojBodova = 0.1;
            }
            else if (i % 3 == 1)
            {
                stavka.OdgovorId = i * 10 + 2; stavka.Odgovor = _odgovori[(i - 1) * 4 + 1]; stavka.BrojBodova = -0.03;
            }

            _stavke.Add(stavka);
        }

        for (var i = 1; i <= 3 * BrojPitanja; i++)
        {
            _stavke.Add(new KvizSesijaPitanje { ID = 100000 + i, KvizSesijaId = 2 + i % 5, PitanjeId = i % BrojPitanja + 1, RedniBroj = i });
        }

        _podaci = new SimulacijaPodaci
        {
            KvizSesije = _sesije, KvizSesijaPitanja = _stavke, Odgovori = _odgovori, StudentStatistike = _statistike
        };
    }

    [Benchmark(Baseline = true)]
    public object? FinishSimulation0()
    {
        _sesija.Status = StatusSesije.U_TOKU;
        return FinishSimulationAnaliza.FinishSimulation0(1, "s", _sesije, _stavke, _odgovori, _statistike, Sada);
    }

    [Benchmark]
    public object? FinishSimulation1()
    {
        _sesija.Status = StatusSesije.U_TOKU;
        return FinishSimulationTuning.FinishSimulation1(1, "s", _sesije, _stavke, _odgovori, _statistike, Sada);
    }

    [Benchmark]
    public object? FinishSimulation2()
    {
        _sesija.Status = StatusSesije.U_TOKU;
        return FinishSimulationTuning.FinishSimulation2(1, "s", _sesije, _stavke, _odgovori, _statistike, Sada);
    }

    [Benchmark]
    public object? FinishSimulation3()
    {
        _sesija.Status = StatusSesije.U_TOKU;
        return FinishSimulationTuning.FinishSimulation3(1, "s", _sesije, _stavke, _odgovori, _statistike, Sada);
    }

    [Benchmark]
    public object? FinishSimulation4()
    {
        _sesija.Status = StatusSesije.U_TOKU;
        return FinishSimulationRefaktoring.FinishSimulation4(1, "s", _podaci, Sada);
    }
}
