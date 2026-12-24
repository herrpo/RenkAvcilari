using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RenkAvcilari.Modules
{
    public class OyunAlani
    {
        private List<Kutu>[] sutunlar;
        private Dictionary<Renk, int> kalanRenk;
        private int sutunSayisi;
        private int satirSayisi;

        public int SutunSayisi => sutunSayisi;
        public int SatirSayisi => satirSayisi;
        public IReadOnlyDictionary<Renk, int> KalanRenk => kalanRenk;

        public int ToplamKalanKutu
        {
            get
            {
                int toplam = 0;
                foreach (var adet in kalanRenk.Values)
                {
                    toplam += adet;
                }
                return toplam;
            }
        }

        public OyunAlani(int satirSayisi, int sutunSayisi, int renkSayisi)
        {
            this.satirSayisi = satirSayisi;
            this.sutunSayisi = sutunSayisi;
            this.sutunlar = new List<Kutu>[sutunSayisi];
            this.kalanRenk = new Dictionary<Renk, int>();

            foreach (Renk r in Enum.GetValues(typeof(Renk)))
            {
                kalanRenk[r] = 0;
            }

            RastgeleOlustur(renkSayisi);
        }


        public static readonly Random Rnd = new Random();

       

        public void RastgeleOlustur(int renkSayisi)
        {
            Renk[] tumRenkler = (Renk[])Enum.GetValues(typeof(Renk));
            int kullanilacakRenk = Math.Min(renkSayisi, tumRenkler.Length);

            foreach (Renk r in tumRenkler)
            {
                kalanRenk[r] = 0;
            }

            for (int c = 0; c < sutunSayisi; c++)
            {
                sutunlar[c] = new List<Kutu>();
                for (int r = 0; r < satirSayisi; r++)
                {
                    Renk secilen = tumRenkler[Rnd.Next(kullanilacakRenk)];
                    sutunlar[c].Add(new Kutu(secilen));
                    kalanRenk[secilen]++;
                }
            }
        }

        public Kutu OndekiKutu(int sutun)
        {
            if (sutun < 0 || sutun >= sutunSayisi || sutunlar[sutun].Count == 0)
            {
                return null;
            }
            return sutunlar[sutun][sutunlar[sutun].Count - 1];
        }

        public Kutu KutuGetir(int satir, int sutun)
        {
            if (sutun < 0 || sutun >= sutunSayisi)
            {
                return null;
            }
            if (satir < 0 || satir >= sutunlar[sutun].Count)
            {
                return null;
            }
            return sutunlar[sutun][satir];
        }

        public void KutuSil(int sutun)
        {
            if (sutun < 0 || sutun >= sutunSayisi || sutunlar[sutun].Count == 0)
            {
                return;
            }

            int sonIndeks = sutunlar[sutun].Count - 1;
            Kutu silinen = sutunlar[sutun][sonIndeks];
            sutunlar[sutun].RemoveAt(sonIndeks);

            if (kalanRenk.ContainsKey(silinen.Renk) && kalanRenk[silinen.Renk] > 0)
            {
                kalanRenk[silinen.Renk]--;
            }
        }

        public int KalanRenkSayisi(Renk renk)
        {
            return kalanRenk.ContainsKey(renk) ? kalanRenk[renk] : 0;
        }

        public int SutunKutuSayisi(int sutun)
        {
            if (sutun < 0 || sutun >= sutunSayisi) return 0;
            return sutunlar[sutun].Count;
        }
    }

}
