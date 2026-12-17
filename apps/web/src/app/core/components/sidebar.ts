import { Component } from '@angular/core';
import { HlmSidebarImports } from '@stockflow/helm/sidebar';
import { NavMain } from './nav-main';
import { NavUser } from './nav-user';

@Component({
  selector: 'app-sidebar',
  imports: [HlmSidebarImports, NavMain, NavUser],
  template: `
    <hlm-sidebar>
      <div hlmSidebarHeader>
        <span class="px-2 text-lg font-semibold">StockFlow</span>
      </div>
      <div hlmSidebarContent>
        <app-nav-main />
      </div>
      <div hlmSidebarFooter>
        <app-nav-user />
      </div>
    </hlm-sidebar>
  `,
  styles: '',
})
export class Sidebar {}
