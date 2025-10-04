using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace ÖdemeTakip
{
    enum Durum { Ödendi, Gecikti, Ertelendi, Ödenmedi, AcilÖdenmeli }

    class Ödeme
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Sirket { get; set; } = "";
        public string Fiyat { get; set; } = "";
        public DateTime Tarih { get; set; } = DateTime.UtcNow;
        public Durum Durum { get; set; } = Durum.Ödendi;
        public string Notlar { get; set; } = "";
    }

    class Veri
    {
        const string DosyaAdi = "Ödemeler.json";
        public List<Ödeme> Ödemeler { get; set; } = new();

        public static Veri Yukle()
        {
            if (!File.Exists(DosyaAdi)) return new Veri();
            var json = File.ReadAllText(DosyaAdi, Encoding.UTF8);
            try
            {
                return JsonSerializer.Deserialize<Veri>(json) ?? new Veri();
            }
            catch
            {
                File.Copy(DosyaAdi, DosyaAdi + ".yedek", overwrite: true);
                return new Veri();
            }
        }

        public void Kaydet()
        {
            var ayar = new JsonSerializerOptions { WriteIndented = true };
            File.WriteAllText(DosyaAdi, JsonSerializer.Serialize(this, ayar), Encoding.UTF8);
        }

        public void CsvDisariAktar(string yol = "Ödemeler.csv")
        {
            var satirlar = new List<string> { "Id,Sirket,Fiyat,Tarih,Durum,Notlar" };
            satirlar.AddRange(Ödemeler.Select(b =>
                $"\"{b.Id}\",\"{b.Sirket}\",\"{b.Fiyat}\",\"{b.Tarih:yyyy-MM-dd}\",\"{b.Durum}\",\"{b.Notlar}\""));
            File.WriteAllLines(yol, satirlar, Encoding.UTF8);
        }
    }

    class Program
    {
        static Veri veri = Veri.Yukle();

        static void Main()
        {
            Console.OutputEncoding = Encoding.UTF8;

            while (true)
            {
                MenuGoster();
                var secim = Console.ReadLine()?.Trim().ToLower();
                if (secim == "q" || secim == "çıkış") break;
                KomutCalistir(secim);
            }

            veri.Kaydet();
        }

        static void MenuGoster()
        {
            Console.WriteLine("\n--- Ödeme Takip Uygulaması ---");
            Console.WriteLine("1 - Ödeme ekle");
            Console.WriteLine("2 - Ödemeleri listele");
            Console.WriteLine("3 - Durum güncelle");
            Console.WriteLine("4 - Not düzenle");
            Console.WriteLine("5 - Sil");
            Console.WriteLine("6 - CSV dışa aktar");
            Console.WriteLine("7 - Filtrele (şirket/durum)");
            Console.WriteLine("8 - Çıkış (kaydet)");
            Console.Write("Seçimin: ");
        }

        static void KomutCalistir(string? secim)
        {
            switch (secim)
            {
                case "1": ÖdemeEkle(); break;
                case "2": Listele(); break;
                case "3": DurumGuncelle(); break;
                case "4": NotDuzenle(); break;
                case "5": Sil(); break;
                case "6": DisariAktar(); break;
                case "7": Filtrele(); break;
                default: Console.WriteLine("Geçersiz seçim."); break;
            }
        }

        static void ÖdemeEkle()
        {
            var b = new Ödeme();

            Console.Write("Şirket: ");
            b.Sirket = Console.ReadLine() ?? "";

            Console.Write("Fiyat: ");
            b.Fiyat = Console.ReadLine() ?? "";

            Console.Write("Tarih (boş bırak = bugün): ");
            var giris = Console.ReadLine();
            if (!string.IsNullOrWhiteSpace(giris) && DateTime.TryParse(giris, out var dt))
                b.Tarih = dt;

            Console.WriteLine("Durum (0=Ödendi,1=Gecikti,2=Ertelendi,3=Ödenmedi,4=AcilÖdenmeli): ");
            if (int.TryParse(Console.ReadLine(), out var d) && Enum.IsDefined(typeof(Durum), d))
                b.Durum = (Durum)d;

            Console.Write("Notlar: ");
            b.Notlar = Console.ReadLine() ?? "";

            veri.Ödemeler.Add(b);
            veri.Kaydet();
            Console.WriteLine("Eklendi: " + b.Id);
        }

        static void Listele(IEnumerable<Ödeme>? liste = null)
        {
            var Ödemeler = (liste ?? veri.Ödemeler).OrderByDescending(b => b.Tarih).ToList();
            if (!Ödemeler.Any())
            {
                Console.WriteLine("Kayıt yok.");
                return;
            }

            foreach (var b in Ödemeler)
                Console.WriteLine($"{b.Id} | {b.Sirket} - {b.Fiyat} - {b.Tarih:yyyy-MM-dd} - {b.Durum}");
        }

        static Ödeme? IdIleBul()
        {
            Console.Write("Id gir: ");
            if (!Guid.TryParse(Console.ReadLine(), out var id))
            {
                Console.WriteLine("Geçersiz Id.");
                return null;
            }

            var b = veri.Ödemeler.FirstOrDefault(x => x.Id == id);
            if (b == null)
                Console.WriteLine("Bulunamadı.");
            return b;
        }

        static void DurumGuncelle()
        {
            Listele();
            var b = IdIleBul();
            if (b == null) return;

            Console.WriteLine($"Mevcut durum: {b.Durum}. Yeni durum (0..4): ");
            if (int.TryParse(Console.ReadLine(), out var d) && Enum.IsDefined(typeof(Durum), d))
            {
                b.Durum = (Durum)d;
                veri.Kaydet();
                Console.WriteLine("Güncellendi.");
            }
        }

        static void NotDuzenle()
        {
            Listele();
            var b = IdIleBul();
            if (b == null) return;

            Console.WriteLine("Eski not: " + b.Notlar);
            Console.Write("Yeni not: ");
            b.Notlar = Console.ReadLine() ?? "";

            veri.Kaydet();
            Console.WriteLine("Not güncellendi.");
        }

        static void Sil()
        {
            Listele();
            var b = IdIleBul();
            if (b == null) return;

            Console.Write("Silmek istediğine emin misin? (e/h): ");
            if ((Console.ReadLine() ?? "").ToLower() == "e")
            {
                veri.Ödemeler.Remove(b);
                veri.Kaydet();
                Console.WriteLine("Silindi.");
            }
        }

        static void DisariAktar()
        {
            veri.CsvDisariAktar();
            Console.WriteLine("Ödemeler.csv oluşturuldu.");
        }

        static void Filtrele()
        {
            Console.Write("Şirket filtre: ");
            var s = Console.ReadLine() ?? "";

            Console.Write("Durum filtre (ör: Ertelendi): ");
            var d = Console.ReadLine() ?? "";

           

            var q = veri.Ödemeler.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(s))
                q = q.Where(b => b.Sirket.Contains(s, StringComparison.OrdinalIgnoreCase));

            if (!string.IsNullOrWhiteSpace(d) && Enum.TryParse<Durum>(d, true, out var dr))
                q = q.Where(b => b.Durum == dr);

           

            Listele(q);
        }
    }
}
