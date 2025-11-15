using System;
using System.ComponentModel.DataAnnotations.Schema;
using Volo.Abp.Domain.Entities.Auditing;

namespace MOPS.SmartConcrete.ClientLists;

    public class ClientList : AuditedAggregateRoot<Guid>
{


        public virtual string NumeClient { get; set; }

        public virtual string LastName { get; set; }
        public virtual string FirstName { get; set; }


        public virtual string E_Mail { get; set; }

        public virtual string Telefon { get; set; }

        public virtual string CodFiscal_CI { get; set; }

        public virtual string NrInreg_CNP { get; set; }


        public virtual string? ObsModifyByContract { get; set; }



        public virtual Guid? PartnerId { get; set; }

        [ForeignKey("PartnerId")]
        public Partners.Partner PartnerFk { get; set; }
    }
