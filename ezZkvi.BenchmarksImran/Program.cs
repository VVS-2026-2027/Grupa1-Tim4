using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;
using ezZkvi.Models;
using ezZkvi.Projekat2;
using ezZkvi.ViewModels;

BenchmarkRunner.Run<SpasiOdgovoreBenchmarks>();

// Najgori slucaj: prva polovina pitanja je zakljucana, a druga otvorena. Forma salje odgovore na sva
// pitanja, a odgovor na prvo otvoreno pitanje je na kraju. Zato petlja prodje kroz sve odgovore i
// izvrse se obje pretrage iz petlje (pretraga stavke i pretraga prvog otvorenog pitanja).
[MemoryDiagnoser]
public class SpasiOdgovoreBenchmarks
{
    // 5 je stvarna velicina kviza u aplikaciji, 100 i 1000 pokazuju kako metoda skalira
    [Params(5, 100, 1000)]
    public int BrojPitanja;

    private static readonly DateTime Pocetak = new(2026, 12, 20, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Sada = Pocetak.AddMinutes(1);

    private readonly List<KvizSesija> _sesije = new();
    private readonly List<KvizSesijaPitanje> _stavke = new();
    private readonly List<Odgovor> _odgovori = new();
    private readonly SimulacijaSubmitViewModel _forma = new() { KvizSesijaId = 1 };
    private KvizSesijaPitanje _prvaOtvorena = null!;

    [GlobalSetup]
    public void Setup()
    {
        _sesije.Add(new KvizSesija
        {
            ID = 1, StudentId = "s", Status = StatusSesije.U_TOKU,
            DatumPocetka = Pocetak, VremenskoOgranicenje = 3
        });

        var zakljucanih = BrojPitanja / 2;

        for (var i = 1; i <= BrojPitanja; i++)
        {
            _stavke.Add(new KvizSesijaPitanje
            {
                KvizSesijaId = 1, PitanjeId = i, RedniBroj = i,
                OdgovorId = i <= zakljucanih ? i * 10 + 1 : null
            });
            for (var j = 1; j <= 4; j++)
                _odgovori.Add(new Odgovor { Id = i * 10 + j, PitanjeId = i, IsTacan = j == 1 });
        }

        for (var i = 1; i <= zakljucanih; i++) DodajOdgovorUFormu(i);
        for (var i = BrojPitanja; i > zakljucanih; i--) DodajOdgovorUFormu(i);

        _prvaOtvorena = _stavke[zakljucanih];
    }

    private void DodajOdgovorUFormu(int pitanjeId) =>
        _forma.Odgovori.Add(new SimulacijaKorisnickiOdgovorViewModel { PitanjeId = pitanjeId, OdgovorId = pitanjeId * 10 + 1 });

    // Metoda zakljuca prvo otvoreno pitanje, pa se ono prije svakog poziva mora ponovo otvoriti.
    // Bez ovoga bi svi pozivi osim prvog mjerili drugi (kraci) put kroz metodu.
    private void OtvoriPitanje()
    {
        _prvaOtvorena.OdgovorId = null;
        _prvaOtvorena.Tacno = 0;
        _prvaOtvorena.BrojBodova = 0;
    }

    [Benchmark(Baseline = true)]
    public IshodSpasavanja SpasiOdgovoreIzForme0()
    {
        OtvoriPitanje();
        return SpasiOdgovoreAnaliza.SpasiOdgovoreIzForme0(_sesije, _stavke, _odgovori, _forma, "s", Sada);
    }

    [Benchmark]
    public IshodSpasavanja SpasiOdgovoreIzForme1()
    {
        OtvoriPitanje();
        return SpasiOdgovoreTuning.SpasiOdgovoreIzForme1(_sesije, _stavke, _odgovori, _forma, "s", Sada);
    }

    [Benchmark]
    public IshodSpasavanja SpasiOdgovoreIzForme2()
    {
        OtvoriPitanje();
        return SpasiOdgovoreTuning.SpasiOdgovoreIzForme2(_sesije, _stavke, _odgovori, _forma, "s", Sada);
    }

    [Benchmark]
    public IshodSpasavanja SpasiOdgovoreIzForme3()
    {
        OtvoriPitanje();
        return SpasiOdgovoreTuning.SpasiOdgovoreIzForme3(_sesije, _stavke, _odgovori, _forma, "s", Sada);
    }

    [Benchmark]
    public IshodSpasavanja SpasiOdgovoreIzForme4()
    {
        OtvoriPitanje();
        return SpasiOdgovoreTuning.SpasiOdgovoreIzForme4(_sesije, _stavke, _odgovori, _forma, "s", Sada);
    }
}
