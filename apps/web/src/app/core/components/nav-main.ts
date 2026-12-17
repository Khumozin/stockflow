import { Component, computed, inject } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { NgIcon, provideIcons } from '@ng-icons/core';
import {
  lucideBanknote,
  lucideBoxes,
  lucideLayoutDashboard,
  lucidePackage,
  lucideTruck,
} from '@ng-icons/lucide';
import { HlmSidebarImports } from '@stockflow/helm/sidebar';
import { AuthService } from '../auth/auth-service';
import { Role } from '../auth/auth.model';

interface NavItem {
  label: string;
  url: string;
  icon: string;
  roles?: Role[];
}

const NAV_ITEMS: NavItem[] = [
  { label: 'Dashboard', url: '/dashboard', icon: 'lucideLayoutDashboard' },
  { label: 'Products', url: '/products', icon: 'lucidePackage' },
  {
    label: 'Suppliers',
    url: '/suppliers',
    icon: 'lucideTruck',
    roles: ['Admin'],
  },
  { label: 'Inventory', url: '/inventory', icon: 'lucideBoxes' },
  {
    label: 'Payments',
    url: '/payments',
    icon: 'lucideBanknote',
    roles: ['Admin'],
  },
];

@Component({
  selector: 'app-nav-main',
  imports: [HlmSidebarImports, NgIcon, RouterLink, RouterLinkActive],
  providers: [
    provideIcons({
      lucideBanknote,
      lucideBoxes,
      lucideLayoutDashboard,
      lucidePackage,
      lucideTruck,
    }),
  ],
  template: `
    <div hlmSidebarGroup>
      <div hlmSidebarGroupLabel>StockFlow</div>
      <div hlmSidebarGroupContent>
        <ul hlmSidebarMenu>
          @for (item of _items(); track item.url) {
            <li hlmSidebarMenuItem>
              <a
                hlmSidebarMenuButton
                [routerLink]="item.url"
                routerLinkActive
                #rla="routerLinkActive"
                [isActive]="rla.isActive">
                <ng-icon [name]="item.icon" />
                <span>{{ item.label }}</span>
              </a>
            </li>
          }
        </ul>
      </div>
    </div>
  `,
  styles: '',
})
export class NavMain {
  readonly #auth = inject(AuthService);
  protected readonly _items = computed(() =>
    NAV_ITEMS.filter(i => !i.roles || this.#auth.hasRole(...i.roles)),
  );
}
