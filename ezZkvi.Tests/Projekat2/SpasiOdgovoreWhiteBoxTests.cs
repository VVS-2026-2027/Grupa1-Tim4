using ezZkvi.Models;
using ezZkvi.Projekat2;
using ezZkvi.ViewModels;

namespace ezZkvi.Tests.Projekat2
{
    [TestClass]
    public class SpasiOdgovoreWhiteBoxTests
    {
        private static readonly DateTime Pocetak = new(2026, 12, 20, 10, 0, 0, DateTimeKind.Utc);

        // Pocetno stanje: jedna aktivna sesija (3 minute) sa otvorenim pitanjima 1, 2, 3...
        // Pitanje n ima tacan odgovor Id = n * 10 + 1 i netacan Id = n * 10 + 2.
        private sealed class Podaci
        {
            public KvizSesija Sesija { get; }
            public List<KvizSesija> Sesije { get; }
            public List<KvizSesijaPitanje> Stavke { get; } = new();
            public List<Odgovor> SviOdgovori { get; } = new();
            public SimulacijaSubmitViewModel Forma { get; } = new() { KvizSesijaId = 1 };
            public string UserId { get; set; } = "student-1";
            public DateTime Sada { get; set; } = Pocetak.AddMinutes(1);

            public Podaci(int brojPitanja = 3)
            {
                Sesija = new KvizSesija
                {
                    ID = 1, StudentId = "student-1", Status = StatusSesije.U_TOKU,
                    DatumPocetka = Pocetak, VremenskoOgranicenje = 3
                };
                Sesije = new List<KvizSesija> { Sesija };

                for (var i = 1; i <= brojPitanja; i++)
                {
                    Stavke.Add(new KvizSesijaPitanje { KvizSesijaId = 1, PitanjeId = i, RedniBroj = i });
                    SviOdgovori.Add(new Odgovor { Id = i * 10 + 1, PitanjeId = i, IsTacan = true });
                    SviOdgovori.Add(new Odgovor { Id = i * 10 + 2, PitanjeId = i, IsTacan = false });
                }
            }

            public void Odgovori(int pitanjeId, int? odgovorId) =>
                Forma.Odgovori.Add(new SimulacijaKorisnickiOdgovorViewModel { PitanjeId = pitanjeId, OdgovorId = odgovorId });

            public IshodSpasavanja Pokreni() =>
                SpasiOdgovoreAnaliza.SpasiOdgovoreIzForme0(Sesije, Stavke, SviOdgovori, Forma, UserId, Sada);

            public void ProvjeriDaNistaNijeUpisano()
            {
                Assert.IsTrue(Stavke.All(s => s.OdgovorId == null && s.Tacno == 0 && s.BrojBodova == 0));
            }
        }

        // White-box: Condition coverage | čvor 1, uslov ID == KvizSesijaId netačan | putanja P1
        [TestMethod]
        public void Condition_PogresanIdSesije_NemaPodataka()
        {
            var p = new Podaci();
            p.Odgovori(1, 11);
            p.Forma.KvizSesijaId = 99;

            Assert.AreEqual(IshodSpasavanja.NemaPodataka, p.Pokreni());
            p.ProvjeriDaNistaNijeUpisano();
        }

        // White-box: Condition coverage | čvor 1, uslov StudentId == userId netačan (tuđa sesija) | putanja P1
        [TestMethod]
        public void Condition_TudjaSesija_NemaPodataka()
        {
            var p = new Podaci();
            p.Odgovori(1, 11);
            p.UserId = "drugi-student";

            Assert.AreEqual(IshodSpasavanja.NemaPodataka, p.Pokreni());
            p.ProvjeriDaNistaNijeUpisano();
        }

        // White-box: Condition coverage | čvor 1, uslov Status == U_TOKU netačan | putanja P1
        [TestMethod]
        public void Condition_ZavrsenaSesija_NemaPodataka()
        {
            var p = new Podaci();
            p.Odgovori(1, 11);
            p.Sesija.Status = StatusSesije.ZAVRSEN;

            Assert.AreEqual(IshodSpasavanja.NemaPodataka, p.Pokreni());
            p.ProvjeriDaNistaNijeUpisano();
        }

        // White-box: Branch + MC/DC | čvor 2, samo uslov A (sesija == null) tačan | putanja P1
        [TestMethod]
        public void Branch_MCDC_NemaSesije_NemaPodataka()
        {
            var p = new Podaci();
            p.Odgovori(1, 11);
            p.Sesije.Clear();

            Assert.AreEqual(IshodSpasavanja.NemaPodataka, p.Pokreni());
            p.ProvjeriDaNistaNijeUpisano();
        }

        // White-box: MC/DC | čvor 2, samo uslov B (Odgovori == null) tačan | putanja P1
        [TestMethod]
        public void MCDC_OdgovoriNull_NemaPodataka()
        {
            var p = new Podaci();
            p.Forma.Odgovori = null!;

            Assert.AreEqual(IshodSpasavanja.NemaPodataka, p.Pokreni());
            p.ProvjeriDaNistaNijeUpisano();
        }

        // White-box: MC/DC | čvor 2, samo uslov C (Count == 0) tačan | putanja P1
        [TestMethod]
        public void MCDC_PraznaListaOdgovora_NemaPodataka()
        {
            var p = new Podaci();
            p.Forma.Odgovori.Clear();

            Assert.AreEqual(IshodSpasavanja.NemaPodataka, p.Pokreni());
            p.ProvjeriDaNistaNijeUpisano();
        }

        // White-box: Branch coverage | čvor 4 tačan, granična vrijednost sada == deadline | putanja P2
        [TestMethod]
        public void Branch_TacnoNaIstekuVremena_VrijemeIsteklo()
        {
            var p = new Podaci();
            p.Odgovori(1, 11);
            p.Sada = Pocetak.AddMinutes(3);

            Assert.AreEqual(IshodSpasavanja.VrijemeIsteklo, p.Pokreni());
            p.ProvjeriDaNistaNijeUpisano();
        }

        // White-box: Branch coverage | čvor 4 netačan, granična vrijednost: sekunda prije isteka | putanja P7
        [TestMethod]
        public void Branch_SekundaPrijeIsteka_Spaseno()
        {
            var p = new Podaci();
            p.Odgovori(1, 11);
            p.Sada = Pocetak.AddMinutes(3).AddSeconds(-1);

            Assert.AreEqual(IshodSpasavanja.Spaseno, p.Pokreni());
        }

        // White-box: Branch coverage | čvor 7 tačan: nijedan odgovor nema OdgovorId | putanja P3
        [TestMethod]
        public void Branch_SviOdgovoriPrazni_NemaValidnihOdgovora()
        {
            var p = new Podaci();
            p.Odgovori(1, null);
            p.Odgovori(2, null);

            Assert.AreEqual(IshodSpasavanja.NemaValidnihOdgovora, p.Pokreni());
            p.ProvjeriDaNistaNijeUpisano();
        }

        // White-box: Branch + MC/DC | čvor 11, samo uslov A (sesijaPitanje == null) tačan | putanja P4
        [TestMethod]
        public void Branch_MCDC_PitanjeNijeUSesiji_NistaSpaseno()
        {
            var p = new Podaci();
            p.Odgovori(99, 11);

            Assert.AreEqual(IshodSpasavanja.NistaSpaseno, p.Pokreni());
            p.ProvjeriDaNistaNijeUpisano();
        }

        // White-box: MC/DC | čvor 11, uslov B (zaključano) tačan jer pitanje već ima odgovor | putanja P4
        [TestMethod]
        public void MCDC_PitanjeVecOdgovoreno_NeMijenjaOdgovor()
        {
            var p = new Podaci();
            p.Stavke[0].OdgovorId = 12;
            p.Odgovori(1, 11);

            Assert.AreEqual(IshodSpasavanja.NistaSpaseno, p.Pokreni());
            Assert.AreEqual(12, p.Stavke[0].OdgovorId);
        }

        // White-box: MC/DC | čvor 11, uslov B (zaključano) tačan jer je pitanje preskočeno (Tacno == -1) | putanja P4
        [TestMethod]
        public void MCDC_PitanjePreskoceno_NistaSpaseno()
        {
            var p = new Podaci();
            p.Stavke[0].Tacno = -1;
            p.Odgovori(1, 11);

            Assert.AreEqual(IshodSpasavanja.NistaSpaseno, p.Pokreni());
            Assert.IsNull(p.Stavke[0].OdgovorId);
        }

        // White-box: Branch coverage | čvor 12 tačan: odgovoreno je drugo pitanje, a prvo je još otvoreno | putanja P5
        [TestMethod]
        public void Branch_PreskakanjeRedoslijeda_NistaSpaseno()
        {
            var p = new Podaci();
            p.Odgovori(2, 21);

            Assert.AreEqual(IshodSpasavanja.NistaSpaseno, p.Pokreni());
            p.ProvjeriDaNistaNijeUpisano();
        }

        // White-box: Branch coverage | čvor 13 tačan: odgovor s tim Id ne postoji | putanja P6
        [TestMethod]
        public void Branch_NepostojeciOdgovor_NistaSpaseno()
        {
            var p = new Podaci();
            p.Odgovori(1, 999);

            Assert.AreEqual(IshodSpasavanja.NistaSpaseno, p.Pokreni());
            p.ProvjeriDaNistaNijeUpisano();
        }

        // White-box: Condition coverage | čvor 13: Id postoji, ali odgovor pripada drugom pitanju | putanja P6
        [TestMethod]
        public void Condition_OdgovorDrugogPitanja_NistaSpaseno()
        {
            var p = new Podaci();
            p.Odgovori(1, 21);

            Assert.AreEqual(IshodSpasavanja.NistaSpaseno, p.Pokreni());
            p.ProvjeriDaNistaNijeUpisano();
        }

        // White-box: Statement + Path | čvorovi 14 i 17 tačni: tačan odgovor nosi 0,1 bod | putanja P7
        [TestMethod]
        public void Statement_Path_TacanOdgovor_UpisujePozitivneBodove()
        {
            var p = new Podaci();
            p.Odgovori(1, 11);

            Assert.AreEqual(IshodSpasavanja.Spaseno, p.Pokreni());
            Assert.AreEqual(11, p.Stavke[0].OdgovorId);
            Assert.AreEqual(1, p.Stavke[0].Tacno);
            Assert.AreEqual(0.1, p.Stavke[0].BrojBodova);
        }

        // White-box: Statement + Path | čvorovi 14 i 17 netačni: netačan odgovor nosi -0,03 boda | putanja P8
        [TestMethod]
        public void Statement_Path_NetacanOdgovor_UpisujeNegativneBodove()
        {
            var p = new Podaci();
            p.Odgovori(1, 12);

            Assert.AreEqual(IshodSpasavanja.Spaseno, p.Pokreni());
            Assert.AreEqual(12, p.Stavke[0].OdgovorId);
            Assert.AreEqual(0, p.Stavke[0].Tacno);
            Assert.AreEqual(-0.03, p.Stavke[0].BrojBodova);
        }

        // White-box: Loop coverage | dva prolaza: prvi continue (zaključano), drugi upis | putanja P4 pa P7
        [TestMethod]
        public void Loop_DvaProlaza_SpasavaDrugoPitanje()
        {
            var p = new Podaci();
            p.Stavke[0].OdgovorId = 11;
            p.Odgovori(1, 11);
            p.Odgovori(2, 21);

            Assert.AreEqual(IshodSpasavanja.Spaseno, p.Pokreni());
            Assert.AreEqual(21, p.Stavke[1].OdgovorId);
        }

        // White-box: Loop coverage | break: poslije prvog upisa petlja staje, drugo pitanje ostaje otvoreno | putanja P7
        [TestMethod]
        public void Loop_BreakPoslijeUpisa_SpasavaSamoJedanOdgovor()
        {
            var p = new Podaci();
            p.Odgovori(1, 11);
            p.Odgovori(2, 21);

            Assert.AreEqual(IshodSpasavanja.Spaseno, p.Pokreni());
            Assert.AreEqual(11, p.Stavke[0].OdgovorId);
            Assert.IsNull(p.Stavke[1].OdgovorId);
        }

        // White-box: Loop coverage | veliki broj prolaza: 500 pitanja, otvoreno je samo zadnje | P4 x 499, pa P7
        [TestMethod]
        public void Loop_PetStotinaProlaza_SpasavaZadnjePitanje()
        {
            var p = new Podaci(brojPitanja: 500);
            for (var i = 1; i <= 500; i++)
            {
                p.Odgovori(i, i * 10 + 1);
                if (i < 500) p.Stavke[i - 1].OdgovorId = i * 10 + 1;
            }

            Assert.AreEqual(IshodSpasavanja.Spaseno, p.Pokreni());
            Assert.AreEqual(5001, p.Stavke[499].OdgovorId);
        }

        // White-box: Data flow | validniOdgovori: definicija (GroupBy + Last) -> upotreba u petlji, važi zadnji odgovor | putanja P8
        [TestMethod]
        public void DataFlow_DvaOdgovoraNaIstoPitanje_VaziZadnji()
        {
            var p = new Podaci();
            p.Odgovori(1, 11);
            p.Odgovori(1, 12);

            Assert.AreEqual(IshodSpasavanja.Spaseno, p.Pokreni());
            Assert.AreEqual(12, p.Stavke[0].OdgovorId);
        }

        // White-box: Data flow | stavke: definicija (OrderBy) -> upotreba u čvoru 12, redoslijed određuje RedniBroj, a ne lista | putanja P7
        [TestMethod]
        public void DataFlow_StavkeNisuSortirane_PrvoPitanjePoRednomBroju()
        {
            var p = new Podaci();
            p.Stavke.Reverse();
            p.Odgovori(1, 11);

            Assert.AreEqual(IshodSpasavanja.Spaseno, p.Pokreni());
            Assert.AreEqual(11, p.Stavke.Single(s => s.PitanjeId == 1).OdgovorId);
        }

        // White-box: Data flow | stavke: definicija (Where po KvizSesijaId) -> upotreba, stavke druge sesije se ne diraju | putanja P7
        [TestMethod]
        public void DataFlow_StavkeDrugeSesije_OstajuNetaknute()
        {
            var p = new Podaci();
            p.Stavke.Insert(0, new KvizSesijaPitanje { KvizSesijaId = 2, PitanjeId = 1, RedniBroj = 1 });
            p.Odgovori(1, 11);

            Assert.AreEqual(IshodSpasavanja.Spaseno, p.Pokreni());
            Assert.IsNull(p.Stavke[0].OdgovorId);
            Assert.AreEqual(11, p.Stavke[1].OdgovorId);
        }
    }
}
