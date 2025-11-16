import type { AuditedAggregateRoot } from '../volo/abp/domain/entities/auditing/models';

export interface AnafRegistru extends AuditedAggregateRoot<string> {
  cui: number;
  data?: string;
  denumire?: string;
  adresa?: string;
  nrRegCom?: string;
  telefon?: string;
  fax?: string;
  codPostal?: string;
  act?: string;
  stare_inregistrare?: string;
  data_inregistrare?: string;
  cod_CAEN?: string;
  iban?: string;
  statusRO_e_Factura: boolean;
  scpTVA: boolean;
  data_inceput_ScpTVA?: string;
  data_sfarsit_ScpTVA?: string;
  data_anul_imp_ScpTVA?: string;
  mesaj_ScpTVA?: string;
  dataInceputTvaInc?: string;
  dataSfarsitTvaInc?: string;
  dataActualizareTvaInc?: string;
  dataPublicareTvaInc?: string;
  tipActTvaInc?: string;
  statusTvaIncasare: boolean;
  dataInactivare?: string;
  dataReactivare?: string;
  dataPublicare?: string;
  dataRadiere?: string;
  statusInactivi: boolean;
  dataInceputSplitTVA?: string;
  dataAnulareSplitTVA?: string;
  statusSplitTVA: boolean;
  sdenumire_Strada?: string;
  snumar_Strada?: string;
  sdenumire_Localitate?: string;
  scod_Localitate?: string;
  sdenumire_Judet?: string;
  scod_Judet?: string;
  stara?: string;
  sdetalii_Adresa?: string;
  scod_Postal?: string;
  ddenumire_Strada?: string;
  dnumar_Strada?: string;
  ddenumire_Localitate?: string;
  dcod_Localitate?: string;
  ddenumire_Judet?: string;
  dcod_Judet?: string;
  dtara?: string;
  ddetalii_Adresa?: string;
  dcod_Postal?: string;
  cityCodeId?: string;
}

export interface AnafsAppService_ResponseAnaf {
  succes: boolean;
  cod: number;
  message?: string;
  found: AnafRegistru[];
}
