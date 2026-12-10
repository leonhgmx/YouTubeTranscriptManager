import { Routes } from '@angular/router';
import { TranscriptPage } from './features/transcript/pages/transcript-page/transcript-page';

export const routes: Routes = [
  { path: '', component: TranscriptPage },
  { path: '**', redirectTo: '' },
];
