using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RenkAvcilari.Modules
{
    public class BombaTemizleyici : Temizleyici
    {
        public override string TurAdi => "BOMBA";

        public BombaTemizleyici() : base(Renk.Kirmizi, 1)
        {
        }

        public override bool HedefMi(Kutu kutu)
        {
            return kutu != null;
        }

        public override bool TemizleTekAdim(OyunAlani alan)
        {
            return Temizle(alan) > 0;
        }

        public override int Temizle(OyunAlani alan)
        {
            if (Kapasite <= 0)
            {
                return 0;
            }

            int temizlenen = 0;
            for (int i = 0; i < alan.SutunSayisi; i++)
            {
                if (alan.OndekiKutu(i) != null)
                {
                    alan.KutuSil(i);
                    temizlenen++;
                }
            }

            if (temizlenen > 0)
            {
                KapasiteAzalt();
            }

            return temizlenen;
        }
    }
}
