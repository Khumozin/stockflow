import { Component, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import {
  ActivatedRouteSnapshot,
  NavigationEnd,
  Router,
  RouterLink,
} from '@angular/router';
import { HlmBreadcrumbImports } from '@stockflow/helm/breadcrumb';
import { filter, startWith } from 'rxjs';

interface Crumb {
  label: string;
  url: string;
}

@Component({
  selector: 'app-breadcrumb',
  imports: [HlmBreadcrumbImports, RouterLink],
  template: `
    <nav hlmBreadcrumb>
      <ol hlmBreadcrumbList>
        @for (crumb of _crumbs(); track crumb.url; let last = $last) {
          <li hlmBreadcrumbItem>
            @if (last) {
              <span hlmBreadcrumbPage>{{ crumb.label }}</span>
            } @else {
              <a hlmBreadcrumbLink [routerLink]="crumb.url">
                {{ crumb.label }}
              </a>
            }
          </li>
          @if (!last) {
            <li hlmBreadcrumbSeparator></li>
          }
        }
      </ol>
    </nav>
  `,
  styles: '',
})
export class Breadcrumb {
  readonly #router = inject(Router);
  protected readonly _crumbs = signal<Crumb[]>([]);

  constructor() {
    this.#router.events
      .pipe(
        filter(e => e instanceof NavigationEnd),
        startWith(null),
        takeUntilDestroyed(),
      )
      .subscribe(() =>
        this._crumbs.set(this.#build(this.#router.routerState.snapshot.root)),
      );
  }

  #build(root: ActivatedRouteSnapshot): Crumb[] {
    const crumbs: Crumb[] = [];
    let url = '';
    let route: ActivatedRouteSnapshot | null = root;
    while (route) {
      const segment = route.url.map(s => s.path).join('/');
      if (segment) {
        url += `/${segment}`;
      }
      const label = route.data['breadcrumb'];
      if (typeof label === 'string') {
        crumbs.push({ label, url });
      }
      route = route.firstChild;
    }
    return crumbs;
  }
}
