import { Environment } from '@abp/ng.core';

const baseUrl = 'http://localhost:4200';

const oAuthConfig = {
  issuer: 'http://localhost:22745/',
  redirectUri: baseUrl,
  clientId: 'SmartConcrete_App',
  responseType: 'code',
  scope: 'offline_access SmartConcrete',
  requireHttps: true,
};

export const environment = {
  production: true,
  application: {
    baseUrl,
    name: 'SmartConcrete',
  },
  oAuthConfig,
  apis: {
    default: {
      url: 'http://localhost:22745',
      rootNamespace: 'MOPS.SmartConcrete',
    },
    AbpAccountPublic: {
      url: oAuthConfig.issuer,
      rootNamespace: 'AbpAccountPublic',
    },
  },
  remoteEnv: {
    url: '/getEnvConfig',
    mergeStrategy: 'deepmerge'
  }
} as Environment;
