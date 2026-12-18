import { bootstrapApplication } from '@angular/platform-browser';
import { App } from './app/app';
import { appConfig } from './app/app.config';
import { hideSplash } from './app/shared/utils/splash';

bootstrapApplication(App, appConfig)
  .then(() => hideSplash())
  // Never leave the user staring at the splash if the app failed to start.
  .catch(err => {
    hideSplash();
    console.error(err);
  });
