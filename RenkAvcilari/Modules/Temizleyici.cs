using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RenkAvcilari.Modules
{
   public abstract class Temizleyici : ITemizleyebilir
    {
        private Renk renk;
        private int kapasite;

        public Renk Renk => renk;
        public int Kapasite => kapasite;
        public abstract String TurAdi {  get; }

        protected Temizleyici(Renk renk, int kapasite)
        {
            this.renk = renk;
            this.kapasite = kapasite;
        }

        protected void KapasiteAzalt()
        {
            if (kapasite > 0)
            {
                kapasite--;
            }
        }

        public virtual bool GorevBittiMi(OyunAlani alan)
        {
            return kapasite <= 0;
        }

        public abstract bool HedefMi(Kutu kutu);
        public abstract int Temizle(OyunAlani alan);
        public abstract bool TemizleTekAdim(OyunAlani alan);

        public virtual bool HamleVarMi(OyunAlani alan)
        {
            if (kapasite <= 0) return false;

            for (int i = 0; i < alan.SutunSayisi; i++)
            {
                Kutu ondeki = alan.OndekiKutu(i);
                if (ondeki != null && HedefMi(ondeki))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
