import { mergeApplicationConfig, ApplicationConfig } from '@angular/core';
import { appConfig } from './app.config';

const serverConfig: ApplicationConfig = {
  providers: [
    // SSR disabled - using client-side rendering only
  ]
};

export const config = mergeApplicationConfig(appConfig, serverConfig);
