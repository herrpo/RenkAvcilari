using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RenkAvcilari.Modules
{
    public class NormalTemizleyici : Temizleyici
    {
        public override string TurAdi => "Normal";
        public NormalTemizleyici(Renk renk, int kapasite) :  base (renk, kapasite)
        {

        }

        public override bool GorevBittiMi(OyunAlani alan)
        {
            return base.GorevBittiMi(alan) || alan.KalanRenkSayisi(this.Renk) == 0;
        }


        public override bool HedefMi(Kutu kutu)
        {
            return kutu != null && kutu.Renk == this.Renk;
        }

        public override bool TemizleTekAdim(OyunAlani alan)
        {
            if(Kapasite <= 0)
            {
                return false;
            }

            for (int i = 0; i < alan.SutunSayisi; i++)
            {
                Kutu ondeki = alan.OndekiKutu(i);

                if (HedefMi(ondeki))
                {
                    alan.KutuSil(i);
                    KapasiteAzalt();
                    return true;
                }
            }
            return false;
        }

        public override int Temizle(OyunAlani alan)
        {
            int temizlenen = 0;
            while (Kapasite > 0 && TemizleTekAdim(alan))
            {
                temizlenen++;
            }
            return temizlenen;
        }


    }
}

