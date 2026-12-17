import { Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { HlmSidebarImports } from '@stockflow/helm/sidebar';
import { Breadcrumb } from './breadcrumb';
import { Sidebar } from './sidebar';
import { ThemeToggle } from './theme-toggle';

@Component({
  selector: 'app-main-layout',
  imports: [HlmSidebarImports, RouterOutlet, Sidebar, Breadcrumb, ThemeToggle],
  template: `
    <div hlmSidebarWrapper>
      <app-sidebar />
      <main hlmSidebarInset>
        <header class="flex h-14 items-center gap-2 border-b px-4">
          <button hlmSidebarTrigger>
            <span class="sr-only">Toggle sidebar</span>
          </button>
          <app-breadcrumb />
          <div class="ml-auto"><app-theme-toggle /></div>
        </header>
        <div class="flex-1 p-4"><router-outlet /></div>
      </main>
    </div>
  `,
  styles: '',
})
export default class MainLayout {}
