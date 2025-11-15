using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;

namespace MOPS.SmartConcrete.ClientLists.Dtos {
    public class VerifyCustomerInCH {
        public string PartnerCode { get; set; }
        public string PartnerName { get; set; }
        public string CodFiscal { get; set; }
        public string NrInreg { get; set; }
        public string StareContract { get; set; }
        public string Proba { get; set; }
    }
}
