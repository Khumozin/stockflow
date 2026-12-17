import {
  Component,
  provideZonelessChangeDetection,
  signal,
} from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ColumnDef } from '@tanstack/angular-table';
import { beforeEach, describe, expect, it } from 'vitest';
import { DataTable } from '../ui/data-table/data-table';
import { BaseEntityList } from './base-entity-list';
import { ListFeatures } from './table-features';

interface Fruit {
  id: string;
  name: string;
  qty: number;
}

const fruits: Fruit[] = Array.from({ length: 12 }, (_, i) => ({
  id: String(i),
  name: i === 0 ? 'Zucchini' : `Fruit ${String(i).padStart(2, '0')}`,
  qty: i,
}));

@Component({
  selector: 'app-test-list',
  imports: [DataTable],
  template: `
    <app-data-table [table]="table" addLabel="Add fruit" />
  `,
  styles: '',
})
class TestList extends BaseEntityList<Fruit> {
  readonly rows = signal<Fruit[]>(fruits);

  protected get data(): Fruit[] {
    return this.rows();
  }

  protected buildColumns(): ColumnDef<ListFeatures, Fruit>[] {
    return [
      { accessorKey: 'name', header: 'Name', sortFn: 'text' },
      { accessorKey: 'qty', header: 'Qty', sortFn: 'basic' },
    ];
  }

  sortByName(desc: boolean): void {
    this.table.setSorting([{ id: 'name', desc }]);
  }

  filter(text: string): void {
    this.table.setGlobalFilter(text);
  }
}

describe('BaseEntityList with DataTable', () => {
  let fixture: ComponentFixture<TestList>;

  const bodyRows = () =>
    Array.from<HTMLElement>(
      fixture.nativeElement.querySelectorAll('tbody tr'),
    ).map(r => r.textContent?.replace(/\s+/g, ' ').trim());

  beforeEach(async () => {
    TestBed.configureTestingModule({
      providers: [provideZonelessChangeDetection()],
    });
    fixture = TestBed.createComponent(TestList);
    await fixture.whenStable();
  });

  it('should render only the first page of rows', () => {
    expect(bodyRows()).toHaveLength(10);
  });

  it('should show the add button with the given label', () => {
    expect(fixture.nativeElement.textContent).toContain('Add fruit');
  });

  it('should filter rows by the global filter', async () => {
    fixture.componentInstance.filter('zucc');
    await fixture.whenStable();
    expect(bodyRows()).toEqual(['Zucchini 0']);
  });

  it('should sort rows descending by name', async () => {
    fixture.componentInstance.sortByName(true);
    await fixture.whenStable();
    expect(bodyRows()[0]).toBe('Zucchini 0');
  });

  it('should show the empty message when nothing matches', async () => {
    fixture.componentInstance.filter('nothing-matches-this');
    await fixture.whenStable();
    expect(fixture.nativeElement.textContent).toContain('No results.');
  });
});
