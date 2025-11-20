using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using RestSharp;
using Microsoft.Extensions.Configuration;
using System.Reflection;
using Volo.Abp.Domain.Repositories;
using MOPS.SmartConcrete.NomenclatureCities;
using Volo.Abp.Application.Services;



namespace MOPS.SmartConcrete.Anafs {

    public class AnafsAppService : ApplicationService, IAnafRegistruAppService
    {
        private readonly IRepository<AnafRegistru,Guid> _anafRepository;
        private readonly IRepository<NomenclatureCity,Guid> _nomenclatureCityRepository;
        private readonly IConfiguration _configuration;
        public AnafsAppService(
            IRepository<AnafRegistru, Guid> anafRepository,
            IRepository<NomenclatureCity, Guid> nomenclatureCityRepository,
            IConfiguration configuration)
        {
            _anafRepository = anafRepository;
            _configuration = configuration;
            _nomenclatureCityRepository = nomenclatureCityRepository;
        }



        public async Task<ResponseAnaf> GetReport(string Cui) {
            try {
                Cui = Cui.Replace(" ", "");
                Cui = Cui.ToUpper();
                if (Cui.IndexOf("RO") == 0) {
                    Cui = Cui.Replace("RO", "");
                }
                ResponseAnaf response = new ResponseAnaf();
                var anafAPi = _configuration["App:APIList:WebServicespAnaf"];
                var client = new RestClient(anafAPi);
                var request = new RestRequest();
                request.AddHeader("Content-Type", "application/json");
                var body = "[{\"cui\": " + Cui + " ,\"data\": \"" + DateTime.Now.ToString("yyyy-MM-dd") + "\"}]";
                request.AddParameter("application/json", body, ParameterType.RequestBody);
                var responseAnaf = await client.PostAsync<Root>(request);
                if (responseAnaf.cod == 200 || responseAnaf.cod == 0 ) {
                    foreach (var resp in responseAnaf.found) {
                        AnafRegistru insertNew = new AnafRegistru();

                        insertNew.act = resp.date_generale.act;
                        insertNew.cui = resp.date_generale.cui;
                        insertNew.data = resp.date_generale.data;
                        insertNew.denumire = resp.date_generale.denumire;
                        insertNew.adresa = resp.date_generale.adresa;
                        insertNew.nrRegCom = resp.date_generale.nrRegCom;
                        insertNew.telefon = resp.date_generale.telefon;
                        insertNew.fax = resp.date_generale.fax;
                        insertNew.codPostal = resp.date_generale.codPostal;
                        insertNew.stare_inregistrare = resp.date_generale.stare_inregistrare;
                        insertNew.data_inregistrare = resp.date_generale.data_inregistrare;
                        insertNew.cod_CAEN = resp.date_generale.cod_CAEN;
                        insertNew.iban = resp.date_generale.iban;
                        insertNew.statusRO_e_Factura = resp.date_generale.statusRO_e_Factura;
                        insertNew.scpTVA = resp.inregistrare_scop_Tva.scpTVA;
                        if (resp.inregistrare_scop_Tva.perioade_TVA.Count>0)
                        {
                            insertNew.data_inceput_ScpTVA = resp.inregistrare_scop_Tva.perioade_TVA[0].data_inceput_ScpTVA;
                            insertNew.data_sfarsit_ScpTVA = resp.inregistrare_scop_Tva.perioade_TVA[0].data_sfarsit_ScpTVA;
                            insertNew.data_anul_imp_ScpTVA = resp.inregistrare_scop_Tva.perioade_TVA[0].data_anul_imp_ScpTVA;
                            insertNew.mesaj_ScpTVA = resp.inregistrare_scop_Tva.perioade_TVA[0].mesaj_ScpTVA;
                        }
          
                        insertNew.dataInceputTvaInc = resp.inregistrare_RTVAI.dataInceputTvaInc;
                        insertNew.dataSfarsitTvaInc = resp.inregistrare_RTVAI.dataSfarsitTvaInc;
                        insertNew.dataActualizareTvaInc = resp.inregistrare_RTVAI.dataActualizareTvaInc;
                        insertNew.dataPublicareTvaInc = resp.inregistrare_RTVAI.dataPublicareTvaInc;
                        insertNew.tipActTvaInc = resp.inregistrare_RTVAI.tipActTvaInc;
                        insertNew.statusTvaIncasare = resp.inregistrare_RTVAI.statusTvaIncasare;
                        insertNew.dataInactivare = resp.stare_inactiv.dataInactivare;
                        insertNew.dataReactivare = resp.stare_inactiv.dataReactivare;
                        insertNew.dataPublicare = resp.stare_inactiv.dataPublicare;
                        insertNew.dataRadiere = resp.stare_inactiv.dataRadiere;
                        insertNew.statusInactivi = resp.stare_inactiv.statusInactivi;
                        insertNew.dataInceputSplitTVA = resp.inregistrare_SplitTVA.dataInceputSplitTVA;
                        insertNew.dataAnulareSplitTVA = resp.inregistrare_SplitTVA.dataAnulareSplitTVA;
                        insertNew.statusSplitTVA = resp.inregistrare_SplitTVA.statusSplitTVA;
                        insertNew.sdenumire_Strada = resp.adresa_sediu_social.sdenumire_Strada;
                        insertNew.snumar_Strada = resp.adresa_sediu_social.snumar_Strada;
                        insertNew.sdenumire_Localitate = resp.adresa_sediu_social.sdenumire_Localitate;
                        insertNew.scod_Localitate = resp.adresa_sediu_social.scod_Localitate;
                        insertNew.sdenumire_Judet = resp.adresa_sediu_social.sdenumire_Judet;
                        insertNew.scod_Judet = resp.adresa_sediu_social.scod_Judet;
                        insertNew.stara = resp.adresa_sediu_social.stara;
                        insertNew.sdetalii_Adresa = resp.adresa_sediu_social.sdetalii_Adresa;
                        insertNew.scod_Postal = resp.adresa_sediu_social.scod_Postal;
                        insertNew.ddenumire_Strada = resp.adresa_domiciliu_fiscal.ddenumire_Strada;
                        insertNew.dnumar_Strada = resp.adresa_domiciliu_fiscal.dnumar_Strada;
                        insertNew.ddenumire_Localitate = resp.adresa_domiciliu_fiscal.ddenumire_Localitate;
                        insertNew.dcod_Localitate = resp.adresa_domiciliu_fiscal.dcod_Localitate;
                        insertNew.ddenumire_Judet = resp.adresa_domiciliu_fiscal.ddenumire_Judet;
                        insertNew.dcod_Judet = resp.adresa_domiciliu_fiscal.dcod_Judet;
                        insertNew.dtara = resp.adresa_domiciliu_fiscal.dtara;
                        insertNew.ddetalii_Adresa = resp.adresa_domiciliu_fiscal.ddetalii_Adresa;
                        insertNew.dcod_Postal = resp.adresa_domiciliu_fiscal.dcod_Postal;

                        var city = await _nomenclatureCityRepository.GetAsync(t => t.cod == Convert.ToInt32(insertNew.dcod_Localitate) && t.jud_cod == Convert.ToInt32(insertNew.dcod_Judet));
                        insertNew.CityCodeId = city.Id;
                       
                        response.found = new List<AnafRegistru> { insertNew };
                        await _anafRepository.InsertAsync(insertNew);
                    }
                }
                response.cod = responseAnaf.cod;
                response.Succes = true;
                return response;
            } catch (Exception ex) {
                ResponseAnaf response = new ResponseAnaf();
                response.message = "Nu au putut fi preluate informatiile de la ANAF";
                response.Succes = false;
                return response;
            }
        }


        static TOut MapObjects<TIn, TOut>(TIn source) where TOut : new() {
            TOut destination = new TOut();

            foreach (PropertyInfo sourceProperty in typeof(TIn).GetProperties()) {
                PropertyInfo destinationProperty = typeof(TOut).GetProperty(sourceProperty.Name);
                if (destinationProperty != null && destinationProperty.CanWrite) {
                    destinationProperty.SetValue(destination, sourceProperty.GetValue(source));
                }
            }

            return destination;
        }



        public class ResponseAnaf {
            public bool Succes { get; set; }
            public int cod { get; set; }
            public string message { get; set; }

            public List<AnafRegistru> found { get; set; }
        }



        public class AdresaDomiciliuFiscal {
            public string ddenumire_Strada { get; set; }
            public string dnumar_Strada { get; set; }
            public string ddenumire_Localitate { get; set; }
            public string dcod_Localitate { get; set; }
            public string ddenumire_Judet { get; set; }
            public string dcod_Judet { get; set; }
            public string dcod_JudetAuto { get; set; }
            public string dtara { get; set; }
            public string ddetalii_Adresa { get; set; }
            public string dcod_Postal { get; set; }
        }

        public class AdresaSediuSocial {
            public string sdenumire_Strada { get; set; }
            public string snumar_Strada { get; set; }
            public string sdenumire_Localitate { get; set; }
            public string scod_Localitate { get; set; }
            public string sdenumire_Judet { get; set; }
            public string scod_Judet { get; set; }
            public string scod_JudetAuto { get; set; }
            public string stara { get; set; }
            public string sdetalii_Adresa { get; set; }
            public string scod_Postal { get; set; }
        }

        public class DateGenerale {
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
            public string organFiscalCompetent { get; set; }
            public string forma_de_proprietate { get; set; }
            public string forma_organizare { get; set; }
            public string forma_juridica { get; set; }
        }

        public class Found {
            public DateGenerale date_generale { get; set; }
            public InregistrareScopTva inregistrare_scop_Tva { get; set; }
            public InregistrareRTVAI inregistrare_RTVAI { get; set; }
            public StareInactiv stare_inactiv { get; set; }
            public InregistrareSplitTVA inregistrare_SplitTVA { get; set; }
            public AdresaSediuSocial adresa_sediu_social { get; set; }
            public AdresaDomiciliuFiscal adresa_domiciliu_fiscal { get; set; }
        }

        public class InregistrareRTVAI {
            public string dataInceputTvaInc { get; set; }
            public string dataSfarsitTvaInc { get; set; }
            public string dataActualizareTvaInc { get; set; }
            public string dataPublicareTvaInc { get; set; }
            public string tipActTvaInc { get; set; }
            public bool statusTvaIncasare { get; set; }
        }

        public class InregistrareScopTva {
            public bool scpTVA { get; set; }
            public List<PerioadeTVA> perioade_TVA { get; set; }
        }

        public class InregistrareSplitTVA {
            public string dataInceputSplitTVA { get; set; }
            public string dataAnulareSplitTVA { get; set; }
            public bool statusSplitTVA { get; set; }
        }

        public class PerioadeTVA {
            public string data_inceput_ScpTVA { get; set; }
            public string data_sfarsit_ScpTVA { get; set; }
            public string data_anul_imp_ScpTVA { get; set; }
            public string mesaj_ScpTVA { get; set; }
        }

        public class Root {
            public int cod { get; set; }
            public string message { get; set; }
            public List<Found> found { get; set; }
            public List<object> notFound { get; set; }
        }

        public class StareInactiv {
            public string dataInactivare { get; set; }
            public string dataReactivare { get; set; }
            public string dataPublicare { get; set; }
            public string dataRadiere { get; set; }
            public bool statusInactivi { get; set; }
        }

    }
}