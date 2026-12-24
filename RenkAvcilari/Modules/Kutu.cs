using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RenkAvcilari.Modules
{
    public class Kutu
    {
        private Renk renk;
        public Renk Renk => renk;

        public Kutu(Renk renk)
        {
            this.renk = renk;
        }
    }
}
