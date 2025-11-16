using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Volo.Abp.Domain.Entities.Auditing;

namespace MOPS.SmartConcrete.Anafs;
public class AnafRegistru : AuditedAggregateRoot<Guid>
{
        public int cui { get; set; }
        public string data { get; set; }
        public string denumire { get; set; }
        public string adresa { get; set; }
        public string nrRegCom { get; set; }
        public string telefon { get; set; }
        public string fax { get; set; }
        public string codPostal { get; set; }
        public string act { get; set; }
        public string stare_inregistrare { get; set; }
        public string data_inregistrare { get; set; }
        public string cod_CAEN { get; set; }
        public string iban { get; set; }
        public bool statusRO_e_Factura { get; set; }

        public bool scpTVA { get; set; }
        public string data_inceput_ScpTVA { get; set; }
        public string data_sfarsit_ScpTVA { get; set; }
        public string data_anul_imp_ScpTVA { get; set; }
        public string mesaj_ScpTVA { get; set; }

        public string dataInceputTvaInc { get; set; }
        public string dataSfarsitTvaInc { get; set; }
        public string dataActualizareTvaInc { get; set; }
        public string dataPublicareTvaInc { get; set; }
        public string tipActTvaInc { get; set; }
        public bool statusTvaIncasare { get; set; }

        public string dataInactivare { get; set; }
        public string dataReactivare { get; set; }
        public string dataPublicare { get; set; }
        public string dataRadiere { get; set; }
        public bool statusInactivi { get; set; }

        public string dataInceputSplitTVA { get; set; }
        public string dataAnulareSplitTVA { get; set; }
        public bool statusSplitTVA { get; set; }

        public string sdenumire_Strada { get; set; }
        public string snumar_Strada { get; set; }
        public string sdenumire_Localitate { get; set; }
        public string scod_Localitate { get; set; }
        public string sdenumire_Judet { get; set; }
        public string scod_Judet { get; set; }
        public string stara { get; set; }
        public string sdetalii_Adresa { get; set; }
        public string scod_Postal { get; set; }

        public string ddenumire_Strada { get; set; }
        public string dnumar_Strada { get; set; }
        public string ddenumire_Localitate { get; set; }
        public string dcod_Localitate { get; set; }
        public string ddenumire_Judet { get; set; }
        public string dcod_Judet { get; set; }
        public string dtara { get; set; }
        public string ddetalii_Adresa { get; set; }
        public string dcod_Postal { get; set; }

        public Guid? CityCodeId { get; set; }
    }
