import { QueryKey } from '@tanstack/angular-query-experimental';
import { BaseDialog } from './base-dialog';

/** Base for "create" dialogs. Implement `formKey`, `entityName`, `addFn()` and `invalidateKeys()`. */
export abstract class BaseAddDialog<TCreate> extends BaseDialog<
  undefined,
  TCreate
> {
  protected override verb = 'created' as const;

  protected abstract addFn(value: TCreate): Promise<unknown>;
  protected abstract override invalidateKeys(): QueryKey[];

  protected override save(value: TCreate): Promise<unknown> {
    return this.addFn(value);
  }
}
