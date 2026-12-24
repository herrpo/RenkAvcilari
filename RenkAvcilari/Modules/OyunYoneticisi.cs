using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RenkAvcilari.Modules
{
    public class OyunYoneticisi
    {
        private OyunAlani alan;
        private List<Temizleyici> aktif;
        private Queue<Temizleyici> bekleyen;
        private int skor;
        private int hamleSayisi;
        private int kalanSure;
        private const int MAX_AKTIF = 5;

        public OyunAlani Alan => alan;
        public List<Temizleyici> Aktif => aktif;
        public Queue<Temizleyici> Bekleyen => bekleyen;
        public int Skor => skor;
        public int HamleSayisi => hamleSayisi;
        public int KalanSure => kalanSure;

        public OyunYoneticisi()
        {
            aktif = new List<Temizleyici>();
            bekleyen = new Queue<Temizleyici>();
            YeniOyun(1);
        }

        public void YeniOyun(int seviye)
        {
            int satir = 5, sutun = 5, renkSayisi = 4, jokerSayisi = 1, bombaSayisi = 1;
            kalanSure = 120;

            if (seviye == 2)
            {
                satir = 6;
                sutun = 7;
                renkSayisi = 5;
                jokerSayisi = 2;
                bombaSayisi = 1;
                kalanSure = 150;
            }
            else if (seviye == 3)
            {
                satir = 7;
                sutun = 7;
                renkSayisi = 5;
                jokerSayisi = 1;
                bombaSayisi = 1;
                kalanSure = 120;
            }

            alan = new OyunAlani(satir, sutun, renkSayisi);
            aktif = new List<Temizleyici>();
            bekleyen = new Queue<Temizleyici>();
            skor = 0;
            hamleSayisi = 0;

            TemizleyiciHavuzuOlustur(jokerSayisi, bombaSayisi);
            AktifSlotlariDoldur();
        }

        private void TemizleyiciHavuzuOlustur(int jokerSayisi, int bombaSayisi)
        {
            List<Temizleyici> havuz = new List<Temizleyici>();

            foreach (var pair in alan.KalanRenk)
            {
                int gereken = pair.Value;
                while (gereken > 0)
                {
                    int kap = Math.Min(gereken, OyunAlani.Rnd.Next(3, 7));
                    havuz.Add(new NormalTemizleyici(pair.Key, kap));
                    gereken -= kap;
                }
            }

            for (int i = 0; i < jokerSayisi; i++)
            {
                havuz.Add(new JokerTemizleyici(OyunAlani.Rnd.Next(2, 4)));
            }

            for (int i = 0; i < bombaSayisi; i++)
            {
                havuz.Add(new BombaTemizleyici());
            }

            havuz = havuz.OrderBy(x => OyunAlani.Rnd.Next()).ToList();

            foreach (Temizleyici t in havuz)
            {
                bekleyen.Enqueue(t);
            }
        }

        public void AktifSlotlariDoldur()
        {
            for (int i = aktif.Count - 1; i >= 0; i--)
            {
                if (aktif[i].GorevBittiMi(alan))
                {
                    aktif.RemoveAt(i);
                }
            }

            while (aktif.Count < MAX_AKTIF && bekleyen.Count > 0)
            {
                Temizleyici yeni = bekleyen.Dequeue();
                if (!yeni.GorevBittiMi(alan))
                {
                    aktif.Add(yeni);
                }
            }
        }

        public void PuanEkle(int kutuSayisi)
        {
            skor += kutuSayisi * 10;
        }

        public void HamleArtir()
        {
            hamleSayisi++;
        }

        public void SureAzalt()
        {
            if (kalanSure > 0)
            {
                kalanSure--;
            }
        }

        public void SureBonusuEkle()
        {
            skor += kalanSure * 10;
        }

        public bool KazandiMi()
        {
            return alan.ToplamKalanKutu == 0;
        }

        public bool KaybettiMi()
        {
            if (KazandiMi()) return false;
            if (kalanSure <= 0) return true;

            foreach (Temizleyici t in aktif)
            {
                if (t.HamleVarMi(alan))
                {
                    return false;
                }
            }
            return true;
        }

        public string RutbeGetir()
        {
            if (skor >= 700) return "Renk Ustası";
            if (skor >= 500) return "Usta Avcı";
            if (skor >= 300) return "Çırak Avcı";
            return "Acemi";
        }
    }
}